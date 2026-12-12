
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;


// =========================================
// MUSIC STATES
// =========================================

public enum WinterMansionMusicStates
{
    Menu,
    Exploration,
    Puzzle,
    Combat
}


// =========================================
// AUDIO SYSTEM
// =========================================

[DefaultExecutionOrder(-100)]
public class AudioSystem : Singleton<AudioSystem>
{
    private bool _initialized;
    // =========================================
    // SOUND SYSTEM
    // =========================================

    [Header("Sound Effects System")]

    [SerializeField]
    private SoundSystem _soundSystem;


    // =========================================
    // AUDIO SOURCES
    // =========================================

    [Header("Audio Sources")]

    [SerializeField]
    private AudioSource _musicSourceA;

    [SerializeField]
    private AudioSource _musicSourceB;

    [SerializeField]
    private AudioSource _sfxSource;


    // =========================================
    // MUSIC CLIPS
    // =========================================

    [Header("Music Tracks")]

    [SerializeField]
    private AudioClip _menuMusic;

    [SerializeField]
    private AudioClip _explorationMusic;

    // Необязательный трек для головоломок.
    // Если не назначен, во время Puzzle музыка затихает.

    [SerializeField]
    private AudioClip _puzzleMusic;


    // =========================================
    // CROSSFADE SETTINGS
    // =========================================

    [Header("Crossfade Settings")]

    [SerializeField, Min(0f)]
    private float _crossfadeDuration = 2.5f;


    // =========================================
    // DEFAULT VOLUME
    // =========================================

    [Header("Default Volume")]

    [SerializeField, Range(0f, 1f)]
    private float _defaultMasterVolume = 1f;

    [SerializeField, Range(0f, 1f)]
    private float _defaultMusicVolume = 0.7f;

    [SerializeField, Range(0f, 1f)]
    private float _defaultSfxVolume = 1f;


    // =========================================
    // CURRENT VOLUME VALUES
    // =========================================

    private float _masterVolume;
    private float _musicVolume;
    private float _sfxVolume;

    private bool _isMuted;


    // =========================================
    // CURRENT GAME STATE
    // =========================================

    private bool _menuActive = true;
    private bool _puzzleActive;
    private bool _combatActive;

    private bool _deathAudioActive;


    // =========================================
    // MUSIC SOURCE WEIGHTS
    // =========================================

    // 0 = источник выключен.
    // 1 = источник играет на полной громкости музыки.

    private float _sourceAWeight;
    private float _sourceBWeight;

    private Coroutine _musicFadeCoroutine;


    // =========================================
    // COMBAT MANAGER SUBSCRIPTION
    // =========================================

    private CombatManager _boundCombatManager;


    // =========================================
    // PUBLIC VALUES
    // =========================================

    public float MasterVolume => _masterVolume;

    public float MusicVolume => _musicVolume;

    public float SfxVolume => _sfxVolume;

    public bool IsMuted => _isMuted;


    // =========================================
    // PLAYER PREFS KEYS
    // =========================================

    private const string MASTER_KEY = "WM_MasterVolume";
    private const string MUSIC_KEY = "WM_MusicVolume";
    private const string SFX_KEY = "WM_SfxVolume";
    private const string MUTE_KEY = "WM_Muted";


    // =========================================
    // INITIALIZATION
    // =========================================

