using System;
using System.Collections;
using UnityEngine;

public class HealingSpellVfx : SpellVfxEffect
{
    private static readonly Color HealColor = new Color(0.35f, 1f, 0.6f, 1f);

    public IEnumerator Play(
        SpellData spell,
        EntityController caster,
        TargetInfo target,
        Action impact)
    {
         Color color = Tint(spell, HealColor);
        Transform anchor = caster != null ? caster.transform : transform;
        Vector3 ground = VfxKit.Ground(anchor.position);

        // Спираль светлячков вокруг персонажа, поднимается вверх.
        ParticleSystem motes = VfxKit.Particles("HealMotes", ground, Quaternion.Euler(-90f, 0f, 0f), 3.5f);
        ParticleSystem.MainModule main = motes.main;
        main.duration = 0.8f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
        main.startColor = new ParticleSystem.MinMaxGradient(Color.white, color);
        main.gravityModifier = -0.05f;
        ParticleSystem.EmissionModule emission = motes.emission;
        emission.rateOverTime = 70f;
        ParticleSystem.ShapeModule shape = motes.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.55f;
        shape.radiusThickness = 0.1f;   // только по краю круга
        ParticleSystem.VelocityOverLifetimeModule vel = motes.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        // Локальная Z системы смотрит вверх (поворот −90° по X) — светлячки поднимаются.
        vel.x = new ParticleSystem.MinMaxCurve(0f);
        vel.y = new ParticleSystem.MinMaxCurve(0f);
        vel.z = new ParticleSystem.MinMaxCurve(1.1f);
        vel.orbitalZ = new ParticleSystem.MinMaxCurve(2.5f);    // вращение вокруг персонажа
        vel.radial = new ParticleSystem.MinMaxCurve(-0.15f);    // слегка стягиваются к центру
        VfxKit.ColorOverLife(motes, Color.white, color);
        VfxKit.ShrinkOverLife(motes, 0.2f);
        VfxKit.PlayAndDestroy(motes);

        StartCoroutine(VfxKit.Flash(anchor.position + Vector3.up, color, 3f, 4f, 1.2f));

        // Расходящееся кольцо на полу (дважды, «вдох-выдох»).
        LineRenderer ring = VfxKit.FlatLine("HealRing", transform, 0.08f, color, 3f, true);
        LineRenderer ring2 = VfxKit.FlatLine("HealRing2", transform, 0.05f, color, 3f, true);

        float duration = 1.1f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            if (t > 0.2f) impact();   // лечение — когда кольцо раскрылось

            Vector3 center = VfxKit.Ground(anchor.position);

            float r1 = Mathf.Lerp(0.2f, 1.3f, EaseOut(t));
            VfxKit.SetArc(ring, center, Vector3.forward, r1, 360f, 48, elapsed * 40f);
            VfxKit.SetLineFade(ring, color, 1f - t, Mathf.Lerp(0.12f, 0.02f, t));

            float t2 = Mathf.Clamp01((elapsed - 0.25f) / duration);
            float r2 = Mathf.Lerp(0.2f, 1f, EaseOut(t2));
            VfxKit.SetArc(ring2, center, Vector3.forward, r2, 360f, 48, -elapsed * 60f);
            VfxKit.SetLineFade(ring2, color, t2 > 0f ? 1f - t2 : 0f, 0.06f);

            yield return null;
        }

        Destroy(ring.gameObject);
        Destroy(ring2.gameObject);
    }
}
