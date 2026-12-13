using UnityEngine;

public class HeartbeatAudio : MonoBehaviour
{
    //Audio 
    [SerializeField] private AudioSource _heartbeatSource;
    [SerializeField] private AudioClip _heartbeatClip;
    
    //Nastroiky
    [SerializeField, Range(0f, 1f)] private float _maximumVolume = 0.95f;
    [SerializeField] private float _finalPitch = 1.15f;
    [SerializeField] private float _startPitch = 0.9f;

    private float _targetVolume;

    public void Initialize()
    {
        if (_heartbeatSource == null)
        {
            _heartbeatSource = GetComponent<AudioSource>();
        }

        if (_heartbeatSource == null)
        {
            Debug.LogError("Gde ZVUK?!");
            return;
        }

        _heartbeatSource.playOnAwake = false;
        _heartbeatSource.loop = true;
        _heartbeatSource.spatialBlend = 0f;

        _heartbeatSource.ignoreListenerPause = true;

        if (_heartbeatClip != null)
        {
            _heartbeatSource.clip = _heartbeatClip;
        }

        _heartbeatSource.volume = 0f;
        _heartbeatSource.pitch = _startPitch;
    }

    public void Play(bool muted, float masterVolume)
    {
        if (_heartbeatSource == null || _heartbeatSource.clip == null)
        {
            Debug.LogError("Gde serdce?!");
            return;
        }
//Меняет звук нам тут
        _targetVolume = muted ? 0f : _maximumVolume * Mathf.Clamp01(masterVolume);
        
        _heartbeatSource.Stop();

        _heartbeatSource.volume = 0f;
        _heartbeatSource.pitch = _startPitch;

        _heartbeatSource.ignoreListenerVolume = true;
        _heartbeatSource.Play();
    }

    public void SetProgress(float progress)
    {
        if (_heartbeatSource == null || !_heartbeatSource.isPlaying)
        {
            return;
        }

        progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress));

        _heartbeatSource.volume = Mathf.Lerp(0f, _targetVolume, progress);

        _heartbeatSource.pitch = Mathf.Lerp(_startPitch, _finalPitch, progress);
    }

    public void Stop()
    {
        if (_heartbeatSource != null)
        {
            _heartbeatSource.Stop();
        }
    }
}
