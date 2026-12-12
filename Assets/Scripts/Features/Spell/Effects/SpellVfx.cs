using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SpellVfx : MonoBehaviour
{
    // =========================================
    // ENTRY
    // =========================================

    public static bool Play(
        SpellData spell,
        EntityController caster,
        TargetInfo target,
        List<EntityController> targets,
        Action onImpact)
    {
        SpellVisual visual = Resolve(spell);

        if (visual == SpellVisual.None)
            return false;


        SpellVfx runner = new GameObject(
            $"SpellVfx {spell.spellName}"
        ).AddComponent<SpellVfx>();


        runner.StartCoroutine(
            runner.Run(visual, spell, caster, target, onImpact)
        );

        return true;
    }


    // =========================================
    // RESOLVE VISUAL
    // =========================================

    private static SpellVisual Resolve(SpellData spell)
    {
        if (spell.visual != SpellVisual.Auto)
            return spell.visual;

        if (spell.effectType.HasFlag(EffectType.Heal))
            return SpellVisual.Healing;

        if (spell.scopeType == ScopeType.Cone)
            return SpellVisual.SoundWave;

        if (spell.effectType.HasFlag(EffectType.Dispel))
            return SpellVisual.FalseNote;

        if (spell.effectType.HasFlag(EffectType.ApplyStatus))
            return SpellVisual.Charm;

        if (spell.scopeType == ScopeType.GroundPoint)
            return SpellVisual.LightOrb;

        return SpellVisual.None;
    }


    // =========================================
    // RUN VISUAL
    // =========================================

    private IEnumerator Run(
        SpellVisual visual,
        SpellData spell,
        EntityController caster,
        TargetInfo target,
        Action onImpact)
    {
        bool impacted = false;

        Action impactOnce = () =>
        {
            if (impacted)
                return;

            impacted = true;

            onImpact?.Invoke();
        };


        switch (visual)
        {
            case SpellVisual.Healing:

                yield return gameObject
                    .AddComponent<HealingSpellVfx>()
                    .Play(spell, caster, target, impactOnce);

                break;


            case SpellVisual.SoundWave:

                yield return gameObject
                    .AddComponent<SoundWaveSpellVfx>()
                    .Play(spell, caster, target, impactOnce);

                break;


            case SpellVisual.Charm:

                yield return gameObject
                    .AddComponent<CharmSpellVfx>()
                    .Play(spell, caster, target, impactOnce);

                break;


            case SpellVisual.FalseNote:

                yield return gameObject
                    .AddComponent<FalseNoteSpellVfx>()
                    .Play(spell, caster, target, impactOnce);

                break;


            case SpellVisual.LightOrb:

                yield return gameObject
                    .AddComponent<LightOrbSpellVfx>()
                    .Play(spell, caster, target, impactOnce);

                break;
        }


        // Если визуальный эффект не вызвал попадание,
        // всё равно применяем эффект заклинания.

        impactOnce();


        // Даём дополнительным вспышкам закончиться.

        Destroy(gameObject, 1.5f);
    }
}