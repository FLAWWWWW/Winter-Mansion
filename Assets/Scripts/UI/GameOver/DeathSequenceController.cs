
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class DeathSequenceController : MonoBehaviour
{
    public static DeathSequenceController Instance { get; private set; }

    [Header("Visual References")]
    [SerializeField] private Volume _globalVolume;
    [SerializeField] private CanvasGroup _blackFadeGroup;

    [SerializeField] private GameObject _gameOverRoot;
    [SerializeField] private CanvasGroup _gameOverCanvasGroup;

    [Header("Delayed Buttons")]
    [SerializeField] private CanvasGroup _buttonsCanvasGroup;

    [SerializeField, Min(0f)]
    private float _buttonsAppearDelay = 1f;

    [SerializeField, Min(0f)]
    private float _buttonsFadeDuration = 0.4f;
    
    [SerializeField] private RectTransform _buttonsRectTransform;

    [SerializeField, Min(0f)]
    private float _buttonsSlideDistance = 40f;

    private Vector2 _buttonsFinalPosition;
    private Vector3 _buttonsFinalScale;

    [Header("Vignette Settings")]
    [SerializeField, Min(0f)]
    private float _vignetteDuration = 2f;

    [SerializeField, Range(0f, 1f)]
    private float _finalVignetteIntensity = 0.9f;

    [SerializeField, Range(0f, 1f)]
    private float _finalVignetteSmoothness = 0.9f;

    [SerializeField, Min(0.1f)]
    private float _accelerationPower = 2f;

    [Header("Black Screen")]
    [SerializeField, Min(0f)]
    private float _blackFadeDuration = 0.25f;

    [Header("Game Over Animation")]
    [SerializeField, Min(0f)]
    private float _gameOverFadeDuration = 0.5f;

    [Header("Heartbeat")]
    [SerializeField] private AudioSource _heartbeatSource;
    [SerializeField] private AudioClip _heartbeatClip;

    [SerializeField, Range(0f, 1f)]
    private float _heartbeatMaxVolume = 0.95f;

    [SerializeField]
    private float _heartbeatPitch = 1.15f;

    [Header("Events")]
    [SerializeField] private UnityEvent _onDeathStarted;

    private Vignette _vignette;

    private float _initialVignetteIntensity;
    private float _initialVignetteSmoothness;

    private float _initialListenerVolume;

    private bool _deathSequenceStarted;

    public bool DeathSequenceStarted => _deathSequenceStarted;


    // =========================================
    // INITIALIZATION
    // =========================================

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError(
                "Multiple DeathSequenceController instances found!",
                this
            );

            Destroy(gameObject);
            return;
        }

        Instance = this;

        FindSceneReferences();

        PrepareVignette();
        PrepareHeartbeat();

        if (_gameOverRoot != null)
        {
            _gameOverRoot.SetActive(false);
        }

        if (_gameOverCanvasGroup != null)
        {
            _gameOverCanvasGroup.alpha = 0f;
            _gameOverCanvasGroup.interactable = false;
            _gameOverCanvasGroup.blocksRaycasts = false;
        }

        if (_buttonsCanvasGroup != null)
        {
            _buttonsCanvasGroup.alpha = 0f;
            if (_buttonsRectTransform != null)
            {
                _buttonsRectTransform.anchoredPosition =
                    _buttonsFinalPosition +
                    Vector2.down * _buttonsSlideDistance;

                _buttonsRectTransform.localScale =
                    _buttonsFinalScale * 0.97f;
            }
            _buttonsCanvasGroup.interactable = false;
            _buttonsCanvasGroup.blocksRaycasts = false;
        }
    }


    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }


    private void FindSceneReferences()
    {
        if (_globalVolume == null)
        {
            _globalVolume = FindObjectOfType<Volume>();
        }

        if (_blackFadeGroup == null)
        {
            GameObject fadeObject = GameObject.Find("FadeOverlay");

            if (fadeObject != null)
            {
                _blackFadeGroup =
                    fadeObject.GetComponent<CanvasGroup>();
            }
        }

        if (_gameOverRoot != null)
        {
            if (_gameOverCanvasGroup == null)
            {
                _gameOverCanvasGroup =
                    _gameOverRoot.GetComponent<CanvasGroup>();
            }

            if (_buttonsCanvasGroup == null)
            {
                Transform buttons =
                    _gameOverRoot.transform.Find("Buttons");

                if (buttons != null)
                {
                    _buttonsCanvasGroup =
                        buttons.GetComponent<CanvasGroup>();
                }
            }
            if (_buttonsCanvasGroup != null)
            {
                if (_buttonsRectTransform == null)
                {
                    _buttonsRectTransform =
                        _buttonsCanvasGroup.GetComponent<RectTransform>();
                }

                if (_buttonsRectTransform != null)
                {
                    _buttonsFinalPosition =
                        _buttonsRectTransform.anchoredPosition;

                    _buttonsFinalScale =
                        _buttonsRectTransform.localScale;
                }
            }
        }

        if (_heartbeatSource == null)
        {
            _heartbeatSource = GetComponent<AudioSource>();
        }
    }


    private void PrepareVignette()
    {
        if (_globalVolume == null)
        {
            Debug.LogError(
                "Death Sequence: Global Volume was not found.",
                this
            );

            return;
        }

        VolumeProfile runtimeProfile = _globalVolume.profile;

        if (runtimeProfile == null ||
            !runtimeProfile.TryGet(out _vignette))
        {
            Debug.LogError(
                "Death Sequence: Vignette is missing.",
                this
            );

            return;
        }

        _initialVignetteIntensity = _vignette.intensity.value;
        _initialVignetteSmoothness = _vignette.smoothness.value;
    }


    private void PrepareHeartbeat()
    {
        if (_heartbeatSource == null)
        {
            Debug.LogWarning(
                "Heartbeat AudioSource is not assigned.",
                this
            );

            return;
        }

        _heartbeatSource.playOnAwake = false;
        _heartbeatSource.loop = true;
        _heartbeatSource.spatialBlend = 0f;

        // Сердцебиение не зависит от затухания AudioListener.
        _heartbeatSource.ignoreListenerVolume = true;

        if (_heartbeatClip != null)
        {
            _heartbeatSource.clip = _heartbeatClip;
        }

        _heartbeatSource.volume = 0f;
        _heartbeatSource.pitch = _heartbeatPitch;
    }


    // =========================================
    // START DEATH
    // =========================================

    public void StartDeathSequence()
    {
        if (_deathSequenceStarted)
            return;

        _deathSequenceStarted = true;

        Debug.Log("Death sequence started!");

        _onDeathStarted?.Invoke();

        // Сначала блокируем музыкальную систему.
        // Это предотвращает включение Exploration Music
        // после завершения боя.

        AudioSystem.Instance?.BeginDeathAudio();

        if (InputModeController.Instance != null)
        {
            InputModeController.Instance.SetMode(InputMode.Locked);
        }

        // Замораживаем игровой мир.
        // Последовательность работает по unscaled-времени.

        Time.timeScale = 0f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;

        _initialListenerVolume = AudioListener.volume;

        StartCoroutine(DeathRoutine());
    }


    // =========================================
    // DEATH ROUTINE
    // =========================================

    private IEnumerator DeathRoutine()
    {
        if (_blackFadeGroup != null)
        {
            _blackFadeGroup.gameObject.SetActive(true);

            _blackFadeGroup.transform.SetAsLastSibling();

            _blackFadeGroup.alpha = 0f;
            _blackFadeGroup.interactable = false;
            _blackFadeGroup.blocksRaycasts = true;
        }

        // Сердцебиение сразу запускается на высокой громкости.
        StartHeartbeat();

        float elapsed = 0f;

        while (elapsed < _vignetteDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = _vignetteDuration <= 0f
                ? 1f
                : Mathf.Clamp01(elapsed / _vignetteDuration);

            float acceleratedT = Mathf.Pow(t, _accelerationPower);

            UpdateVignette(acceleratedT);
            UpdateWorldAudio(acceleratedT);
            UpdateHeartbeat(acceleratedT);

            yield return null;
        }

        UpdateVignette(1f);
        UpdateWorldAudio(1f);
        UpdateHeartbeat(1f);

        // Гарантируем абсолютную тишину окружающего мира.
        AudioListener.volume = 0f;

        // Полностью закрываем экран.
        yield return FadeCanvasGroup(
            _blackFadeGroup,
            1f,
            _blackFadeDuration
        );

        // Сердцебиение НЕ останавливаем.
        // Оно продолжает играть во время Game Over.

        ShowGameOverScreen();
    }


    // =========================================
    // VIGNETTE
    // =========================================

    private void UpdateVignette(float progress)
    {
        if (_vignette == null)
            return;

        _vignette.active = true;

        _vignette.color.Override(Color.black);

        _vignette.intensity.overrideState = true;
        _vignette.smoothness.overrideState = true;

        _vignette.intensity.value = Mathf.Lerp(
            _initialVignetteIntensity,
            _finalVignetteIntensity,
            progress
        );

        _vignette.smoothness.value = Mathf.Lerp(
            _initialVignetteSmoothness,
            _finalVignetteSmoothness,
            progress
        );
    }


    // =========================================
    // WORLD AUDIO
    // =========================================

    private void UpdateWorldAudio(float progress)
    {
        float smoothProgress = Mathf.SmoothStep(
            0f,
            1f,
            progress
        );

        // В отличие от предыдущей версии,
        // конечная громкость теперь строго равна нулю.

        AudioListener.volume = Mathf.Lerp(
            _initialListenerVolume,
            0f,
            smoothProgress
        );
    }


    // =========================================
    // HEARTBEAT
    // =========================================
    private float _heartbeatTargetVolume;

    private void StartHeartbeat()
    {
        if (_heartbeatSource == null ||
            _heartbeatSource.clip == null)
        {
            Debug.LogError(
                "Heartbeat clip or AudioSource is missing!",
                this
            );

            return;
        }

        AudioSystem audio =
            AudioSystem.Instance;

        bool muted = audio != null && audio.IsMuted;

        float masterVolume = audio != null
            ? audio.MasterVolume
            : 1f;

        _heartbeatTargetVolume = muted
            ? 0f
            : _heartbeatMaxVolume * masterVolume;

        // Начинаем с полной тишины.
        _heartbeatSource.volume = 0f;

        _heartbeatSource.pitch = 0.9f;

        // Сердцебиение не зависит от общего затухания.
        _heartbeatSource.ignoreListenerVolume = true;

        _heartbeatSource.loop = true;

        _heartbeatSource.Stop();
        _heartbeatSource.Play();
    }

    private void UpdateHeartbeat(float progress)
    {
        if (_heartbeatSource == null ||
            !_heartbeatSource.isPlaying)
        {
            return;
        }

        float smoothProgress = Mathf.SmoothStep(
            0f,
            1f,
            progress
        );

        // Сердцебиение постепенно становится громче.
        _heartbeatSource.volume = Mathf.Lerp(
            0f,
            _heartbeatTargetVolume,
            smoothProgress
        );

        // Постепенно учащаем сердцебиение.
        _heartbeatSource.pitch = Mathf.Lerp(
            0.9f,
            1.2f,
            smoothProgress
        );
    }
    // =========================================
    // GAME OVER SCREEN
    // =========================================

    private void ShowGameOverScreen()
    {
        if (_gameOverRoot == null ||
            _gameOverCanvasGroup == null)
        {
            Debug.LogError(
                "Game Over UI references are missing!",
                this
            );

            Cursor.visible = true;
            return;
        }

        _gameOverRoot.SetActive(true);

        // Game Over находится поверх FadeOverlay.
        _gameOverRoot.transform.SetAsLastSibling();

        _gameOverCanvasGroup.alpha = 0f;
        _gameOverCanvasGroup.interactable = false;
        _gameOverCanvasGroup.blocksRaycasts = false;

        // Кнопки изначально полностью скрыты.
        if (_buttonsCanvasGroup != null)
        {
            _buttonsCanvasGroup.alpha = 0f;
            _buttonsCanvasGroup.interactable = false;
            _buttonsCanvasGroup.blocksRaycasts = false;
        }

        if (_blackFadeGroup != null)
        {
            _blackFadeGroup.blocksRaycasts = false;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        StartCoroutine(FadeInGameOverUI());
    }


    
    private IEnumerator FadeInGameOverUI()
    {
        // ЭТАП 1.
        // Появляется надпись GAME OVER
        // вместе с фоном панели.

        yield return FadeCanvasGroup(
            _gameOverCanvasGroup,
            1f,
            _gameOverFadeDuration
        );


        // ЭТАП 2.
        // Ждём одну секунду, чтобы игрок
        // успел увидеть надпись.

        yield return new WaitForSecondsRealtime(
            _buttonsAppearDelay
        );


        // ЭТАП 3.
        // Кнопки появляются снизу вверх.

        if (_buttonsCanvasGroup != null)
        {
            yield return FadeButtonsIn();

            _buttonsCanvasGroup.interactable = true;
            _buttonsCanvasGroup.blocksRaycasts = true;
        }


        // ЭТАП 4.
        // Разрешаем взаимодействие с Game Over.

        _gameOverCanvasGroup.interactable = true;
        _gameOverCanvasGroup.blocksRaycasts = true;


        // ЭТАП 5.
        // Выбираем первую кнопку для клавиатуры.

        if (EventSystem.current != null)
        {
            Button firstButton = _buttonsCanvasGroup != null
                ? _buttonsCanvasGroup.GetComponentInChildren<Button>(true)
                : null;

            MenuBracketButton.UseNavigationMode();

            EventSystem.current.SetSelectedGameObject(
                firstButton != null
                    ? firstButton.gameObject
                    : null
            );
        }

        Debug.Log("Game Over screen displayed!");
    }



    // =========================================
    // CANVAS FADE
    // =========================================

    private IEnumerator FadeCanvasGroup(
        CanvasGroup group,
        float targetAlpha,
        float duration)
    {
        if (group == null)
            yield break;

        float startAlpha = group.alpha;

        if (duration <= 0f)
        {
            group.alpha = targetAlpha;
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            group.alpha = Mathf.SmoothStep(
                startAlpha,
                targetAlpha,
                t
            );

            yield return null;
        }

        group.alpha = targetAlpha;
    }


    
    private IEnumerator FadeButtonsIn()
    {
        if (_buttonsCanvasGroup == null)
            yield break;

        float elapsed = 0f;

        Vector2 startPosition = _buttonsRectTransform != null
            ? _buttonsRectTransform.anchoredPosition
            : Vector2.zero;

        Vector2 targetPosition = _buttonsFinalPosition;

        Vector3 startScale = _buttonsFinalScale * 0.97f;

        if (_buttonsFadeDuration <= 0f)
        {
            _buttonsCanvasGroup.alpha = 1f;

            if (_buttonsRectTransform != null)
            {
                _buttonsRectTransform.anchoredPosition = targetPosition;
                _buttonsRectTransform.localScale = _buttonsFinalScale;
            }

            yield break;
        }

        while (elapsed < _buttonsFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(
                elapsed / _buttonsFadeDuration
            );

            // Плавное замедление ближе к окончанию.
            float eased = 1f - Mathf.Pow(1f - t, 3f);

            _buttonsCanvasGroup.alpha = eased;

            if (_buttonsRectTransform != null)
            {
                _buttonsRectTransform.anchoredPosition =
                    Vector2.Lerp(
                        startPosition,
                        targetPosition,
                        eased
                    );

                _buttonsRectTransform.localScale =
                    Vector3.Lerp(
                        startScale,
                        _buttonsFinalScale,
                        eased
                    );
            }

            yield return null;
        }

        _buttonsCanvasGroup.alpha = 1f;

        if (_buttonsRectTransform != null)
        {
            _buttonsRectTransform.anchoredPosition = targetPosition;
            _buttonsRectTransform.localScale = _buttonsFinalScale;
        }
    }
    // =========================================
    // RESTART
    // =========================================

    /// <summary>
    /// true сразу после рестарта сцены кнопкой Game Over.
    /// Другие системы (например, катсцена Level_2) могут прочитать
    /// и сбросить флаг, чтобы не показывать вступление повторно.
    /// </summary>
    public static bool RestartedAfterDeath { get; set; }

    private bool _restarting;

    public void RestartGame()
    {
        if (!_deathSequenceStarted || _restarting)
            return;

        _restarting = true;

        if (_buttonsCanvasGroup != null)
        {
            _buttonsCanvasGroup.interactable = false;
            _buttonsCanvasGroup.blocksRaycasts = false;
        }

        if (_heartbeatSource != null)
        {
            _heartbeatSource.Stop();
        }

        // AudioListener.volume глобальный и переживает загрузку сцены,
        // поэтому возвращаем громкость, иначе после рестарта будет тишина.
        AudioListener.volume = _initialListenerVolume;

        Time.timeScale = 1f;

        if (InputModeController.Instance != null)
        {
            InputModeController.Instance.SetMode(InputMode.Explore);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        RestartedAfterDeath = true;
        LevelRestartFlags.PrepareRestart();

        Scene scene = SceneManager.GetActiveScene();

        // buildIndex = -1, если сцена не добавлена в Build Settings.
        if (scene.buildIndex >= 0)
        {
            SceneManager.LoadScene(scene.buildIndex);
        }
        else
        {
            Debug.LogError(
                $"Death Sequence: scene '{scene.name}' is not in Build Settings — restart is impossible. " +
                "Add it via File → Build Settings → Add Open Scenes.",
                this
            );

            _restarting = false;
        }
    }


    // =========================================
    // QUIT
    // =========================================

    public void QuitGame()
    {
        if (_heartbeatSource != null)
        {
            _heartbeatSource.Stop();
        }

        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
