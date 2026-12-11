using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Цепное заклинание (EffectType.Chain): бьёт выбранного врага,
/// затем перескакивает на ближайшего ещё не задетого врага в радиусе chainRange,
/// максимум chainMaxTargets целей. Урон каждого следующего прыжка
/// умножается на chainDamageMultiplier.
///
/// Цели выбираются сразу при касте, а урон наносится,
/// когда до цели долетает молния (ChainLightningEffect).
/// </summary>
public static class ChainSpell
{
    public static void Cast(SpellData spell, EntityController caster, TargetInfo target, int roll)
    {
        EntityController first = target.enemy;

        if (first == null)
        {
            Debug.LogWarning($"ChainSpell '{spell.spellName}': no target.");
            return;
        }

        List<EntityController> targets = PickTargets(spell, first);

        // Урон по прыжкам заранее: 100%, ×mult, ×mult² ...
        int[] damage = new int[targets.Count];
        for (int i = 0; i < targets.Count; i++)
        {
            float k = Mathf.Pow(spell.chainDamageMultiplier, i);
            damage[i] = Mathf.Max(1, Mathf.RoundToInt(roll * k));
        }

        ChainLightningEffect effect = CreateEffect(spell);

        Vector3 origin = caster != null
            ? caster.transform.position + Vector3.up * effect.CasterHeight
            : first.transform.position;

        effect.Play(origin, targets, (index, t) =>
        {
            // Тот же набор эффектов, что и у обычного заклинания, но со своим уроном.
            SpellPoop.ApplyEffects(spell, caster, t, damage[index]);
            Debug.Log($"Chain hit #{index + 1}: {(t != null ? t.name : "—")} for {damage[index]}");
        });
    }


    // =========================================
    // TARGETS
    // =========================================

    private static List<EntityController> PickTargets(SpellData spell, EntityController first)
    {
        List<EntityController> result = new List<EntityController> { first };
        int entityMask = LayerMask.GetMask("Entity");
        int obstacleMask = Physics.DefaultRaycastLayers
                           & ~LayerMask.GetMask("Entity", "UI", "Ignore Raycast", "Floor");

        EntityController current = first;

        while (result.Count < spell.chainMaxTargets)
        {
            EntityController next = FindNearest(current, result, spell, entityMask, obstacleMask);
            if (next == null) break;

            result.Add(next);
            current = next;
        }

        return result;
    }

    private static EntityController FindNearest(
        EntityController from,
        List<EntityController> exclude,
        SpellData spell,
        int entityMask,
        int obstacleMask)
    {
        Vector3 origin = from.transform.position;
        Collider[] hits = Physics.OverlapSphere(origin, spell.chainRange, entityMask, QueryTriggerInteraction.Ignore);

        EntityController best = null;
        float bestDistance = float.MaxValue;

        foreach (Collider hit in hits)
        {
            EnemyController enemy = hit.GetComponentInParent<EnemyController>();

            if (enemy == null || exclude.Contains(enemy) || enemy.GetHealth() <= 0)
                continue;

            float distance = Vector3.Distance(origin, enemy.transform.position);
            if (distance > spell.chainRange || distance >= bestDistance)
                continue;

            if (spell.chainRequiresLineOfSight &&
                Physics.Linecast(origin, enemy.transform.position, obstacleMask, QueryTriggerInteraction.Ignore))
                continue;

            best = enemy;
            bestDistance = distance;
        }

        return best;
    }


    // =========================================
    // VISUAL
    // =========================================

    private static ChainLightningEffect CreateEffect(SpellData spell)
    {
        // Можно настроить внешний вид: положи в effectPrefab префаб с ChainLightningEffect.
        if (spell.effectPrefab != null &&
            spell.effectPrefab.GetComponent<ChainLightningEffect>() != null)
        {
            GameObject go = Object.Instantiate(spell.effectPrefab);
            return go.GetComponent<ChainLightningEffect>();
        }

        // Иначе — эффект с настройками по умолчанию.
        return new GameObject("ChainLightning").AddComponent<ChainLightningEffect>();
    }
}
