using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// Plays dialogue sequences as stacked, floating bubbles above a world-space anchor (usually an NPC's head)
/// Two-sided dialogue: when a line is a choice step, the answer menu takes the newest slot in the stack.
public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance { get; private set; }

    [Header("References")]
    [SerializeField] private DialogueDB database;
    [SerializeField] private DialogueBubble bubblePrefab;
    [Tooltip("The player's answer menu. Needed for any dialogue that contains choices.")]
    [SerializeField] private DialogueChoicePanel choicePanelPrefab;
    [SerializeField] private Canvas canvas;
    [Tooltip("Full-screen rect the bubbles are parented to. Defaults to the canvas itself.")]
    [SerializeField] private RectTransform bubbleRoot;
    [Tooltip("Camera used to project the anchor to the screen. Defaults to Camera.main.")]
    [SerializeField] private Camera worldCamera;

    [Header("Bubbles")]
    [Tooltip("Max bubbles visible at once. A DialogueSequence can override this. The answer menu counts as one.")]
    [SerializeField, Min(1)] private int maxVisibleBubbles = 3;
    [SerializeField] private float bubbleSpacing = 1f;
    [Tooltip("Typewriter speed in characters per second. 0 = show each line instantly.")]
    [SerializeField, Min(0f)] private float charsPerSecond = 45f;

    [Header("Choices")]
    [Tooltip("Show the answer menu as soon as the line before it has finished typing, instead of waiting for the advance key.")]
    [SerializeField] private bool autoShowChoices = true;

    [Header("Screen")]
    [Tooltip("Slide the whole stack sideways when it would run off the left or right edge of the screen.")]
    [SerializeField] private bool keepStackOnScreen = true;
    [Tooltip("Minimum distance from the screen edge, in canvas pixels.")]
    [SerializeField] private float screenMargin = 20f;

    [Header("Input")]
    [SerializeField] private Key advanceKey = Key.Space;
    [SerializeField] private Key choiceUpKey = Key.UpArrow;
    [SerializeField] private Key choiceRightKey = Key.RightArrow;
    [SerializeField] private Key choiceDownKey = Key.DownArrow;

    public event Action DialogueStarted;
    public event Action DialogueEnded;
    public event Action ChoicesShown;
    public event Action<DialogueChoice> ChoiceMade;

    public bool IsActive => sequence != null;
    public bool IsChoosing => choosing;

    private readonly List<DialogueBubble> bubbles = new List<DialogueBubble>(); // oldest -> newest
    private readonly Stack<DialogueBubble> pool = new Stack<DialogueBubble>();
    private readonly Queue<DialogueReplyLine> pendingReplies = new Queue<DialogueReplyLine>();

    private DialogueChoicePanel choicePanel;
    private Direction? heldDirection; // the arrow key currently being held to pick an answer (null = none)
    private DialogueSequence sequence;
    private DialogueBubble newestBubble;
    private Transform anchor;
    private Action endCallback;
    private int lineIndex;
    private int bubbleLimit;
    private int startFrame;
    private bool choosing;

    private void Reset()
    {
        canvas = GetComponent<Canvas>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("Multiple DialogueManagers in the scene. Removing the extra one.", this);
            Destroy(this);
            return;
        }
        Instance = this;

        if (canvas == null) canvas = GetComponentInParent<Canvas>();
        if (bubbleRoot == null && canvas != null) bubbleRoot = (RectTransform)canvas.transform;

        if (canvas == null) Debug.LogError("DialogueManager: no Canvas found. Put this component on a Canvas.", this);
        if (bubblePrefab == null) Debug.LogError("DialogueManager: 'bubblePrefab' is not assigned.", this);
        if (database == null) Debug.LogError("DialogueManager: 'database' is not assigned.", this);

        if (choicePanelPrefab != null && bubbleRoot != null)
        {
            choicePanel = Instantiate(choicePanelPrefab, bubbleRoot);
            choicePanel.gameObject.SetActive(false);
        }
        else if (choicePanelPrefab == null)
        {
            Debug.LogWarning("DialogueManager: 'choicePanelPrefab' is not assigned. Dialogue choice steps will be skipped.", this);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // Public API
    public bool StartDialogue(string id, Transform bubbleAnchor, Action onEnded = null)
    {
        if (database == null || !database.TryGetSequence(id, out var found))
        {
            Debug.LogWarning($"DialogueManager: dialogue id '{id}' not found.", this);
            return false;
        }
        return StartDialogue(found, bubbleAnchor, onEnded);
    }

    public bool StartDialogue(int index, Transform bubbleAnchor, Action onEnded = null)
    {
        if (database == null || !database.TryGetSequence(index, out var found))
        {
            Debug.LogWarning($"DialogueManager: no dialogue at index {index}.", this);
            return false;
        }
        return StartDialogue(found, bubbleAnchor, onEnded);
    }

    public bool StartDialogue(DialogueSequence toPlay, Transform bubbleAnchor, Action onEnded = null)
    {
        if (IsActive) return false;
        if (toPlay == null || toPlay.lines == null || toPlay.lines.Count == 0 || bubbleAnchor == null)
        {
            Debug.LogWarning("DialogueManager: cannot start an empty dialogue or one without an anchor.", this);
            return false;
        }
        if (canvas == null || bubblePrefab == null) return false;

        // Bubbles still fading from a previous conversation would follow the new anchor, so clear them.
        if (bubbles.Count > 0 || (choicePanel != null && choicePanel.IsVisible)) ReleaseAllImmediate();

        sequence = toPlay;
        anchor = bubbleAnchor;
        endCallback = onEnded;
        lineIndex = -1;
        bubbleLimit = toPlay.maxBubbles > 0 ? toPlay.maxBubbles : maxVisibleBubbles;
        startFrame = Time.frameCount;
        choosing = false;
        pendingReplies.Clear();

        DialogueStarted?.Invoke();
        ShowNextLine();
        return true;
    }


    /// Finish typing the current line, or move on: NPC reply lines first, then the next scripted line
    public void Advance()
    {
        if (!IsActive || choosing) return;

        if (newestBubble != null && newestBubble.IsTyping)
        {
            newestBubble.CompleteTyping();
            return;
        }

        if (pendingReplies.Count > 0)
        {
            DialogueReplyLine reply = pendingReplies.Dequeue();
            SpawnBubble(reply.text, DialogueSpeakerType.NPC);
            return;
        }

        ContinueOrEnd();
    }

    public void EndDialogue()
    {
        if (!IsActive) return;

        foreach (var bubble in bubbles) bubble.Dismiss();

        choosing = false;
        pendingReplies.Clear();
        if (choicePanel != null) choicePanel.Hide();

        var callback = endCallback;
        sequence = null;
        newestBubble = null;
        endCallback = null;
        // 'anchor' is kept until the bubbles have faded so they keep following it.

        DialogueEnded?.Invoke();
        callback?.Invoke();
    }

    // Dialogue flow
    private void ContinueOrEnd()
    {
        if (lineIndex + 1 < sequence.lines.Count) ShowNextLine();
        else EndDialogue();
    }

    private void ShowNextLine()
    {
        lineIndex++;
        DialogueLine line = sequence.lines[lineIndex];

        if (line == null)
        {
            ContinueOrEnd();
            return;
        }

        if (line.IsChoiceStep)
        {
            // An unusable choice step is skipped rather than leaving the conversation stuck.
            if (!ShowChoices(line)) ContinueOrEnd();
            return;
        }

        SpawnBubble(line.text, line.speakerType);
    }

    private bool NextStepIsChoice()
    {
        if (pendingReplies.Count > 0) return false;

        int next = lineIndex + 1;
        if (next >= sequence.lines.Count) return false;

        DialogueLine line = sequence.lines[next];
        return line != null && line.IsChoiceStep;
    }

    private bool ShowChoices(DialogueLine line)
    {
        if (choicePanel == null)
        {
            Debug.LogError("DialogueManager: cannot show choices because 'choicePanelPrefab' is not assigned.", this);
            return false;
        }

        if (!choicePanel.Show(line.choices)) return false;

        choosing = true;
        heldDirection = null;
        newestBubble = null;

        // The menu takes one slot in the stack, so the oldest bubbles may need to fade to make room.
        EnforceBubbleLimit(1);

        ChoicesShown?.Invoke();
        return true;
    }

    private void HandleChoiceInput(Keyboard keyboard)
    {
        if (choicePanel == null || choicePanel.IsSelecting)
        {
            heldDirection = null;
            return;
        }
 
        // A fresh press starts the hold. Pressing a different arrow switches to it (and its bar starts from empty).
        // A key that was already down when the menu opened is ignored, so you never pick by accident.
        if (TryReadChoiceKey(keyboard, out Direction pressed) && choicePanel.TryGetChoice(pressed, out _))
            heldDirection = pressed;
 
        // Letting go cancels the hold. The bar drains back.
        if (heldDirection.HasValue && !keyboard[KeyFor(heldDirection.Value)].isPressed)
            heldDirection = null;
 
        // The panel fills the held row's bar and tells us when it is full.
        if (choicePanel.UpdateHold(heldDirection, Time.unscaledDeltaTime, out Direction completed)
            && choicePanel.TryGetChoice(completed, out DialogueChoice choice))
        {
            heldDirection = null;
            choicePanel.Select(completed, () => OnChoiceMade(choice));
        }
    }
 
    private Key KeyFor(Direction direction)
    {
        switch (direction)
        {
            case Direction.Up: return choiceUpKey;
            case Direction.Right: return choiceRightKey;
            default: return choiceDownKey;
        }
    }

    private bool TryReadChoiceKey(Keyboard keyboard, out Direction direction)
    {
        direction = Direction.Up;

        if (keyboard[choiceUpKey].wasPressedThisFrame) { direction = Direction.Up; return true; }
        if (keyboard[choiceRightKey].wasPressedThisFrame) { direction = Direction.Right; return true; }
        if (keyboard[choiceDownKey].wasPressedThisFrame) { direction = Direction.Down; return true; }
        return false;
    }

    private void OnChoiceMade(DialogueChoice choice)
    {
        if (!IsActive) return; // the dialogue ended while the pick was being confirmed

        choosing = false;

        pendingReplies.Clear();
        if (choice.npcReply != null)
        {
            foreach (DialogueReplyLine reply in choice.npcReply)
            {
                if (reply != null && !string.IsNullOrWhiteSpace(reply.text)) pendingReplies.Enqueue(reply);
            }
        }

        // The player's bubble pops into the slot the menu was occupying.
        SpawnBubble(choice.fullText, DialogueSpeakerType.Player);

        ChoiceMade?.Invoke(choice);
    }

    private void SpawnBubble(string text, DialogueSpeakerType speaker)
    {
        DialogueBubble bubble = GetBubble();
        bubble.Show(text, charsPerSecond, speaker);
        bubbles.Add(bubble);
        newestBubble = bubble;

        EnforceBubbleLimit(0);
    }

    private void EnforceBubbleLimit(int reservedSlots)
    {
        int allowed = Mathf.Max(0, bubbleLimit - reservedSlots);

        int live = 0;
        for (int i = bubbles.Count - 1; i >= 0; i--)
        {
            if (bubbles[i].IsLeaving) continue;
            live++;
            if (live > allowed) bubbles[i].Dismiss();
        }
    }


    private void Update()
    {
        if (!IsActive) return;

        // The speaker was destroyed mid-conversation.
        if (anchor == null)
        {
            EndDialogue();
            return;
        }

        // Ignore the frame the dialogue started on (avoids the interact key also advancing it).
        if (Time.frameCount == startFrame) return;

        Keyboard keyboard = Keyboard.current;

        if (choosing)
        {
            if (keyboard != null) HandleChoiceInput(keyboard);
            return;
        }

        // Offer the answers as soon as the line leading into them has finished typing.
        if (autoShowChoices && newestBubble != null && !newestBubble.IsTyping && NextStepIsChoice())
        {
            ShowNextLine();
            return;
        }

        if (keyboard != null && keyboard[advanceKey].wasPressedThisFrame)
        {
            Advance();
        }
    }

    private void LateUpdate()
    {
        bool panelVisible = choicePanel != null && choicePanel.IsVisible;
        if (bubbles.Count == 0 && !panelVisible) return;

        if (anchor == null)
        {
            ReleaseAllImmediate();
            return;
        }

        Camera cam = worldCamera != null ? worldCamera : Camera.main;
        if (cam == null) return;

        Vector3 screen = cam.WorldToScreenPoint(anchor.position);
        bool behindCamera = screen.z < 0f;
        Vector2 basePosition = new Vector2(screen.x, screen.y) / canvas.scaleFactor;

        float dt = Time.unscaledDeltaTime;
        float y = 0f;

        // The answer menu is the newest entry in the stack, so it sits at the anchor.
        if (panelVisible)
        {
            choicePanel.SetTargetOffset(0f);
            choicePanel.Tick(dt); // may finish a pick, hide the menu and spawn the player's bubble
        }

        if (keepStackOnScreen && !behindCamera)
        {
            bool menuVisible = choicePanel != null && choicePanel.IsVisible;
            basePosition.x = ClampStackX(basePosition.x, menuVisible);
        }

        if (choicePanel != null && choicePanel.IsVisible)
        {
            if (behindCamera) choicePanel.SetOffscreen();
            else choicePanel.SetPosition(basePosition);

            y += choicePanel.Height + bubbleSpacing;
        }

        // Bubbles stack above it, newest first.
        for (int i = bubbles.Count - 1; i >= 0; i--)
        {
            DialogueBubble bubble = bubbles[i];
            bubble.SetTargetOffset(y);
            bubble.Tick(dt);

            if (behindCamera) bubble.SetOffscreen();
            else bubble.SetPosition(basePosition);

            y += bubble.Height + bubbleSpacing;
        }

        // Recycle bubbles that have finished fading.
        for (int i = bubbles.Count - 1; i >= 0; i--)
        {
            if (!bubbles[i].IsFinished) continue;
            Release(bubbles[i]);
            bubbles.RemoveAt(i);
        }

        if (bubbles.Count == 0 && !IsActive) anchor = null;
    }

    private float ClampStackX(float x, bool includeMenu)
    {
        float left = float.MaxValue;
        float right = float.MinValue;

        foreach (DialogueBubble bubble in bubbles)
        {
            left = Mathf.Min(left, bubble.HorizontalOffset - bubble.Width * 0.5f);
            right = Mathf.Max(right, bubble.HorizontalOffset + bubble.Width * 0.5f);
        }

        if (includeMenu)
        {
            choicePanel.GetHorizontalExtents(out float menuLeft, out float menuRight);
            left = Mathf.Min(left, menuLeft);
            right = Mathf.Max(right, menuRight);
        }

        if (left > right) return x; // nothing to measure

        float canvasWidth = Screen.width / canvas.scaleFactor;
        float minX = screenMargin - left;
        float maxX = canvasWidth - screenMargin - right;

        // Wider than the screen: centre it and accept the overflow.
        if (minX > maxX) return (minX + maxX) * 0.5f;

        return Mathf.Clamp(x, minX, maxX);
    }

    // Bubble pool
    private DialogueBubble GetBubble()
    {
        DialogueBubble bubble;
        if (pool.Count > 0)
        {
            bubble = pool.Pop();
            bubble.gameObject.SetActive(true);
        }
        else
        {
            bubble = Instantiate(bubblePrefab, bubbleRoot);
        }

        bubble.transform.SetAsFirstSibling(); // newest draws on top
        return bubble;
    }

    private void Release(DialogueBubble bubble)
    {
        bubble.gameObject.SetActive(false);
        pool.Push(bubble);
    }

    private void ReleaseAllImmediate()
    {
        foreach (var bubble in bubbles) Release(bubble);
        bubbles.Clear();
        newestBubble = null;

        if (choicePanel != null) choicePanel.Hide();
        if (!IsActive) anchor = null;
    }
}