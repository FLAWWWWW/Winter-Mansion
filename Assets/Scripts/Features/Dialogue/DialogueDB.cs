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
}