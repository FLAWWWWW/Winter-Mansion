using UnityEngine;

// Lets a puzzle, door or item raise a dialogue flag WITHOUT any code in that object's own script.
// Put this on any GameObject, type the flag name, then call Raise() from a UnityEvent,
// e.g. ClockPuzzle -> On Solved -> + -> drag this object -> SetDialogueFlag.Raise.
public class SetDialogueFlag : MonoBehaviour
{
    [Tooltip("The flag to set, e.g. \"clock_solved\". NPCs react to this exact text.")]
    [SerializeField] private string flagName = "clock_solved";

    public void Raise()
    {
        DialogueFlags.Set(flagName);
    }

    public void Lower()
    {
        DialogueFlags.Clear(flagName);
    }
}
