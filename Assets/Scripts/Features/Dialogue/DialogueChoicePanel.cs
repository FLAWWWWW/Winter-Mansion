using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;


// The player's answer menu: a vertical list of rows (Up, Right, Down), each with an arrow icon and a short preview.
[RequireComponent(typeof(CanvasGroup))]
public class DialogueChoicePanel : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private DialogueChoiceRow rowPrefab;
    [Tooltip("Arrow icon prefabs. Swap the art, keep the prefab names, and nothing here needs changing.")]
    [SerializeField] private GameObject arrowUpPrefab;
    [SerializeField] private GameObject arrowRightPrefab;
    [SerializeField] private GameObject arrowDownPrefab;
    [Tooltip("Panel background. Defaults to the Image/Graphic on this object.")]
    [SerializeField] private Graphic background;

    [Header("Sizing")]
    [SerializeField] private float minWidth = 220f;
    [SerializeField] private float maxWidth = 420f;
    [Tooltip("Space between the panel edge and its rows (x = left/right, y = top/bottom).")]
    [SerializeField] private Vector2 panelPadding = new Vector2(12f, 10f);
    [SerializeField] private float rowSpacing = 4f;
    [Tooltip("Horizontal shift in pixels from the stack's centre. Match the player bubble style's offset.")]
    [SerializeField] private float horizontalOffset = 50f;

    [Header("Hold to confirm")]
    [Tooltip("How long (seconds) an arrow key must be held to pick that answer. 0 = a single press picks it, like before.")]
    [SerializeField, Min(0f)] private float holdDuration = 0.6f;
    [Tooltip("How fast the bar empties after the key is released, as a share of the bar per second. Higher = faster.")]
    [SerializeField, Min(0f)] private float releaseDrainSpeed = 4f;

    [Header("Animation")]
    [SerializeField] private float appearDuration = 0.15f;
    [Tooltip("How snappily the panel moves when the stack shifts. Higher = faster.")]
    [SerializeField] private float riseSharpness = 14f;
    [Tooltip("The panel starts this many pixels below its spot and floats up into it.")]
    [SerializeField] private float spawnDropDistance = 30f;
    [Tooltip("How long the picked row stays highlighted before the panel disappears. 0 = disappear instantly.")]
    [SerializeField] private float selectFlashDuration = 0.1f;

    private readonly List<DialogueChoiceRow> rows = new List<DialogueChoiceRow>(); // Up, Right, Down
    private readonly Dictionary<Direction, DialogueChoice> choiceByDirection = new Dictionary<Direction, DialogueChoice>();

    private RectTransform rect;
    private CanvasGroup group;
    private bool initialized;

    private float height;
    private float panelWidth;
    private float iconExtent; // how far arrows stick out past the panel's right edge
    private float offsetY;
    private float targetOffsetY;
    private float appearT;

    private bool selecting;
    private float selectTimer;
    private Action pendingCallback;

    public bool IsVisible { get; private set; }
    public bool IsSelecting => selecting;
    public float Height => height;

    private void EnsureInit()
    {
        if (initialized) return;
        initialized = true;

        rect = (RectTransform)transform;
        group = GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        // Same convention as DialogueBubble: anchored to the bottom-left of the full-screen parent,
        // pivot at the bottom-centre, so anchoredPosition == screen position / canvas scale.
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0f);

        if (background == null) background = GetComponent<Graphic>();

        if (rowPrefab == null)
        {
            Debug.LogError("DialogueChoicePanel: 'rowPrefab' is not assigned.", this);
            return;
        }

        CreateRow(Direction.Up, arrowUpPrefab);
        CreateRow(Direction.Right, arrowRightPrefab);
        CreateRow(Direction.Down, arrowDownPrefab);
    }

    private void CreateRow(Direction direction, GameObject arrowPrefab)
    {
        DialogueChoiceRow row = Instantiate(rowPrefab, transform);
        row.name = $"Row_{direction}";
        row.Initialize(direction, arrowPrefab);
        rows.Add(row);
    }

    // Shows the menu for the given choices. Rows appear in Up, Right, Down order, and only for directions that have a choice.
    public bool Show(IList<DialogueChoice> choices)
    {
        // Activate first so the child text can measure itself.
        gameObject.SetActive(true);
        EnsureInit();

        choiceByDirection.Clear();
        selecting = false;
        pendingCallback = null;

        if (rows.Count == 0 || choices == null)
        {
            Hide();
            return false;
        }

        foreach (DialogueChoice choice in choices)
        {
            if (choice == null) continue;

            if (!DialogueSequence.IsAllowedChoiceDirection(choice.direction))
            {
                Debug.LogWarning($"DialogueChoicePanel: ignoring a choice that uses {choice.direction}. Only Up, Right and Down are allowed.", this);
                continue;
            }
            if (choiceByDirection.ContainsKey(choice.direction))
            {
                Debug.LogWarning($"DialogueChoicePanel: ignoring a second choice that uses {choice.direction}.", this);
                continue;
            }
            choiceByDirection.Add(choice.direction, choice);
        }

        if (choiceByDirection.Count == 0)
        {
            Debug.LogWarning("DialogueChoicePanel: no valid choices to show.", this);
            Hide();
            return false;
        }

        // Activate the rows that are in use and give them their text.
        float width = minWidth;
        iconExtent = 0f;
        foreach (DialogueChoiceRow row in rows)
        {
            bool inUse = choiceByDirection.TryGetValue(row.Direction, out DialogueChoice choice);
            row.gameObject.SetActive(inUse);
            row.SetHighlighted(false);
            row.SetFill(0f); // every menu starts with empty bars
            if (!inUse) continue;

            row.SetPreview(choice.preview);
            width = Mathf.Max(width, row.GetPreferredWidth() + panelPadding.x * 2f);
            iconExtent = Mathf.Max(iconExtent, row.OutsideIconExtent);
        }
        width = Mathf.Clamp(width, minWidth, maxWidth);

        // Stack the rows top to bottom.
        float rowWidth = width - panelPadding.x * 2f;
        float y = panelPadding.y;
        bool first = true;
        foreach (DialogueChoiceRow row in rows)
        {
            if (!row.gameObject.activeSelf) continue;

            if (!first) y += rowSpacing;
            first = false;

            y += row.Layout(rowWidth, new Vector2(panelPadding.x, y));
        }

        height = y + panelPadding.y;
        rect.sizeDelta = new Vector2(width, height);
        panelWidth = width;

        appearT = 0f;
        offsetY = -spawnDropDistance;
        targetOffsetY = 0f;
        IsVisible = true;
        ApplyVisuals();
        return true;
    }

    public bool TryGetChoice(Direction direction, out DialogueChoice choice)
    {
        choice = null;
        return IsVisible && choiceByDirection.TryGetValue(direction, out choice);
    }

    // Highlights the picked row, then hides the panel and calls 'onComplete'.
    public bool Select(Direction direction, Action onComplete = null)
    {
        if (!IsVisible || selecting) return false;
        if (!choiceByDirection.ContainsKey(direction)) return false;

        foreach (DialogueChoiceRow row in rows)
        {
            bool picked = row.Direction == direction;
            row.SetHighlighted(picked);
            if (!picked) row.SetFill(0f); // a bar that was still draining stops here
        }

        if (selectFlashDuration <= 0f)
        {
            Hide();
            onComplete?.Invoke();
            return true;
        }

        selecting = true;
        selectTimer = selectFlashDuration;
        pendingCallback = onComplete;
        return true;
    }

    // Called by the DialogueManager every frame while the menu is open.
    // 'held' is the arrow key currently being held (null = none). The held row's bar fills, the others drain.
    // Returns true on the frame a bar reaches full, with that direction in 'completed'.
    public bool UpdateHold(Direction? held, float dt, out Direction completed)
    {
        completed = Direction.Up;
        if (!IsVisible || selecting) return false;

        bool finished = false;

        foreach (DialogueChoiceRow row in rows)
        {
            if (!row.gameObject.activeSelf) continue;

            bool isHeld = held.HasValue && row.Direction == held.Value;
            float progress = row.HoldProgress;

            if (isHeld) progress = holdDuration <= 0f ? 1f : Mathf.Min(1f, progress + dt / holdDuration);
            else progress = Mathf.Max(0f, progress - dt * releaseDrainSpeed);

            row.SetFill(progress);

            if (isHeld && progress >= 1f)
            {
                completed = row.Direction;
                finished = true;
            }
        }

        return finished;
    }

    public void Hide()
    {
        selecting = false;
        pendingCallback = null;
        IsVisible = false;
        choiceByDirection.Clear();
        gameObject.SetActive(false);
    }

    //stack API
    public void SetTargetOffset(float y)
    {
        targetOffsetY = y;
    }

    public void SetPosition(Vector2 basePosition)
    {
        rect.anchoredPosition = basePosition + new Vector2(horizontalOffset, offsetY);
    }

    public void SetOffscreen()
    {
        rect.anchoredPosition = new Vector2(-10000f, -10000f);
    }

    public void GetHorizontalExtents(out float left, out float right)
    {
        left = horizontalOffset - panelWidth * 0.5f;
        right = horizontalOffset + panelWidth * 0.5f + iconExtent;
    }

    public void Tick(float dt)
    {
        if (!IsVisible) return;

        offsetY = Mathf.Lerp(offsetY, targetOffsetY, 1f - Mathf.Exp(-riseSharpness * dt));
        appearT = appearDuration > 0f ? Mathf.MoveTowards(appearT, 1f, dt / appearDuration) : 1f;
        ApplyVisuals();

        if (selecting)
        {
            selectTimer -= dt;
            if (selectTimer <= 0f)
            {
                Action callback = pendingCallback;
                Hide();
                callback?.Invoke();
            }
        }
    }

    private void ApplyVisuals()
    {
        float ease = 1f - (1f - appearT) * (1f - appearT);
        group.alpha = ease;

        float scale = Mathf.Lerp(0.85f, 1f, ease);
        rect.localScale = new Vector3(scale, scale, 1f);
    }
}
