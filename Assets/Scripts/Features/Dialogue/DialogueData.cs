using System.Collections.Generic;
using UnityEngine;

public enum DialogueSpeakerType
{
    NPC,
    Player
}

[System.Serializable]
public class DialogueReplyLine
{
    [Tooltip("Optional. Not displayed yet.")]
    public string speaker;

    [TextArea(2, 5)]
    public string text;
}

[System.Serializable]
public class DialogueChoice
{
    [Tooltip("The arrow key that selects this answer. Only Up, Right and Down are allowed.")]
    public Direction direction = Direction.Up;

    [Tooltip("Short label shown next to the arrow in the choice menu.")]
    public string preview;

    [Tooltip("What the player actually says (shown in the player's bubble) once this answer is picked.")]
    [TextArea(2, 5)]
    public string fullText;

    [Tooltip("NPC lines that play right after this answer. The scripted dialogue then continues with the next line.")]
    public List<DialogueReplyLine> npcReply = new List<DialogueReplyLine>();
}

[System.Serializable]
public class DialogueLine
{
    [Tooltip("Optional. Not displayed yet, but lets us style or route bubbles per speaker later.")]
    public string speaker;

    public DialogueSpeakerType speakerType = DialogueSpeakerType.NPC;

    [TextArea(2, 5)]
    public string text;

    [Tooltip("Player answers to choose from (2 or 3). Leave empty for a normal line.")]
    public List<DialogueChoice> choices = new List<DialogueChoice>();

    public bool IsChoiceStep => choices != null && choices.Count > 0;
}

[System.Serializable]
public class DialogueSequence
{
    [Tooltip("Unique key used to look this dialogue up, e.g. \"npc_greeting\".")]
    public string id;

    [Tooltip("How many bubbles can be visible at once for this dialogue. 0 = use the DialogueManager default.")]
    [Min(0)] public int maxBubbles;

    public List<DialogueLine> lines = new List<DialogueLine>();

    public const int MinChoices = 2;
    public const int MaxChoices = 3;

    public static bool IsAllowedChoiceDirection(Direction direction)
    {
        return direction == Direction.Up || direction == Direction.Right || direction == Direction.Down;
    }

    public List<string> Validate()
    {
        var problems = new List<string>();

        if (lines == null || lines.Count == 0)
        {
            problems.Add("has no lines.");
            return problems;
        }

        for (int i = 0; i < lines.Count; i++)
        {
            DialogueLine line = lines[i];
            if (line == null) continue;

            if (!line.IsChoiceStep)
            {
                if (string.IsNullOrWhiteSpace(line.text))
                    problems.Add($"line {i} has no text.");
                continue;
            }

            if (line.speakerType != DialogueSpeakerType.Player)
                problems.Add($"line {i} has choices but its Speaker Type is not Player.");

            if (line.choices.Count < MinChoices || line.choices.Count > MaxChoices)
                problems.Add($"line {i} has {line.choices.Count} choice(s); it needs {MinChoices} or {MaxChoices}.");

            var seen = new HashSet<Direction>();
            for (int c = 0; c < line.choices.Count; c++)
            {
                DialogueChoice choice = line.choices[c];
                if (choice == null) continue;

                if (!IsAllowedChoiceDirection(choice.direction))
                    problems.Add($"line {i}, choice {c} uses {choice.direction}. Only Up, Right and Down are allowed.");
                else if (!seen.Add(choice.direction))
                    problems.Add($"line {i}, choice {c} reuses the direction {choice.direction}.");

                if (string.IsNullOrWhiteSpace(choice.preview))
                    problems.Add($"line {i}, choice {c} has no preview text.");
                if (string.IsNullOrWhiteSpace(choice.fullText))
                    problems.Add($"line {i}, choice {c} has no full text.");
            }
        }

        return problems;
    }
}
