using UnityEngine;
using UnityEngine.Serialization;
using System.Collections.Generic;

//Makes an NPC talk when the player interacts with it.
//Which conversation plays depends on how many times the player has already talked to this NPC:
//first time -> first dialogue, second time -> second dialogue, every time after that -> repeat dialogue.
public class NPCDialogue : MonoBehaviour, IInteractable
{
    [SerializeField] private string prompt = "Talk";

    [Header("Dialogue variants (IDs from the DialogueDB)")]
    // FormerlySerializedAs keeps the value that was typed into the old 'dialogueId' field on existing NPCs.
    [FormerlySerializedAs("dialogueId")]
    [Tooltip("Played the first time the player talks to this NPC, e.g. \"npc_greeting\".")]
    [SerializeField] private string firstDialogueId = "npc_greeting";

    [Tooltip("Played the second time. Leave empty to play the first dialogue again.")]
    [SerializeField] private string secondDialogueId;

    [Tooltip("Played every time after the second. Leave empty to play the second dialogue again (or the first, if that is empty too).")]
    [SerializeField] private string repeatDialogueId;

    [Header("Reactions to world events")]
    [Tooltip("Checked BEFORE the first/second/repeat variants. Each entry plays once, the next time you talk after its flag is set.")]
    [SerializeField] private NPCFlagReaction[] reactions;

    [Header("Bubbles")]
    [Tooltip("Where the bubbles float from (an empty child above the NPC's head). Defaults to this transform.")]
    [SerializeField] private Transform bubbleAnchor;

    [Tooltip("If the player walks further than this from the NPC the conversation ends. 0 = never.")]
    [SerializeField] private float endDistance = 6f;

    [Header("Player facing")]
    [Tooltip("Turn the player to face this NPC while the conversation lasts.")]
    [SerializeField] private bool playerFacesNpc = true;
    [Tooltip("Used only when the player has no CharacterAnimator (degrees per second).")]
    [SerializeField] private float playerTurnSpeed = 540f;

    public string InteractionPrompt => prompt;

    // How many conversations have been started with this NPC. Not saved: it resets when the scene reloads.
    public int TimesTalked => timesTalked;

    private Transform talker;
    private bool isTalking;
    private int timesTalked;
    // Flags this NPC has already reacted to, so each reaction plays only once. Not saved, like timesTalked.
    private readonly HashSet<string> heardReactions = new HashSet<string>();
    // True while the world has changed in a way this NPC has not talked about yet. The "!" icon will use this.
    public bool HasPendingReaction => FindPendingReaction() != null;
    // "Something new to say": the player has never talked to this NPC (and there is a first dialogue to play),
    // or the world changed in a way this NPC has not reacted to yet. Second/repeat variants do not count.
    public bool HasSomethingNew =>
        (timesTalked == 0 && !string.IsNullOrWhiteSpace(firstDialogueId)) || HasPendingReaction;
 
    private NPCTalkApproach approach; // optional companion that walks the player over and turns the NPC
    private CharacterAnimator talkerAnimator; // turns the player's model; null = rotate the player itself
    private Rigidbody talkerBody;

    private void Awake()
    {
        approach = GetComponent<NPCTalkApproach>(); // null is fine: the NPC then talks wherever the player stands
    }

    public bool Interact(Interactor interactor)
    {
        DialogueManager manager = DialogueManager.Instance;
        if (manager == null)
        {
            Debug.LogWarning("NPCDialogue: no DialogueManager in the scene.", this);
            return false;
        }

        if (manager.IsActive) return false; // already talking (to us or someone else)

        NPCFlagReaction reaction = FindPendingReaction();
        string dialogueId = reaction != null ? reaction.dialogueId : PickDialogueId();

        Transform anchor = bubbleAnchor != null ? bubbleAnchor : transform;
        talker = FindPlayerRoot(interactor);
        isTalking = true;

        if (!manager.StartDialogue(dialogueId, anchor, OnDialogueEnded))
        {
            isTalking = false;
            talker = null;
            return false; // nothing started (for example a mistyped ID), so this does not count as a conversation
        }

        // A reaction does not count as a normal visit, so the first/second/repeat order is not disturbed.
        if (reaction != null) heardReactions.Add(reaction.flag);
        else timesTalked++;

        StartFacing();

        // Only start the walk if the dialogue is still running, so one that ends instantly can't leave the player walking.
        if (approach != null && manager.IsActive) approach.Begin(talker);

        return true;
    }

