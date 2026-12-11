using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class DeathVignette : MonoBehaviour
{
    //Gromkost
    [SerializeField] private Volume _globalVolume;
    
    //Vignette Settings
    [SerializeField, Range(0f, 1f)] private float _finalIntensity = 0.9f;

    [SerializeField, Range(0f, 1f)] private float _finalSmoothness = 0.9f;

    private Vignette _vignette;

    private float _initialIntensity;
    private float _initialSmoothness;

    public bool Initialize()
    {
        _globalVolume = FindFirstObjectByType<Volume>();

        if (_globalVolume == null)
        {
            Debug.LogError("Pipec smert ne nacinaetsa");
            return false;
        }

        VolumeProfile profile = _globalVolume.profile;

        if (profile == null || !profile.TryGet(out _vignette))
        {
            Debug.LogError("Smert ne naidena");
            return false;
        }

        _initialIntensity = _vignette.intensity.value;
        _initialSmoothness = _vignette.smoothness.value;
        
        return true;
    }
    public void SetProgress(float progress)
    {
        if (_vignette == null)
            return;

        progress = Mathf.Clamp01(progress);

        _vignette.active = true;
        _vignette.color.Override(Color.black);

        _vignette.intensity.overrideState = true;
        _vignette.smoothness.overrideState = true;

        _vignette.intensity.value = Mathf.Lerp(
            _initialIntensity,
            _finalIntensity,
            progress
        );

        _vignette.smoothness.value = Mathf.Lerp(
            _initialSmoothness,
            _finalSmoothness,
            progress
        );
    }


    public void ResetVignette()
    {
        if (_vignette == null)
            return;

        _vignette.intensity.value = _initialIntensity;
        _vignette.smoothness.value = _initialSmoothness;
    }
}
