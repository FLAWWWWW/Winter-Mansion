using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "DialogueDB", menuName = "Scriptable Objects/DialogueDB", order = 2)]
public class DialogueDB : ScriptableObject
{
    [SerializeField] private List<DialogueSequence> sequences = new List<DialogueSequence>();

    private Dictionary<string, DialogueSequence> lookup;

    public int Count => sequences.Count;
    public IReadOnlyList<DialogueSequence> Sequences => sequences;

    private void OnEnable()
    {
        BuildLookup();
    }

#if UNITY_EDITOR
    // Keep the lookup fresh while designers edit entries in the Inspector, and flag authoring mistakes.
    private void OnValidate()
    {
        BuildLookup();

        foreach (var sequence in sequences)
        {
            if (sequence == null || string.IsNullOrEmpty(sequence.id)) continue;

            foreach (string problem in sequence.Validate())
            {
                Debug.LogWarning($"DialogueDB '{name}': dialogue '{sequence.id}' {problem}", this);
            }
        }
    }
#endif

    private void BuildLookup()
    {
        lookup = new Dictionary<string, DialogueSequence>();
        foreach (var sequence in sequences)
        {
            if (sequence == null || string.IsNullOrEmpty(sequence.id))
                continue;

            if (lookup.ContainsKey(sequence.id))
            {
                Debug.LogWarning($"DialogueDB '{name}': duplicate dialogue id '{sequence.id}'. The later entry wins.", this);
            }
            lookup[sequence.id] = sequence;
        }
    }

    //Lookup by ID

    public bool TryGetSequence(string id, out DialogueSequence sequence)
    {
        if (lookup == null) BuildLookup();
        sequence = null;
        return !string.IsNullOrEmpty(id) && lookup.TryGetValue(id, out sequence);
    }

    public DialogueSequence GetSequence(string id)
    {
        if (TryGetSequence(id, out var sequence)) return sequence;
        Debug.LogWarning($"DialogueDB '{name}': no dialogue with id '{id}'.", this);
        return null;
    }

    //Lookup by index

    public bool TryGetSequence(int index, out DialogueSequence sequence)
    {
        if (index >= 0 && index < sequences.Count)
        {
            sequence = sequences[index];
            return sequence != null;
        }
        sequence = null;
        return false;
    }

    public DialogueSequence GetSequence(int index)
    {
        if (TryGetSequence(index, out var sequence)) return sequence;
        Debug.LogWarning($"DialogueDB '{name}': no dialogue at index {index}.", this);
        return null;
    }

    //Sample data
    public const string SampleGreetingId = "npc_greeting";
    public const string SampleChoiceDemoId = "npc_choice_demo";
    public const string SampleSecondId = "npc_greeting_second";
    public const string SampleRepeatId = "npc_greeting_repeat";

    [ContextMenu("Add Sample Dialogue")]
    public void AddSampleDialogue()
    {
        AddSampleIfMissing(CreateSampleGreeting());
        AddSampleIfMissing(CreateSampleChoiceDemo());
        AddSampleIfMissing(CreateSampleSecond());
        AddSampleIfMissing(CreateSampleRepeat());
        FinishSampleEdit();
    }

    [ContextMenu("Restore Sample Dialogue")]
    public void RestoreSampleDialogue()
    {
        ReplaceOrAddSample(CreateSampleGreeting());
        ReplaceOrAddSample(CreateSampleChoiceDemo());
        ReplaceOrAddSample(CreateSampleSecond());
        ReplaceOrAddSample(CreateSampleRepeat());
        FinishSampleEdit();
    }

    private void AddSampleIfMissing(DialogueSequence sample)
    {
        if (sequences.Exists(s => s != null && s.id == sample.id)) return;
        sequences.Add(sample);
    }