    protected override void Awake()
    {
        base.Awake();

        // Если Singleton обнаружил дубликат,
        // не инициализируем его компоненты.

        if (Instance != this)
            return;

        // Ищем SoundSystem внутри AudioSystem,
        // если ссылка не назначена вручную.

        if (_soundSystem == null)
        {
            _soundSystem =
                GetComponentInChildren<SoundSystem>(true);
        }

        if (_soundSystem == null)
        {
            Debug.LogError(
                "AudioSystem: SoundSystem is not assigned.",
                this
            );
        }

        // Загружаем настройки.
        LoadVolumeSettings();

        // Настраиваем музыкальные источники.
        ConfigureMusicSource(_musicSourceA);
        ConfigureMusicSource(_musicSourceB);

        // Настраиваем источник звуковых эффектов.
        if (_sfxSource != null)
        {
            _sfxSource.playOnAwake = false;
            _sfxSource.loop = false;
            _sfxSource.spatialBlend = 0f;
        }

        ApplyVolumeSettings();
        _initialized = true;
    }


    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }


    private void Start()
    {
        // При запуске Boot CombatManager ещё может отсутствовать.
        // Поэтому дополнительно подписываемся после загрузки уровня.

        BindCombatManager();

        ApplyVolumeSettings();

        RefreshMusic();
    }
    private void Update()
    {
        // Проверяем, появился ли новый CombatManager.
        CombatManager currentManager = CombatManager.Instance;

        if (currentManager == _boundCombatManager)
            return;

        // Подключаемся к новому менеджеру.
        BindCombatManager();

        // Обновляем музыкальное состояние.
        RefreshMusic();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;

        UnbindCombatManager();
    }


    protected override void OnDestroy()
    {
        if (Instance == this && _initialized)
        {
            UnbindCombatManager();
            SaveVolumeSettings();
        }

        base.OnDestroy();
    }

    private void OnApplicationQuit()
    {
        SaveVolumeSettings();
    }


    private void OnApplicationPause(bool pause)
    {
        if (pause)
            SaveVolumeSettings();
    }


    // =========================================
    // AUDIO SOURCE CONFIGURATION
    // =========================================

    private void ConfigureMusicSource(AudioSource source)
    {
        if (source == null)
            return;

        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = 0f;
    }


    // =========================================
    // SCENE CHANGES
    // =========================================

    private void HandleSceneLoaded(
        Scene scene,
        LoadSceneMode mode)
    {
        // После загрузки нового уровня
        // получаем новый CombatManager.

        BindCombatManager();

        // Обновляем громкость и музыку.
        ApplyVolumeSettings();

        RefreshMusic();
    }


    // =========================================
    // COMBAT MANAGER
    // =========================================

    private void BindCombatManager()
    {
        CombatManager manager = CombatManager.Instance;


        // Если уже подключены к нужному менеджеру,
        // повторно ничего не делаем.

        if (manager == _boundCombatManager)
            return;


        // Убираем старую подписку.

        UnbindCombatManager();


        // Запоминаем новый CombatManager.

        _boundCombatManager = manager;


        // Если менеджера пока нет,
        // значит, бой не активен.

        if (_boundCombatManager == null)
        {
            _combatActive = false;
            return;
        }


        // Подписываемся на события.

        _boundCombatManager.OnCombatStarted +=
            HandleCombatStarted;

        _boundCombatManager.OnCombatEnded +=
            HandleCombatEnded;


        // Считываем состояние боя.
        // Это важно, если подключились уже после его начала.

        _combatActive = CombatManager.combatActive;


        Debug.Log(
            "[AudioSystem] Successfully connected to CombatManager."
        );
    }


    private void UnbindCombatManager()
    {
        if (_boundCombatManager == null)
            return;

        _boundCombatManager.OnCombatStarted -=
            HandleCombatStarted;

        _boundCombatManager.OnCombatEnded -=
            HandleCombatEnded;

        _boundCombatManager = null;
    }


    private void HandleCombatStarted(
        IReadOnlyList<Combatant> combatants)
    {
        _combatActive = true;

        RefreshMusic();
    }


    private void HandleCombatEnded()
    {
        _combatActive = false;

        RefreshMusic();
    }


    // =========================================
    // MUSIC STATE CONTROL
    // =========================================
