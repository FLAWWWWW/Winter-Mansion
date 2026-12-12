using System;
using System.Collections;
using UnityEngine;

public class FalseNoteSpellVfx : SpellVfxEffect
{
    private static readonly Color FalseNoteColor =
        new Color(0.55f, 0.45f, 1f, 1f);


    public IEnumerator Play(
        SpellData spell,
        EntityController caster,
        TargetInfo target,
        Action impact)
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
}