    // The one place that decides which dialogue plays. Empty slots fall back to the previous variant,
    // so an NPC with only the first ID filled in behaves exactly like it did before variants existed.
    private string PickDialogueId()
    {
        if (timesTalked == 0) return firstDialogueId;
        if (timesTalked == 1) return FirstNonEmpty(secondDialogueId, firstDialogueId);
        return FirstNonEmpty(repeatDialogueId, secondDialogueId, firstDialogueId);
    }

    // The first reaction whose flag is set, that has a dialogue ID, and that this NPC has not played yet.
    private NPCFlagReaction FindPendingReaction()
    {
        if (reactions == null) return null;
 
        foreach (NPCFlagReaction r in reactions)
        {
            if (r == null || string.IsNullOrWhiteSpace(r.flag) || string.IsNullOrWhiteSpace(r.dialogueId)) continue;
            if (heardReactions.Contains(r.flag)) continue;
            if (DialogueFlags.IsSet(r.flag)) return r;
        }
 
        return null;
    }

    private static string FirstNonEmpty(params string[] ids)
    {
        foreach (string id in ids)
        {
            if (!string.IsNullOrWhiteSpace(id)) return id;
        }
        return null;
    }

    // =========================================
    // PLAYER FACING
    // =========================================

    // The Interactor may sit on a child object — use the player's root (with PlayerController) if there is one.
    private static Transform FindPlayerRoot(Interactor interactor)
    {
        if (interactor == null) return null;

        PlayerController player = interactor.GetComponentInParent<PlayerController>();
        return player != null ? player.transform : interactor.transform;
    }

    private void StartFacing()
    {
        talkerAnimator = null;
        talkerBody = null;

        // The dialogue may have already ended inside StartDialogue (e.g. empty sequence).
        if (!playerFacesNpc || !isTalking || talker == null) return;

        talkerAnimator = talker.GetComponentInChildren<CharacterAnimator>();
        talkerBody = talker.GetComponent<Rigidbody>();

        if (talkerAnimator != null)
            talkerAnimator.SetLookTarget(transform);
    }

    private void StopFacing()
    {
        if (talkerAnimator != null)
            talkerAnimator.ClearLookTarget(transform);

        talkerAnimator = null;
        talkerBody = null;
    }

    private void TurnPlayerTowardsNpc()
    {
        Vector3 toNpc = transform.position - talker.position;
        toNpc.y = 0f; // turn left and right only
        if (toNpc.sqrMagnitude < 0.0001f) return;

        Quaternion target = Quaternion.LookRotation(toNpc.normalized, Vector3.up);
        Quaternion rotation = Quaternion.RotateTowards(talker.rotation, target, playerTurnSpeed * Time.deltaTime);

        // Rigidbody rotation is frozen for physics, but we can still set it directly.
        if (talkerBody != null) talkerBody.rotation = rotation;
        talker.rotation = rotation;
    }

    // Right-click the component header in play mode to test the first-meeting dialogue again.
    [ContextMenu("Reset Talk Count")]
    private void ResetTalkCount()
    {
        timesTalked = 0;
    }

    private void Update()
    {
        if (!isTalking || talker == null) return;

        // No CharacterAnimator on the player — turn the player object itself.
        if (playerFacesNpc && talkerAnimator == null) TurnPlayerTowardsNpc();

        if (endDistance <= 0f) return;

        if ((talker.position - transform.position).sqrMagnitude > endDistance * endDistance)
        {
            DialogueManager.Instance?.EndDialogue();
        }
    }

    private void OnDialogueEnded()
    {
        StopFacing();

        isTalking = false;
        talker = null;
        if (approach != null) approach.End();
    }
}