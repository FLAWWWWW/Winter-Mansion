using System;
using UnityEngine;

// One "if this happened, say this" entry in an NPC's reaction list.
// Example: flag = "clock_solved", dialogueId = "npc_clock_solved".
[Serializable]
public class NPCFlagReaction
{
    [Tooltip("The DialogueFlags name to wait for, e.g. \"clock_solved\".")]
    public string flag;

    [Tooltip("The DialogueDB ID to play the next time the player talks to this NPC after the flag is set.")]
    public string dialogueId;
}
