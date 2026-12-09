using UnityEngine;

/// <summary>
/// Проигрывает короткие звуки (SFX) по строковому ID.
///
/// Громкость = SFX-громкость из настроек (WinterMansionAudioManager)
///           × локальная громкость звука (Overrides) или Default Volume.
/// Общая громкость и Mute уже применяются через AudioListener (WinterMansionAudioManager).
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class SoundSystem : MonoBehaviour
{
    [Header("Sounds")]
    [SerializeField, SerializedDictionary("Sound ID", "Audio Clip")]
    private SerializedDictionary<string, AudioClip> _sounds = new SerializedDictionary<string, AudioClip>();

    [Space(50)]
    [Header("Overrides")]
    [SerializeField, Range(0f, 1f)] private float _defaultVolume = 1f;

    [SerializeField, SerializedDictionary("Sound ID", "Local Volume")]
    private SerializedDictionary<string, float> _overriddenVolumes = new SerializedDictionary<string, float>();

    private AudioSource _audioSource;


    private void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
    }


    public void Play(string soundID)
    {
        if (!_sounds.TryGetValue(soundID, out AudioClip clip) || clip == null)
        {
            Debug.LogWarning($"SoundSystem: no clip for sound ID '{soundID}'.", this);
            return;
        }

        float volume = SettingsSfxVolume() * _overriddenVolumes.GetValueOrDefault(soundID, _defaultVolume);

        _audioSource.PlayOneShot(clip, volume);
    }


    public bool HasSound(string soundID) => _sounds.ContainsKey(soundID);


    // Вместо [Inject] SettingsConfig — громкость SFX из существующего менеджера звука.
    private static float SettingsSfxVolume()
    {
        AudioSystem audio = AudioSystem.Instance;

        return audio != null ? audio.SfxVolume : 1f;
    }


#if UNITY_EDITOR
    // Пустые/повторяющиеся ключи подсвечиваются в инспекторе.
    // Проверить из кода: _sounds.Validate() / _sounds.LogValidation(this, "_sounds").
    [ContextMenu("Validate Sounds")]
    private void ValidateInConsole()
    {
        bool ok = _sounds.LogValidation(this, nameof(_sounds));
        ok &= _overriddenVolumes.LogValidation(this, nameof(_overriddenVolumes));

        foreach (var pair in _overriddenVolumes)
        {
            if (!_sounds.ContainsKey(pair.Key))
            {
                ok = false;
                Debug.LogWarning($"[_overriddenVolumes] '{pair.Key}' has no clip in Sounds.", this);
            }
        }

        if (ok) Debug.Log("SoundSystem: all sound IDs are valid.", this);
    }
#endif
}
