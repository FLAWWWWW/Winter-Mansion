using UnityEngine;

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