// =========================================
// STOP WORLD MUSIC FOR COMBAT
// =========================================

    private void StopWorldMusicForCombat()
    {
        // Останавливаем возможный Crossfade.
        StopCurrentFade();


        // Останавливаем первый музыкальный источник.

        if (_musicSourceA != null)
        {
            _musicSourceA.Stop();

            SetSourceWeight(
                _musicSourceA,
                0f
            );
        }


        // Останавливаем второй музыкальный источник.

        if (_musicSourceB != null)
        {
            _musicSourceB.Stop();

            SetSourceWeight(
                _musicSourceB,
                0f
            );
        }


        // Обновляем громкость.

        ApplyMusicVolumes();


        Debug.Log(
            "[AudioSystem] World music stopped. Combat music can play."
        );
    }
    public void SetMenuActive(bool active)
    {
        if (_menuActive == active)
            return;

        _menuActive = active;

        RefreshMusic();
    }


    public void SetPuzzleActive(bool active)
    {
        if (_puzzleActive == active)
            return;

        _puzzleActive = active;

        RefreshMusic();
    }


    // =========================================
    // SELECT CURRENT MUSIC
    // =========================================

    private WinterMansionMusicStates GetDesiredMusicState()
    {
        // Приоритет:
        // Menu > Puzzle > Combat > Exploration.

        if (_menuActive)
            return WinterMansionMusicStates.Menu;

        if (_puzzleActive)
            return WinterMansionMusicStates.Puzzle;

        if (_combatActive)
            return WinterMansionMusicStates.Combat;

        return WinterMansionMusicStates.Exploration;
    }


    private AudioClip GetMusicClip(
        WinterMansionMusicStates state)
    {
        switch (state)
        {
            case WinterMansionMusicStates.Menu:

                return _menuMusic;


            case WinterMansionMusicStates.Exploration:

                return _explorationMusic;


            case WinterMansionMusicStates.Puzzle:

                return _puzzleMusic;


            case WinterMansionMusicStates.Combat:

                // В исходном проекте для боя
                // используется отдельный CombatMusicController.
                // Поэтому здесь обычную музыку не запускаем.

                return null;


            default:

                return null;
        }
    }


    private void RefreshMusic()
    {
        if (_deathAudioActive)
            return;


        WinterMansionMusicStates state =
            GetDesiredMusicState();


        // При начале боя полностью останавливаем
        // обычную музыку исследования.

        if (state == WinterMansionMusicStates.Combat)
        {
            StopWorldMusicForCombat();
            return;
        }


        AudioClip targetClip = GetMusicClip(state);

        if (targetClip == null)
        {
            // Для Combat и неназначенного Puzzle это ожидаемо.
            if (state == WinterMansionMusicStates.Menu ||
                state == WinterMansionMusicStates.Exploration)
            {
                Debug.LogWarning(
                    $"AudioSystem: music clip is not assigned for {state}.",
                    this
                );
            }

            CrossfadeToSilence();

            return;
        }

        CrossfadeTo(targetClip);
    }


    // =========================================
    // GET CURRENT MUSIC SOURCE
    // =========================================

    private AudioSource GetLoudestPlayingSource()
    {
        bool aPlaying =
            _musicSourceA != null &&
            _musicSourceA.isPlaying;

        bool bPlaying =
            _musicSourceB != null &&
            _musicSourceB.isPlaying;

        if (!aPlaying && !bPlaying)
            return null;

        if (aPlaying && !bPlaying)
            return _musicSourceA;

        if (!aPlaying && bPlaying)
            return _musicSourceB;

        return _sourceAWeight >= _sourceBWeight
            ? _musicSourceA
            : _musicSourceB;
    }


    private AudioSource GetOtherSource(AudioSource source)
    {
        if (source == _musicSourceA)
            return _musicSourceB;

        return _musicSourceA;
    }


    private float GetSourceWeight(AudioSource source)
    {
        if (source == null)
            return 0f;

        if (source == _musicSourceA)
            return _sourceAWeight;

        if (source == _musicSourceB)
            return _sourceBWeight;

        return 0f;
    }


    private void SetSourceWeight(
        AudioSource source,
        float weight)
    {
        if (source == null)
            return;

        if (source == _musicSourceA)
        {
            _sourceAWeight = Mathf.Clamp01(weight);
        }
        else if (source == _musicSourceB)
        {
            _sourceBWeight = Mathf.Clamp01(weight);
        }
    }


    // =========================================
    // CROSSFADE TO MUSIC
    // =========================================

    private void CrossfadeTo(AudioClip clip)
    {
        if (clip == null)
            return;

        if (_musicSourceA == null ||
            _musicSourceB == null)
        {
            Debug.LogError(
                "AudioSystem: assign both MusicSourceA and MusicSourceB!",
                this
            );

            return;
        }

        AudioSource outgoing =
            GetLoudestPlayingSource();

        // Если нужный трек уже играет,
        // не запускаем его заново.

        if (outgoing != null &&
            outgoing.clip == clip)
        {
            StopCurrentFade();

            AudioSource other = GetOtherSource(outgoing);

            if (other != null)
            {
                other.Stop();

                SetSourceWeight(other, 0f);
            }

            SetSourceWeight(outgoing, 1f);

            ApplyMusicVolumes();

            return;
        }

        StopCurrentFade();

        AudioSource incoming;

        if (outgoing != null)
        {
            incoming = GetOtherSource(outgoing);
        }
        else
        {
            incoming = _musicSourceA;
        }

        float outgoingWeight = outgoing != null
            ? GetSourceWeight(outgoing)
            : 0f;

        // Подготавливаем новый источник.

        incoming.Stop();

        incoming.clip = clip;
        incoming.loop = true;
        incoming.time = 0f;

        incoming.Play();

        SetSourceWeight(incoming, 0f);

        ApplyMusicVolumes();

        _musicFadeCoroutine = StartCoroutine(
            CrossfadeRoutine(
                outgoing,
                incoming,
                outgoingWeight
            )
        );
    }


    private IEnumerator CrossfadeRoutine(
        AudioSource outgoing,
        AudioSource incoming,
        float outgoingStartWeight)
    {
        float elapsed = 0f;

        // Если продолжительность перехода равна нулю,
        // сразу переключаем музыку.

        if (_crossfadeDuration <= 0f)
        {
            if (outgoing != null)
            {
                outgoing.Stop();

                SetSourceWeight(outgoing, 0f);
            }

            SetSourceWeight(incoming, 1f);

            ApplyMusicVolumes();

            _musicFadeCoroutine = null;

            yield break;
        }

        while (elapsed < _crossfadeDuration)
        {
            // Используем unscaledDeltaTime,
            // чтобы музыка работала во время паузы.

            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(
                elapsed / _crossfadeDuration
            );

            t = Mathf.SmoothStep(0f, 1f, t);

            if (outgoing != null)
            {
                SetSourceWeight(
                    outgoing,
                    Mathf.Lerp(
                        outgoingStartWeight,
                        0f,
                        t
                    )
                );
            }

            SetSourceWeight(incoming, t);

            ApplyMusicVolumes();

            yield return null;
        }

        if (outgoing != null)
        {
            outgoing.Stop();

            SetSourceWeight(outgoing, 0f);
        }

        SetSourceWeight(incoming, 1f);

        ApplyMusicVolumes();

        _musicFadeCoroutine = null;
    }


    // =========================================
    // CROSSFADE TO SILENCE
    // =========================================

    private void CrossfadeToSilence()
    {
        StopCurrentFade();

        if (_musicSourceA == null &&
            _musicSourceB == null)
        {
            return;
        }

        _musicFadeCoroutine = StartCoroutine(
            FadeAllMusicOut()
        );
    }


    private IEnumerator FadeAllMusicOut()
    {
        float startA = _sourceAWeight;
        float startB = _sourceBWeight;

        float elapsed = 0f;

        if (_crossfadeDuration > 0f)
        {
            while (elapsed < _crossfadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;

                float t = Mathf.Clamp01(
                    elapsed /
                    Mathf.Max(_crossfadeDuration, 0.001f)
                );

                t = Mathf.SmoothStep(0f, 1f, t);

                SetSourceWeight(
                    _musicSourceA,
                    Mathf.Lerp(startA, 0f, t)
                );

                SetSourceWeight(
                    _musicSourceB,
                    Mathf.Lerp(startB, 0f, t)
                );

                ApplyMusicVolumes();

                yield return null;
            }
        }

        if (_musicSourceA != null)
            _musicSourceA.Stop();

        if (_musicSourceB != null)
            _musicSourceB.Stop();

        _sourceAWeight = 0f;
        _sourceBWeight = 0f;

        ApplyMusicVolumes();

        _musicFadeCoroutine = null;
    }


    private void StopCurrentFade()
    {
        if (_musicFadeCoroutine != null)
        {
            StopCoroutine(_musicFadeCoroutine);

            _musicFadeCoroutine = null;
        }
    }


    // =========================================
    // PLAY SOUND BY ID
    // =========================================

    // Используется старым AudioSystem.
    //
    // Пример:
    // AudioSystem.Instance.PlaySound("click");

    public void PlaySound(string id)
    {
        if (_soundSystem == null)
        {
            Debug.LogWarning(
                "AudioSystem: SoundSystem is missing.",
                this
            );

            return;
        }

        _soundSystem.Play(id);
    }


    // =========================================
    // PLAY SOUND BY AUDIO CLIP
    // =========================================

    // Используется для звуков атаки,
    // головоломок и других игровых эффектов.

    public void PlaySfx(
        AudioClip clip,
        float volumeScale = 1f)
    {
        if (_deathAudioActive ||
            clip == null ||
            _sfxSource == null)
        {
            return;
        }

        if (_isMuted || _sfxVolume <= 0f)
            return;

        _sfxSource.PlayOneShot(
            clip,
            Mathf.Clamp01(volumeScale)
        );
    }


    // =========================================
    // VOLUME CONTROL
    // =========================================

    public void SetMasterVolume(float value)
    {
        _masterVolume = Mathf.Clamp01(value);

        ApplyVolumeSettings();

        SaveVolumeSettings();
    }


    public void SetMusicVolume(float value)
    {
        _musicVolume = Mathf.Clamp01(value);

        ApplyMusicVolumes();

        SaveVolumeSettings();
    }


    public void SetSfxVolume(float value)
    {
        _sfxVolume = Mathf.Clamp01(value);

        ApplyVolumeSettings();

        SaveVolumeSettings();
    }


    public void SetMuteAll(bool muted)
    {
        _isMuted = muted;

        ApplyVolumeSettings();

        SaveVolumeSettings();
    }


    private void ApplyVolumeSettings()
    {
        // Общая громкость игры.

        if (!_deathAudioActive)
        {
            AudioListener.volume = _isMuted
                ? 0f
                : _masterVolume;
        }

        // Громкость источника прямых SFX.

        if (_sfxSource != null)
        {
            _sfxSource.volume = _sfxVolume;
        }

        ApplyMusicVolumes();
    }


    private void ApplyMusicVolumes()
    {
        if (_musicSourceA != null)
        {
            _musicSourceA.volume =
                _musicVolume * _sourceAWeight;
        }

        if (_musicSourceB != null)
        {
            _musicSourceB.volume =
                _musicVolume * _sourceBWeight;
        }
    }


    // =========================================
    // DEATH AUDIO
    // =========================================

    // Вызывается из DeathSequenceController,
    // когда начинается последовательность смерти игрока.

    public void BeginDeathAudio()
    {
        if (_deathAudioActive)
            return;

        _deathAudioActive = true;

        // Останавливаем текущий музыкальный переход.

        StopCurrentFade();

        // Находим источник, который сейчас слышен громче.

        AudioSource dominantSource =
            GetLoudestPlayingSource();

        if (dominantSource != null)
        {
            AudioSource otherSource =
                GetOtherSource(dominantSource);

            // Останавливаем второй источник.

            if (otherSource != null)
            {
                otherSource.Stop();

                SetSourceWeight(otherSource, 0f);
            }

            // Оставляем основную музыку.

            SetSourceWeight(dominantSource, 1f);

            ApplyMusicVolumes();
        }

        Debug.Log(
            "AudioSystem: Death audio transition started."
        );
    }


    // =========================================
    // LOAD SETTINGS
    // =========================================

    private void LoadVolumeSettings()
    {
        _masterVolume = PlayerPrefs.GetFloat(
            MASTER_KEY,
            _defaultMasterVolume
        );

        _musicVolume = PlayerPrefs.GetFloat(
            MUSIC_KEY,
            _defaultMusicVolume
        );

        _sfxVolume = PlayerPrefs.GetFloat(
            SFX_KEY,
            _defaultSfxVolume
        );

        _isMuted = PlayerPrefs.GetInt(
            MUTE_KEY,
            0
        ) == 1;
    }


    // =========================================
    // SAVE SETTINGS
    // =========================================

    private void SaveVolumeSettings()
    {
        PlayerPrefs.SetFloat(
            MASTER_KEY,
            _masterVolume
        );

        PlayerPrefs.SetFloat(
            MUSIC_KEY,
            _musicVolume
        );

        PlayerPrefs.SetFloat(
            SFX_KEY,
            _sfxVolume
        );

        PlayerPrefs.SetInt(
            MUTE_KEY,
            _isMuted ? 1 : 0
        );

        PlayerPrefs.Save();
    }
}
