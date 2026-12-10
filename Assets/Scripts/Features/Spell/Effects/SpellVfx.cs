using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Визуальные эффекты заклинаний. Вызывается из SpellPoop.Cast.
///
///   Healing   (Breathing)    — зелёное кольцо на полу, спираль светлячков вверх, мягкое свечение.
///   SoundWave (Louder)       — три расходящиеся звуковые дуги конусом + пыль/осколки + вспышка.
///   Charm     (Fanaticism)   — розовый снаряд летит по спирали, вокруг цели вращаются два кольца, сердечный «взрыв».
///   FalseNote (A False Note) — снаряд дрожит «фальшивой нотой», цель «раскалывается»: резкое кольцо + осколки.
///   LightOrb  (Light)        — тёплый шар летит дугой в точку, вспыхивает и оставляет парящие искры.
///
/// onImpact вызывается в момент попадания — тогда SpellPoop применяет урон/лечение/статусы.
/// </summary>
public class SpellVfx : MonoBehaviour
{
    // Высота «рук» кастера и «груди» цели над их pivot.
    private const float CasterHeight = 0.6f;
    private const float TargetHeight = 0.2f;

    private static readonly Color HealColor = new Color(0.35f, 1f, 0.6f, 1f);
    private static readonly Color SoundColor = new Color(1f, 0.7f, 0.25f, 1f);
    private static readonly Color CharmColor = new Color(1f, 0.35f, 0.75f, 1f);
    private static readonly Color FalseNoteColor = new Color(0.55f, 0.45f, 1f, 1f);
    private static readonly Color LightColor = new Color(1f, 0.85f, 0.5f, 1f);


    // =========================================
    // ENTRY
    // =========================================

    /// <returns>false — у заклинания нет визуала (эффекты нужно применить сразу).</returns>
    public static bool Play(SpellData spell, EntityController caster, TargetInfo target,
                            List<EntityController> targets, Action onImpact)
    {
        SpellVisual visual = Resolve(spell);
        if (visual == SpellVisual.None)
            return false;

        SpellVfx runner = new GameObject($"SpellVfx {spell.spellName}").AddComponent<SpellVfx>();
        runner.StartCoroutine(runner.Run(visual, spell, caster, target, targets, onImpact));
        return true;
    }

    private static SpellVisual Resolve(SpellData spell)
    {
        if (spell.visual != SpellVisual.Auto)
            return spell.visual;

        if (spell.effectType.HasFlag(EffectType.Heal)) return SpellVisual.Healing;
        if (spell.scopeType == ScopeType.Cone) return SpellVisual.SoundWave;
        if (spell.effectType.HasFlag(EffectType.Dispel)) return SpellVisual.FalseNote;
        if (spell.effectType.HasFlag(EffectType.ApplyStatus)) return SpellVisual.Charm;
        if (spell.scopeType == ScopeType.GroundPoint) return SpellVisual.LightOrb;

        return SpellVisual.None;
    }

    private static Color Tint(SpellData spell, Color fallback)
    {
        return spell.visualTint.a > 0.01f ? WithAlpha1(spell.visualTint) : fallback;
    }

    private static Color WithAlpha1(Color c) => VfxKit.WithAlpha(c, 1f);


    private IEnumerator Run(SpellVisual visual, SpellData spell, EntityController caster, TargetInfo target,
                            List<EntityController> targets, Action onImpact)
    {
        bool impacted = false;
        Action impactOnce = () =>
        {
            if (impacted) return;
            impacted = true;
            onImpact?.Invoke();
        };

        switch (visual)
        {
            case SpellVisual.Healing:   yield return Healing(spell, caster, impactOnce); break;
            case SpellVisual.SoundWave: yield return SoundWave(spell, caster, target, impactOnce); break;
            case SpellVisual.Charm:     yield return Charm(spell, caster, target, impactOnce); break;
            case SpellVisual.FalseNote: yield return FalseNote(spell, caster, target, impactOnce); break;
            case SpellVisual.LightOrb:  yield return LightOrb(spell, caster, target, impactOnce); break;
        }

        // Эффект почему-то не дошёл до попадания — урон всё равно должен примениться.
        impactOnce();

        // Даём догореть вспышкам света (их корутины живут на этом объекте).
        Destroy(gameObject, 1.5f);
    }


