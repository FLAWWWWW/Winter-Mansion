using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Набор «кирпичиков» для эффектов заклинаний, всё создаётся кодом:
/// мягкая круглая текстура, светящийся (HDR → Bloom) материал,
/// частицы, кольца/дуги из LineRenderer, вспышки света, снаряды со шлейфом.
/// </summary>
public static class VfxKit
{
    // =========================================
    // TEXTURE / MATERIAL
    // =========================================

    private static Texture2D _softDot;
    private static readonly Dictionary<string, Material> _materials = new Dictionary<string, Material>();

    /// <summary>Мягкая круглая точка (белая, альфа спадает к краям).</summary>
    public static Texture2D SoftDot
    {
        get
        {
            if (_softDot != null) return _softDot;

            const int size = 64;
            _softDot = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "VfxSoftDot",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float half = (size - 1) * 0.5f;
            Color32[] pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / half;
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3f - 2f * a);   // smoothstep — мягкий край
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }

            _softDot.SetPixels32(pixels);
            _softDot.Apply();
            return _softDot;
        }
    }

    /// <summary>
    /// Светящийся материал. intensity > 1 — HDR-яркость для Bloom.
    /// Цвет частиц/линий задаётся вершинным цветом, материал только усиливает яркость.
    /// </summary>
    public static Material Glow(float intensity = 3f, bool softTexture = true)
    {
        string key = $"{intensity:0.00}|{softTexture}";

        if (_materials.TryGetValue(key, out Material cached) && cached != null)
            return cached;

        Material m = new Material(Shader.Find("Sprites/Default"))
        {
            name = "VfxGlow " + key,
            color = new Color(intensity, intensity, intensity, 1f)
        };

        if (softTexture)
            m.mainTexture = SoftDot;

        _materials[key] = m;
        return m;
    }


    // =========================================
    // COLORS
    // =========================================

    public static Color WithAlpha(Color c, float a)
    {
        c.a = a;
        return c;
    }

    /// <summary>Градиент a → b с затуханием альфы к концу.</summary>
    public static Gradient Fade(Color a, Color b, float startAlpha = 1f)
    {
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(startAlpha, 0.1f), new GradientAlphaKey(0f, 1f) });
        return g;
    }


    // =========================================
    // PARTICLES
    // =========================================

    /// <summary>
    /// Пустая система частиц с настройками по умолчанию для эффектов.
    /// Дальше настраивай модули и вызывай PlayAndDestroy.
    /// </summary>
    public static ParticleSystem Particles(string name, Vector3 position, Quaternion rotation, float intensity = 3f)
    {
        GameObject go = new GameObject(name);
        go.transform.SetPositionAndRotation(position, rotation);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.5f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 200;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f;

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.material = Glow(intensity);
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        return ps;
    }

    public static void Burst(ParticleSystem ps, int count, float time = 0f)
    {
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.SetBursts(new[] { new ParticleSystem.Burst(time, (short)Mathf.Max(1, count)) });
    }

    public static void ColorOverLife(ParticleSystem ps, Color from, Color to)
    {
        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = Fade(from, to);
    }

    public static void ShrinkOverLife(ParticleSystem ps, float end = 0.1f)
    {
        ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, end));
    }

    public static void PlayAndDestroy(ParticleSystem ps, float extra = 0.5f)
    {
        ParticleSystem.MainModule main = ps.main;
        ps.Play();
        Object.Destroy(ps.gameObject, main.duration + main.startLifetime.constantMax + extra);
    }


    // =========================================
    // LINES (rings / arcs)
    // =========================================

    /// <summary>LineRenderer, лежащий плоско на полу (ширина в плоскости XZ).</summary>
    public static LineRenderer FlatLine(string name, Transform parent, float width, Color color, float intensity = 3f, bool loop = false)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        LineRenderer line = go.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.loop = loop;
        line.alignment = LineAlignment.TransformZ;   // плоско на полу
        line.material = Glow(intensity, false);
        line.widthMultiplier = width;
        line.numCapVertices = 4;
        line.numCornerVertices = 2;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.startColor = color;
        line.endColor = color;
        return line;
    }

    /// <summary>Точки окружности (или дуги) на высоте center.y.</summary>
    public static void SetArc(LineRenderer line, Vector3 center, Vector3 forward, float radius,
                              float angleDeg = 360f, int segments = 48, float rotationDeg = 0f)
    {
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
        forward.Normalize();

        int count = Mathf.Max(3, segments) + (angleDeg >= 360f ? 0 : 1);
        line.positionCount = count;

        float start = -angleDeg * 0.5f + rotationDeg;
        float step = angleDeg / (angleDeg >= 360f ? count : count - 1);

        for (int i = 0; i < count; i++)
        {
            Quaternion q = Quaternion.AngleAxis(start + step * i, Vector3.up);
            line.SetPosition(i, center + q * forward * radius);
        }
    }

    public static void SetLineFade(LineRenderer line, Color color, float alpha, float width)
    {
        Color c = WithAlpha(color, color.a * alpha);
        line.startColor = c;
        line.endColor = c;
        line.widthMultiplier = width;
    }


    // =========================================
    // LIGHT FLASH
    // =========================================

    public static IEnumerator Flash(Vector3 position, Color color, float intensity, float range, float duration, bool flicker = false)
    {
        GameObject go = new GameObject("VfxFlash");
        go.transform.position = position;

        Light light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = WithAlpha(color, 1f);
        light.range = range;
        light.shadows = LightShadows.None;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float k = Mathf.Sin(t * Mathf.PI);   // плавно вспыхнуть и погаснуть
            if (flicker) k *= Random.Range(0.75f, 1f);
            light.intensity = intensity * k;
            yield return null;
        }

        Object.Destroy(go);
    }


    // =========================================
    // PROJECTILE (orb + trail + sparks)
    // =========================================

    public class Orb
    {
        public GameObject Root;
        public ParticleSystem Sparks;
        public Light Light;
    }

    public static Orb CreateOrb(Vector3 position, Color color, float size = 0.25f, float intensity = 4f)
    {
        GameObject root = new GameObject("VfxOrb");
        root.transform.position = position;

        // Ядро — частица, которая всё время висит в центре.
        ParticleSystem core = Particles("Core", position, Quaternion.identity, intensity);
        core.transform.SetParent(root.transform, true);
        ParticleSystem.MainModule coreMain = core.main;
        coreMain.loop = true;
        coreMain.duration = 1f;
        coreMain.simulationSpace = ParticleSystemSimulationSpace.Local;
        coreMain.startLifetime = 0.12f;
        coreMain.startSpeed = 0f;
        coreMain.startSize = size;
        coreMain.startColor = color;
        ParticleSystem.EmissionModule coreEmission = core.emission;
        coreEmission.rateOverTime = 60f;
        ParticleSystem.ShapeModule coreShape = core.shape;
        coreShape.enabled = false;
        core.Play();

        // Шлейф.
        TrailRenderer trail = root.AddComponent<TrailRenderer>();
        trail.time = 0.25f;
        trail.minVertexDistance = 0.03f;
        trail.widthCurve = AnimationCurve.EaseInOut(0f, size * 0.8f, 1f, 0f);
        trail.material = Glow(intensity * 0.8f);
        Gradient trailGradient = new Gradient();
        trailGradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(color, 0.4f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = trailGradient;
        trail.shadowCastingMode = ShadowCastingMode.Off;
        trail.receiveShadows = false;

        // Искры, отлетающие от снаряда.
        ParticleSystem sparks = Particles("Sparks", position, Quaternion.identity, intensity);
        sparks.transform.SetParent(root.transform, true);
        ParticleSystem.MainModule sparkMain = sparks.main;
        sparkMain.loop = true;
        sparkMain.duration = 1f;
        sparkMain.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
        sparkMain.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
        sparkMain.startSize = new ParticleSystem.MinMaxCurve(size * 0.15f, size * 0.35f);
        sparkMain.startColor = color;
        ParticleSystem.EmissionModule sparkEmission = sparks.emission;
        sparkEmission.rateOverDistance = 40f;
        ParticleSystem.ShapeModule sparkShape = sparks.shape;
        sparkShape.shapeType = ParticleSystemShapeType.Sphere;
        sparkShape.radius = size * 0.3f;
        ColorOverLife(sparks, Color.white, color);
        ShrinkOverLife(sparks);
        sparks.Play();

        Light light = root.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = WithAlpha(color, 1f);
        light.range = 2.5f;
        light.intensity = 2f;
        light.shadows = LightShadows.None;

        return new Orb { Root = root, Sparks = sparks, Light = light };
    }

    /// <summary>Погасить снаряд: перестать излучать и удалить, когда шлейф и искры догорят.</summary>
    public static void ReleaseOrb(Orb orb)
    {
        if (orb == null || orb.Root == null) return;

        foreach (ParticleSystem ps in orb.Root.GetComponentsInChildren<ParticleSystem>())
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);

        if (orb.Light != null) orb.Light.enabled = false;

        Object.Destroy(orb.Root, 0.6f);
    }


    // =========================================
    // POSITIONS
    // =========================================

    /// <summary>Точка на полу под позицией (чтобы кольца лежали на полу, а не в воздухе).</summary>
    public static Vector3 Ground(Vector3 position)
    {
        int mask = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Entity", "UI", "Ignore Raycast");

        if (Physics.Raycast(position + Vector3.up * 0.2f, Vector3.down, out RaycastHit hit, 5f, mask, QueryTriggerInteraction.Ignore))
            return hit.point + Vector3.up * 0.03f;

        return position;
    }
}
