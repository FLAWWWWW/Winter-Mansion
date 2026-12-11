using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Визуал цепной молнии.
///
/// Каждый прыжок:
///  1. ломаная молния «прорастает» от предыдущей точки к цели (два LineRenderer:
///     тонкое яркое ядро + широкое полупрозрачное свечение, HDR-цвет → Bloom);
///  2. в момент касания — урон (callback), сноп искр (ParticleSystem) и вспышка света;
///  3. молния ещё немного дрожит и гаснет, а разряд уже прыгает дальше.
///
/// Всё создаётся кодом — префаб не обязателен. Чтобы настроить вид,
/// сделай префаб с этим компонентом и положи его в SpellData.effectPrefab.
/// </summary>
public class ChainLightningEffect : MonoBehaviour
{
    [Header("Colors")]
    [SerializeField] private Color _coreColor = new Color(0.85f, 0.95f, 1f, 1f);
    [SerializeField] private Color _glowColor = new Color(0.35f, 0.6f, 1f, 0.45f);
    [Tooltip("HDR-яркость (>1 — светится через Bloom).")]
    [SerializeField, Min(0f)] private float _intensity = 4f;
    [Tooltip("Свой материал (необязательно). По умолчанию — Sprites/Default.")]
    [SerializeField] private Material _material;

    [Header("Bolt Shape")]
    [SerializeField, Min(0.001f)] private float _coreWidth = 0.06f;
    [SerializeField, Min(0.001f)] private float _glowWidth = 0.28f;
    [Tooltip("Изломов на метр.")]
    [SerializeField, Min(1f)] private float _segmentsPerUnit = 5f;
    [Tooltip("Насколько сильно молния виляет в стороны.")]
    [SerializeField, Min(0f)] private float _jaggedness = 0.3f;
    [Tooltip("Как часто молния перерисовывается (дрожание).")]
    [SerializeField, Min(0.01f)] private float _flickerInterval = 0.03f;

    [Header("Timing")]
    [Tooltip("Время полёта разряда до цели.")]
    [SerializeField, Min(0f)] private float _travelTime = 0.09f;
    [Tooltip("Пауза перед следующим прыжком.")]
    [SerializeField, Min(0f)] private float _hopDelay = 0.08f;
    [Tooltip("Сколько молния висит после попадания.")]
    [SerializeField, Min(0f)] private float _lingerTime = 0.35f;

    [Header("Aim")]
    [Tooltip("Высота точки вылета над pivot кастера.")]
    [SerializeField] private float _casterHeight = 0.6f;
    [Tooltip("Смещение точки попадания над pivot врага.")]
    [SerializeField] private float _targetHeight = 0.2f;

    [Header("Impact")]
    [SerializeField] private bool _sparks = true;
    [SerializeField, Min(0)] private int _sparkCount = 28;
    [SerializeField] private bool _flashLight = true;
    [SerializeField, Min(0f)] private float _lightIntensity = 6f;
    [SerializeField, Min(0f)] private float _lightRange = 4f;
    [SerializeField, Min(0f)] private float _lightDuration = 0.25f;

    public float CasterHeight => _casterHeight;

    private Material _runtimeMaterial;


    // =========================================
    // PUBLIC
    // =========================================

    /// <param name="onHit">Вызывается в момент попадания: (номер прыжка, цель).</param>
    public void Play(Vector3 origin, List<EntityController> targets, Action<int, EntityController> onHit)
    {
        StartCoroutine(PlayRoutine(origin, targets, onHit));
    }


    // =========================================
    // SEQUENCE
    // =========================================

    private IEnumerator PlayRoutine(Vector3 origin, List<EntityController> targets, Action<int, EntityController> onHit)
    {
        Vector3 from = origin;

        for (int i = 0; i < targets.Count; i++)
        {
            EntityController target = targets[i];

            // Цель погибла от предыдущего удара или исчезла — цепь обрывается.
            if (target == null)
                break;

            Vector3 to = target.transform.position + Vector3.up * _targetHeight;

            StartCoroutine(BoltRoutine(from, to));

            if (_travelTime > 0f)
                yield return new WaitForSeconds(_travelTime);

            onHit?.Invoke(i, target);
            SpawnImpact(to);

            from = to;

            if (_hopDelay > 0f)
                yield return new WaitForSeconds(_hopDelay);
        }

        // Ждём, пока погаснет последняя молния, и убираем объект.
        yield return new WaitForSeconds(_lingerTime + _travelTime + 0.1f);

        Destroy(gameObject);
    }


    // =========================================
    // BOLT
    // =========================================