    // =========================================
    // HEALING — Breathing
    // =========================================

    private IEnumerator Healing(SpellData spell, EntityController caster, Action impact)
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


    // =========================================
    // SOUND WAVE — Louder (cone)
    // =========================================

    private IEnumerator SoundWave(SpellData spell, EntityController caster, TargetInfo target, Action impact)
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


    // =========================================
    // CHARM — Fanaticism
    // =========================================

    private IEnumerator Charm(SpellData spell, EntityController caster, TargetInfo target, Action impact)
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


    // =========================================
    // FALSE NOTE — dispel
    // =========================================

    private IEnumerator FalseNote(SpellData spell, EntityController caster, TargetInfo target, Action impact)
    {
        Color color = Tint(spell, FalseNoteColor);
        Transform targetTransform = target.enemy != null ? target.enemy.transform : null;

        Vector3 from = CasterPoint(caster, target);
        Vector3 to = TargetPoint(target);

        // Снаряд летит, «фальшиво» дёргаясь из стороны в сторону.
        VfxKit.Orb orb = VfxKit.CreateOrb(from, color, 0.24f, 4.5f);
        float flight = Mathf.Clamp(Vector3.Distance(from, to) / 12f, 0.2f, 0.45f);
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

            // Ступенчатая «нота»: резкие скачки, а не плавная волна.
            float jitter = Mathf.Sign(Mathf.Sin(t * 40f)) * 0.12f * Mathf.Sin(t * Mathf.PI);
            Vector3 pos = Vector3.Lerp(from, to, t) + side * jitter + Vector3.up * Mathf.Sin(t * 23f) * 0.05f;

            if (orb.Root != null) orb.Root.transform.position = pos;
            yield return null;
        }

        VfxKit.ReleaseOrb(orb);
        impact();

        // «Раскол»: осколки-чёрточки во все стороны.
        ParticleSystem shards = VfxKit.Particles("FalseNoteShards", to, Quaternion.identity, 4f);
        ParticleSystem.MainModule main = shards.main;
        main.duration = 0.2f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 7f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
        main.startColor = new ParticleSystem.MinMaxGradient(Color.white, color);
        main.gravityModifier = 0.8f;
        VfxKit.Burst(shards, 40);
        ParticleSystem.ShapeModule shape = shards.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.15f;
        ParticleSystemRenderer shardRenderer = shards.GetComponent<ParticleSystemRenderer>();
        shardRenderer.renderMode = ParticleSystemRenderMode.Stretch;
        shardRenderer.velocityScale = 0.05f;
        shardRenderer.lengthScale = 2f;
        VfxKit.ColorOverLife(shards, Color.white, color);
        VfxKit.PlayAndDestroy(shards);

        StartCoroutine(VfxKit.Flash(to, color, 6f, 3.5f, 0.3f, true));

        // Резкое кольцо, разлетающееся «разбитыми» сегментами.
        LineRenderer ring = VfxKit.FlatLine("FalseNoteRing", transform, 0.1f, color, 4f, true);

        float duration = 0.45f;
        elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            Vector3 center = targetTransform != null ? targetTransform.position + Vector3.up * TargetHeight : to;
            float r = Mathf.Lerp(0.15f, 1.4f, EaseOut(t));

            // Мало сегментов + случайный поворот = «ломаная», дребезжащая окружность.
            VfxKit.SetArc(ring, center, Vector3.forward, r, 360f, 7, UnityEngine.Random.Range(0f, 50f));
            VfxKit.SetLineFade(ring, color, 1f - t, Mathf.Lerp(0.16f, 0.02f, t));

            yield return null;
        }

        Destroy(ring.gameObject);
    }


    // =========================================
    // LIGHT ORB — Light (ground point)
    // =========================================

    private IEnumerator LightOrb(SpellData spell, EntityController caster, TargetInfo target, Action impact)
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


    // =========================================
    // HELPERS
    // =========================================

    private static Vector3 CasterPoint(EntityController caster, TargetInfo target)
    {
        return caster != null
            ? caster.transform.position + Vector3.up * CasterHeight
            : target.position;
    }

    private static Vector3 TargetPoint(TargetInfo target)
    {
        return target.enemy != null
            ? target.enemy.transform.position + Vector3.up * TargetHeight
            : target.position;
    }

    private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);
    private static float EaseIn(float t) => t * t;
}