    private void ReplaceOrAddSample(DialogueSequence sample)
    {
        int index = sequences.FindIndex(s => s != null && s.id == sample.id);
        if (index >= 0) sequences[index] = sample;
        else sequences.Add(sample);
    }

    private void FinishSampleEdit()
    {
        BuildLookup();
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }

    private static DialogueSequence CreateSampleGreeting()
    {
        return new DialogueSequence
        {
            id = SampleGreetingId,
            maxBubbles = 0,
            lines = new List<DialogueLine>
            {
                new DialogueLine { speaker = "Villager", text = "Oh! A traveler. It's been a long while since anyone came this way." },
                new DialogueLine { speaker = "Villager", text = "The roads have been quiet ever since the wild magic started acting up." },
                new DialogueLine { speaker = "Villager", text = "If you're heading north, keep your wits about you." },
                new DialogueLine { speaker = "Villager", text = "And whatever you do, don't trust the glowing lights." },
                new DialogueLine { speaker = "Villager", text = "Well, that's all I know. Safe travels!" },
            }
        };
    }

    private static DialogueSequence CreateSampleSecond()
    {
        return new DialogueSequence
        {
            id = SampleSecondId,
            maxBubbles = 0,
            lines = new List<DialogueLine>
            {
                new DialogueLine { speaker = "Villager", text = "Oh, it's you again! Did you find what you were looking for?" },
                new DialogueLine { speaker = "Villager", text = "I haven't heard anything new since we last spoke." },
            }
        };
    }

    private static DialogueSequence CreateSampleRepeat()
    {
        return new DialogueSequence
        {
            id = SampleRepeatId,
            maxBubbles = 0,
            lines = new List<DialogueLine>
            {
                new DialogueLine { speaker = "Villager", text = "Still here, as you can see." },
                new DialogueLine { speaker = "Villager", text = "Nothing new to tell you. Safe travels, friend!" },
            }
        };
    }

    private static DialogueSequence CreateSampleChoiceDemo()
    {
        return new DialogueSequence
        {
            id = SampleChoiceDemoId,
            maxBubbles = 0,
            lines = new List<DialogueLine>
            {
                new DialogueLine { speaker = "Villager", text = "Hey there! You look like you've been walking for hours." },
                new DialogueLine { speaker = "Villager", text = "Tell me, what brings you out to this corner of the world?" },
                new DialogueLine
                {
                    speaker = "Player",
                    speakerType = DialogueSpeakerType.Player,
                    choices = new List<DialogueChoice>
                    {
                        new DialogueChoice
                        {
                            direction = Direction.Up,
                            preview = "Just passing through",
                            fullText = "Just passing through. I'm heading north.",
                            npcReply = new List<DialogueReplyLine>
                            {
                                new DialogueReplyLine { speaker = "Villager", text = "North? Brave of you." },
                                new DialogueReplyLine { speaker = "Villager", text = "The pass has been strange lately, so watch your step." },
                            }
                        },
                        new DialogueChoice
                        {
                            direction = Direction.Right,
                            preview = "I'm hunting wild magic",
                            fullText = "I'm hunting wild magic. I heard it's been acting up around here.",
                            npcReply = new List<DialogueReplyLine>
                            {
                                new DialogueReplyLine { speaker = "Villager", text = "Ha! You and everyone else with a staff." },
                                new DialogueReplyLine { speaker = "Villager", text = "The lights by the old well are the worst of it." },
                            }
                        },
                        new DialogueChoice
                        {
                            direction = Direction.Down,
                            preview = "None of your business",
                            fullText = "That's none of your business, friend.",
                            npcReply = new List<DialogueReplyLine>
                            {
                                new DialogueReplyLine { speaker = "Villager", text = "Fair enough. No offense meant!" },
                            }
                        },
                    }
                },
                new DialogueLine { speaker = "Villager", text = "Anyway, if you need anything, I'll be around." },
                new DialogueLine { speaker = "Villager", text = "Safe travels!" },
            }
        };
    }
}