    private IEnumerator BoltRoutine(Vector3 from, Vector3 to)
    {
        GameObject boltObject = new GameObject("Bolt");
        boltObject.transform.SetParent(transform, false);

        LineRenderer glow = CreateLine(boltObject, "Glow", _glowWidth, _glowColor);
        LineRenderer core = CreateLine(boltObject, "Core", _coreWidth, _coreColor);

        float total = _travelTime + _lingerTime;
        float elapsed = 0f;
        float nextFlicker = 0f;

        while (elapsed < total)
        {
            elapsed += Time.deltaTime;

            // Разряд «прорастает» к цели.
            float grow = _travelTime > 0f ? Mathf.Clamp01(elapsed / _travelTime) : 1f;
            Vector3 end = Vector3.Lerp(from, to, grow);

            // После попадания — гаснет.
            float fade = elapsed <= _travelTime
                ? 1f
                : 1f - Mathf.Clamp01((elapsed - _travelTime) / Mathf.Max(0.0001f, _lingerTime));

            if (elapsed >= nextFlicker)
            {
                nextFlicker = elapsed + _flickerInterval;

                Vector3[] points = BuildBoltPoints(from, end);
                ApplyPoints(core, points);

                // Свечение повторяет ядро, но с другим случайным разбросом — выглядит «живее».
                ApplyPoints(glow, BuildBoltPoints(from, end));
            }

            SetFade(core, _coreColor, _coreWidth, fade);
            SetFade(glow, _glowColor, _glowWidth, fade);

            yield return null;
        }

        Destroy(boltObject);
    }

    private Vector3[] BuildBoltPoints(Vector3 from, Vector3 to)
    {
        Vector3 dir = to - from;
        float length = dir.magnitude;

        int count = Mathf.Max(2, Mathf.CeilToInt(length * _segmentsPerUnit) + 1);
        Vector3[] points = new Vector3[count];

        for (int k = 0; k < count; k++)
        {
            float t = (float)k / (count - 1);
            Vector3 p = Vector3.Lerp(from, to, t);

            // Отклонение в плоскости поперёк молнии, 0 на концах.
            if (k > 0 && k < count - 1 && length > 0.001f)
            {
                Vector3 offset = Vector3.ProjectOnPlane(UnityEngine.Random.insideUnitSphere, dir / length);
                p += offset * _jaggedness * Mathf.Sin(t * Mathf.PI);
            }

            points[k] = p;
        }

        return points;
    }

    private static void ApplyPoints(LineRenderer line, Vector3[] points)
    {
        line.positionCount = points.Length;
        line.SetPositions(points);
    }

    private void SetFade(LineRenderer line, Color color, float width, float fade)
    {
        Color c = color;
        c.a *= fade;
        line.startColor = c;
        line.endColor = c;
        line.widthMultiplier = width * Mathf.Lerp(0.3f, 1f, fade);
    }

    private LineRenderer CreateLine(GameObject parent, string lineName, float width, Color color)
    {
        GameObject go = new GameObject(lineName);
        go.transform.SetParent(parent.transform, false);

        LineRenderer line = go.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.material = GetMaterial();
        line.widthMultiplier = width;
        line.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0.6f);
        line.numCapVertices = 4;
        line.numCornerVertices = 2;
        line.alignment = LineAlignment.View;
        line.textureMode = LineTextureMode.Stretch;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.startColor = color;
        line.endColor = color;
        line.positionCount = 0;

        return line;
    }


    // =========================================
    // IMPACT
    // =========================================

    private void SpawnImpact(Vector3 position)
    {
        if (_sparks && _sparkCount > 0)
            SpawnSparks(position);

        if (_flashLight)
            StartCoroutine(FlashRoutine(position));
    }

    private void SpawnSparks(Vector3 position)
    {
        GameObject go = new GameObject("Sparks");
        go.transform.position = position;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.duration = 0.3f;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 7f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
        main.startColor = new ParticleSystem.MinMaxGradient(_coreColor, new Color(_glowColor.r, _glowColor.g, _glowColor.b, 1f));
        main.gravityModifier = 0.6f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = Mathf.Max(_sparkCount, 1);

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)_sparkCount) });

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.12f;

        ParticleSystem.ColorOverLifetimeModule colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        colorOverLifetime.color = gradient;

        ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.material = GetMaterial();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;   // искры-«чёрточки»
        renderer.velocityScale = 0.04f;
        renderer.lengthScale = 1.5f;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        ps.Play();
        Destroy(go, 1f);
    }

    private IEnumerator FlashRoutine(Vector3 position)
    {
        GameObject go = new GameObject("Flash");
        go.transform.position = position;

        Light light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(_glowColor.r, _glowColor.g, _glowColor.b, 1f);
        light.range = _lightRange;
        light.intensity = _lightIntensity;
        light.shadows = LightShadows.None;

        float elapsed = 0f;
        while (elapsed < _lightDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / _lightDuration);
            // Резкая вспышка + мерцание.
            light.intensity = _lightIntensity * (1f - t) * UnityEngine.Random.Range(0.7f, 1f);
            yield return null;
        }

        Destroy(go);
    }


    // =========================================
    // MATERIAL
    // =========================================

    private Material GetMaterial()
    {
        if (_runtimeMaterial != null)
            return _runtimeMaterial;

        _runtimeMaterial = _material != null
            ? new Material(_material)
            : new Material(Shader.Find("Sprites/Default"));

        // HDR-тинт: вершинные цвета ограничены 0..1, яркость даём через цвет материала.
        _runtimeMaterial.color = new Color(_intensity, _intensity, _intensity, 1f);

        return _runtimeMaterial;
    }

    private void OnDestroy()
    {
        if (_runtimeMaterial != null)
            Destroy(_runtimeMaterial);
    }
}
