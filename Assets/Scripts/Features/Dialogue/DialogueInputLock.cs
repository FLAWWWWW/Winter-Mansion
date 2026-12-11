using UnityEngine;

[RequireComponent(typeof(DialogueManager))]
public class DialogueInputLock : MonoBehaviour
{
    [SerializeField] private InputMode lockedMode = InputMode.Locked;

    private DialogueManager manager;
    private InputMode previousMode = InputMode.Explore;
    private bool lockedByDialogue;

    private void Awake()
    {
        manager = GetComponent<DialogueManager>();
    }

    private void OnEnable()
    {
        manager.DialogueStarted += OnDialogueStarted;
        manager.DialogueEnded += OnDialogueEnded;
    }

    private void OnDisable()
    {
        manager.DialogueStarted -= OnDialogueStarted;
        manager.DialogueEnded -= OnDialogueEnded;

        // Never leave the player locked if this component is switched off mid-conversation
        Unlock();
    }

    private void OnDialogueStarted()
    {
        InputModeController controller = InputModeController.Instance;
        if (controller == null)
        {
            Debug.LogWarning("DialogueInputLock: no InputModeController in the scene, so input is not locked.", this);
            return;
        }

        previousMode = controller.Mode;
        controller.SetMode(lockedMode);
        lockedByDialogue = true;
    }

    private void OnDialogueEnded()
    {
        Unlock();
    }

    private void Unlock()
    {
        if (!lockedByDialogue) return;
        lockedByDialogue = false;

        InputModeController controller = InputModeController.Instance;
        if (controller == null) return;

        // If something else changed the mode while we were talking (ex: combat starting), leave it alone
        if (controller.Mode == lockedMode) controller.SetMode(previousMode);
    }
}
