using System.Collections;
using UnityEngine;

/// <summary>
/// Выключает свет на старте туториала и плавно включает его обратно.
/// </summary>
public class TutorialLights : MonoBehaviour
{
    [Tooltip("Источники света, которые гаснут после падения.")]
    [SerializeField] private Light[] _lights;

    [Tooltip("Также приглушить окружающее освещение (Environment Lighting).")]
    [SerializeField] private bool _dimAmbient = true;
    [SerializeField, Range(0f, 1f)] private float _darkAmbientMultiplier = 0.15f;

    [SerializeField, Min(0f)] private float _fadeOnDuration = 2f;

    private float[] _intensities;
    private float _ambientIntensity;
    private Color _ambientColor;
    private bool _captured;
    private bool _isOff;


    private void Capture()
    {
        if (_captured) return;
        _captured = true;

        _intensities = new float[_lights.Length];
        for (int i = 0; i < _lights.Length; i++)
            _intensities[i] = _lights[i] != null ? _lights[i].intensity : 0f;

        _ambientIntensity = RenderSettings.ambientIntensity;
        _ambientColor = RenderSettings.ambientLight;
    }


    public void TurnOffInstant()
    {
        if (_isOff) return;

        Capture();
        StopAllCoroutines();   // мог идти FadeOn
        _isOff = true;

        foreach (Light l in _lights)
            if (l != null) l.intensity = 0f;

        if (_dimAmbient)
        {
            RenderSettings.ambientIntensity = _ambientIntensity * _darkAmbientMultiplier;
            RenderSettings.ambientLight = _ambientColor * _darkAmbientMultiplier;
        }
    }


    public void FadeOn()
    {
        if (!_isOff) return;
        _isOff = false;

        StopAllCoroutines();
        StartCoroutine(FadeOnRoutine());
    }


    private IEnumerator FadeOnRoutine()
    {
        float elapsed = 0f;

        while (elapsed < _fadeOnDuration)
        {
            elapsed += Time.deltaTime;
            Apply(Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / _fadeOnDuration)));
            yield return null;
        }

        Apply(1f);
    }


    private void Apply(float t)
    {
        for (int i = 0; i < _lights.Length; i++)
            if (_lights[i] != null) _lights[i].intensity = _intensities[i] * t;

        if (_dimAmbient)
        {
            float k = Mathf.Lerp(_darkAmbientMultiplier, 1f, t);
            RenderSettings.ambientIntensity = _ambientIntensity * k;
            RenderSettings.ambientLight = _ambientColor * k;
        }
    }


    private void OnDestroy()
    {
        // RenderSettings живут дольше сцены в редакторе — возвращаем как было.
        if (_captured && _dimAmbient)
        {
            RenderSettings.ambientIntensity = _ambientIntensity;
            RenderSettings.ambientLight = _ambientColor;
        }
    }
}
