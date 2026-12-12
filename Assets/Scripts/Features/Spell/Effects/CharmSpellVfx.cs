using System;
using System.Collections;
using UnityEngine;

public class CharmSpellVfx : SpellVfxEffect
{
    private static readonly Color CharmColor =
        new Color(1f, 0.35f, 0.75f, 1f);


    public IEnumerator Play(
        SpellData spell,
        EntityController caster,
        TargetInfo target,
        Action impact)
    {
Color color = Tint(spell, CharmColor);
        Transform targetTransform = target.enemy != null ? target.enemy.transform : null;

        Vector3 from = CasterPoint(caster, target);
        Vector3 to = TargetPoint(target);

        // Снаряд летит по спирали.
        VfxKit.Orb orb = VfxKit.CreateOrb(from, color, 0.28f, 4f);
        float flight = Mathf.Clamp(Vector3.Distance(from, to) / 9f, 0.25f, 0.6f);
        float elapsed = 0f;

        while (elapsed < flight)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / flight);
            if (targetTransform != null) to = targetTransform.position + Vector3.up * TargetHeight;

            Vector3 axis = (to - from).normalized;
            Vector3 side = Vector3.Cross(axis, Vector3.up);
            if (side.sqrMagnitude < 0.001f) side = Vector3.right;
            side.Normalize();
            Vector3 up = Vector3.Cross(side, axis);

            float spin = t * Mathf.PI * 4f;
            float radius = Mathf.Sin(t * Mathf.PI) * 0.35f;
            Vector3 pos = Vector3.Lerp(from, to, EaseIn(t)) + (side * Mathf.Cos(spin) + up * Mathf.Sin(spin)) * radius;

            if (orb.Root != null) orb.Root.transform.position = pos;
            yield return null;
        }

        VfxKit.ReleaseOrb(orb);
        impact();

        // «Сердечный» взрыв: мягкие розовые частицы, поднимающиеся вверх.
        ParticleSystem hearts = VfxKit.Particles("CharmBurst", to, Quaternion.identity, 3.5f);
        ParticleSystem.MainModule main = hearts.main;
        main.duration = 0.3f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
        main.startColor = new ParticleSystem.MinMaxGradient(Color.white, color);
        main.gravityModifier = -0.25f;   // всплывают
        VfxKit.Burst(hearts, 36);
        ParticleSystem.ShapeModule shape = hearts.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.25f;
        VfxKit.ColorOverLife(hearts, Color.white, color);
        VfxKit.ShrinkOverLife(hearts, 0.3f);
        VfxKit.PlayAndDestroy(hearts);

        StartCoroutine(VfxKit.Flash(to, color, 5f, 3.5f, 0.5f));

        // Два кольца «гипноза» вокруг цели, вращаются навстречу и сжимаются.
        LineRenderer ringA = VfxKit.FlatLine("CharmRingA", transform, 0.05f, color, 3.5f);
        LineRenderer ringB = VfxKit.FlatLine("CharmRingB", transform, 0.05f, color, 3.5f);

        float duration = 1.2f;
        elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            Vector3 center = targetTransform != null
                ? targetTransform.position + Vector3.up * TargetHeight
                : to;

            float r = Mathf.Lerp(0.9f, 0.45f, EaseOut(t));
            float alpha = Mathf.Sin(t * Mathf.PI);

            // Незамкнутые дуги по 300° — выглядят как «росчерки».
            VfxKit.SetArc(ringA, center + Vector3.up * 0.25f, Vector3.forward, r, 300f, 40, elapsed * 360f);
            VfxKit.SetArc(ringB, center - Vector3.up * 0.15f, Vector3.forward, r * 0.8f, 300f, 40, -elapsed * 420f);
            VfxKit.SetLineFade(ringA, color, alpha, 0.06f);
            VfxKit.SetLineFade(ringB, color, alpha * 0.8f, 0.04f);

            yield return null;
        }

        Destroy(ringA.gameObject);
        Destroy(ringB.gameObject);
    }
}