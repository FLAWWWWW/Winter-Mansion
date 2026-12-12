using UnityEngine;
using System.Collections.Generic;

public static class SpellPoop
{
    public const float ConeAngle = 120f;

    public static void Cast(SpellData spell, EntityController caster, TargetInfo target)
    {
        int roll = RandomizeDamage(spell);   // один бросок на всех целей, как в DnD

        // Цепное заклинание: эффекты применяются по очереди, по мере прыжков разряда.
        if (spell.effectType.HasFlag(EffectType.Chain))
        {
            ChainSpell.Cast(spell, caster, target, roll);
            return;
        }

        List<EntityController> targets = ResolveTargets(spell, caster, target);

        // Эффекты применяются в момент «попадания» визуала (снаряд долетел, волна дошла).
        void Impact()
        {
            if (spell.effectType.HasFlag(EffectType.Spawn))
                Spawn(spell, caster, target);

            foreach (EntityController t in targets)
                ApplyEffects(spell, caster, t, roll);
        }

        // Нет визуала — применяем сразу.
        if (!SpellVfx.Play(spell, caster, target, targets, Impact))
            Impact();
    }

    private static List<EntityController> ResolveTargets(SpellData spell, EntityController caster, TargetInfo target)
    {
        switch (spell.scopeType)
        {
            case ScopeType.Self:
                return new List<EntityController> { caster };
            case ScopeType.SingleTarget:
                return target.enemy != null
                    ? new List<EntityController> { target.enemy }
                    : new List<EntityController>();
            case ScopeType.Cone:
                return FindEnemiesInCone(caster.transform.position, target.direction, spell.range, ConeAngle);
            default:                                   // GroundPoint: целей нет, только точка
                return new List<EntityController>();
        }
    }

    public static void ApplyEffects(SpellData spell, EntityController caster, EntityController t, int roll)
    {
        if (t == null) return;   // цель могла умереть/исчезнуть (цепь, задержки)

        if (spell.effectType.HasFlag(EffectType.Damage)) t.TakeDamage(roll);

        if (t == null || t.GetHealth() <= 0) return;   // умер от урона: остальное не нужно

        if (spell.effectType.HasFlag(EffectType.Heal)) t.Heal(roll);

        StatusHolder holder = t.GetComponent<StatusHolder>();
        if (holder == null) return;

        if (spell.effectType.HasFlag(EffectType.Dispel))      holder.RemoveAllDispellable();
        if (spell.effectType.HasFlag(EffectType.ApplyStatus)) holder.Apply(spell.statusEffect, caster);
    }

    static private void Spawn(SpellData spell, EntityController caster, TargetInfo target)
    {
        Object.Instantiate(spell.effectPrefab, target.position, Quaternion.identity);
    }
    static private void Damage(SpellData spell, EntityController caster, TargetInfo target)
    {
        if (spell.scopeType == ScopeType.Cone)
        {
            int dmg = RandomizeDamage(spell); // один бросок на всех, как в DnD
            foreach (var e in FindEnemiesInCone(caster.transform.position, target.direction, spell.range, ConeAngle))
                e.TakeDamage(dmg);
        }
        else if (target.enemy != null)
            target.enemy.TakeDamage(RandomizeDamage(spell));
    }
    static private void Heal(SpellData spell, EntityController caster, TargetInfo target)
    {
        caster.Heal(RandomizeDamage(spell));
    }
    // static private void Stun(SpellData spell, EntityController caster, TargetInfo target)
    // {
        
    // }
    // static private void Dispel(SpellData spell, EntityController caster, TargetInfo target)
    // {
        
    // }

    public static List<EntityController> FindEnemiesInCone(Vector3 origin, Vector3 direction, float range, float coneAngle)
    {
        List<EntityController> result = new List<EntityController>();

        direction.y = 0f;
        Collider[] hits = Physics.OverlapSphere(origin, range, LayerMask.GetMask("Entity"));

        foreach (var hit in hits)
        {
            if (!hit.CompareTag("Enemy")) continue;

            EntityController enemy = hit.GetComponentInParent<EntityController>();
            if (enemy == null || result.Contains(enemy)) continue;

            Vector3 toEnemy = enemy.transform.position - origin;
            toEnemy.y = 0f;

            if (Vector3.Angle(direction, toEnemy) <= coneAngle / 2f)
                result.Add(enemy);
        }
        return result;
    }

    static private int RandomizeDamage(SpellData spell)
    {
        int damage;
        damage = Mathf.RoundToInt(Random.Range(spell.min_value, spell.max_value));
        return damage;
    }
}
