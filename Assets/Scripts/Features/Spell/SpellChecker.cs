using UnityEngine;
using System.Collections.Generic;

public static class SpellChecker
{
    public static SpellData Resolve(List<Direction> sequence, SpellDB config)
    {
        SpellData foundSpell = config.FindSpell(sequence);

        if (foundSpell != null)
        {
            return foundSpell; // точное совпадение — кастуем как есть
        }

        // совпадения нет — 50/50 между "ничего" и дикой магией
        if (Random.value < 0.5f)
        {
            Debug.Log("No spell found");
            return null; // ничего не произошло
        }
        else
        {
            Debug.Log("Wild magic triggered!");
            return config.GetRandomWildMagic();
        }
    }
}