using UnityEngine;
using System;
using System.Collections;

public class SoundWaveSpellVfx : SpellVfxEffect
{
    private static readonly Color SoundColor =
        new Color(1f, 0.7f, 0.25f, 1f);


    public IEnumerator Play(
        SpellData spell,
        EntityController caster,
        TargetInfo target,
        Action impact)
    {
 
        Color color = Tint(spell, SoundColor);
        Vector3 origin = caster != null ? caster.transform.position : target.position;
        Vector3 dir = target.direction;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f && caster != null) dir = caster.transform.forward;
        dir.Normalize();

        float range = Mathf.Max(1f, spell.range);
        float angle = SpellPoop.ConeAngle;
        Vector3 ground = VfxKit.Ground(origin);

        StartCoroutine(VfxKit.Flash(origin + Vector3.up * CasterHeight + dir * 0.5f, color, 5f, 4f, 0.35f, true));

        // Пыль и осколки, вылетающие конусом.
        ParticleSystem debris = VfxKit.Particles("SoundDebris", origin + Vector3.up * CasterHeight,
                                                 Quaternion.LookRotation(dir, Vector3.up), 3f);
        ParticleSystem.MainModule main = debris.main;
        main.duration = 0.25f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.55f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(range * 1.2f, range * 2.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
        main.startColor = new ParticleSystem.MinMaxGradient(Color.white, color);
        main.gravityModifier = 0.4f;
        VfxKit.Burst(debris, 45);
        ParticleSystem.ShapeModule shape = debris.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = angle * 0.5f;
        shape.radius = 0.1f;
        ParticleSystem.LimitVelocityOverLifetimeModule limit = debris.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.dampen = 0.15f;
        limit.limit = range;
        ParticleSystemRenderer debrisRenderer = debris.GetComponent<ParticleSystemRenderer>();
        debrisRenderer.renderMode = ParticleSystemRenderMode.Stretch;
        debrisRenderer.velocityScale = 0.03f;
        debrisRenderer.lengthScale = 1.5f;
        VfxKit.ColorOverLife(debris, Color.white, color);
        VfxKit.PlayAndDestroy(debris);

        // Три звуковые дуги, догоняющие друг друга.
        const int waves = 3;
        LineRenderer[] arcs = new LineRenderer[waves];
        for (int i = 0; i < waves; i++)
            arcs[i] = VfxKit.FlatLine("Wave" + i, transform, 0.12f, color, 3.5f);

        float waveTime = 0.45f;
        float delay = 0.1f;
        float total = waveTime + delay * (waves - 1);
        float elapsed = 0f;

        while (elapsed < total)
        {
            elapsed += Time.deltaTime;

            // Урон — когда первая волна прошла примерно половину пути.
            if (elapsed > waveTime * 0.45f) impact();

            for (int i = 0; i < waves; i++)
            {
                float t = Mathf.Clamp01((elapsed - delay * i) / waveTime);
                float r = Mathf.Lerp(0.3f, range, EaseOut(t));
                VfxKit.SetArc(arcs[i], ground, dir, r, angle, 24);
                float alpha = t <= 0f ? 0f : (1f - t) * (i == 0 ? 1f : 0.7f);
                VfxKit.SetLineFade(arcs[i], color, alpha, Mathf.Lerp(0.18f, 0.04f, t));
            }

            yield return null;
        }

        foreach (LineRenderer arc in arcs)
            Destroy(arc.gameObject);
    
    }
}
