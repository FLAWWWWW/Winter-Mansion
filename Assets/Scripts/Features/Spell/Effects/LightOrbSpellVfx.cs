using System;
using System.Collections;
using UnityEngine;

public class LightOrbSpellVfx : SpellVfxEffect
{
    private static readonly Color LightColor =
        new Color(1f, 0.85f, 0.5f, 1f);


    public IEnumerator Play(
        SpellData spell,
        EntityController caster,
        TargetInfo target,
        Action impact)
    {
Color color = Tint(spell, LightColor);

        Vector3 from = CasterPoint(caster, target);
        Vector3 groundTarget = VfxKit.Ground(target.position);
        Vector3 to = groundTarget + Vector3.up * 1.2f;

        // Тёплый шар летит дугой.
        VfxKit.Orb orb = VfxKit.CreateOrb(from, color, 0.35f, 4f);
        if (orb.Light != null) { orb.Light.range = 4f; orb.Light.intensity = 3f; }

        float flight = Mathf.Clamp(Vector3.Distance(from, to) / 7f, 0.35f, 0.8f);
        float height = 1.2f;
        float elapsed = 0f;

        while (elapsed < flight)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / flight);
            Vector3 pos = Vector3.Lerp(from, to, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * height;
            if (orb.Root != null) orb.Root.transform.position = pos;
            yield return null;
        }

        VfxKit.ReleaseOrb(orb);
        impact();

        // Большая мягкая вспышка.
        StartCoroutine(VfxKit.Flash(to, color, 8f, 7f, 1f));

        // Кольцо света на полу.
        LineRenderer ring = VfxKit.FlatLine("LightRing", transform, 0.1f, color, 3f, true);

        // Искры, медленно парящие вокруг (как пыль в луче света).
        ParticleSystem dust = VfxKit.Particles("LightDust", groundTarget + Vector3.up * 0.8f, Quaternion.identity, 3f);
        ParticleSystem.MainModule main = dust.main;
        main.duration = 1.5f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.3f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
        main.startColor = new ParticleSystem.MinMaxGradient(Color.white, color);
        main.gravityModifier = -0.02f;
        ParticleSystem.EmissionModule emission = dust.emission;
        emission.rateOverTime = 25f;
        VfxKit.Burst(dust, 30);
        ParticleSystem.ShapeModule shape = dust.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 1.2f;
        ParticleSystem.NoiseModule noise = dust.noise;
        noise.enabled = true;
        noise.strength = 0.3f;
        noise.frequency = 0.5f;
        VfxKit.ColorOverLife(dust, Color.white, color);
        VfxKit.PlayAndDestroy(dust);

        float duration = 0.9f;
        elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            VfxKit.SetArc(ring, groundTarget, Vector3.forward, Mathf.Lerp(0.3f, 2.2f, EaseOut(t)), 360f, 56);
            VfxKit.SetLineFade(ring, color, 1f - t, Mathf.Lerp(0.15f, 0.02f, t));
            yield return null;
        }

        Destroy(ring.gameObject);
    }
}