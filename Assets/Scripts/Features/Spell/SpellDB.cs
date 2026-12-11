using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "SpellConfig", menuName = "Scriptable Objects/SpellConfig", order = 1)]
public class SpellDB : ScriptableObject
{
    [SerializeField] private List<SpellEntry> spells;
    [SerializeField] private List<SpellData> wildMagicPool;

    [System.Serializable]
    public class SpellEntry
    {
        public List<Direction> sequence;
        public SpellData spell;
    }

    private Dictionary<string, SpellData> lookup;

    private void OnEnable()
    {
        lookup = new Dictionary<string, SpellData>();
        foreach (var entry in spells)
        {
            string key = string.Join("-", entry.sequence);
            lookup[key] = entry.spell;
        }
    }

    public SpellData FindSpell(List<Direction> sequence)
    {
        string key = string.Join("-", sequence);
        lookup.TryGetValue(key, out SpellData result);
        return result; // null, если не нашли
    }

    /// <summary>Комбинация стрелок для заклинания (null, если его нет в базе).</summary>
    public List<Direction> GetSequence(SpellData spell)
    {
        foreach (var entry in spells)
        {
            if (entry.spell == spell)
                return new List<Direction>(entry.sequence);
        }
        return null;
    }

    public SpellData GetRandomWildMagic()
    {
        if (wildMagicPool.Count == 0) return null;
        int index = Random.Range(0, wildMagicPool.Count);
        return wildMagicPool[index];
    }
}
