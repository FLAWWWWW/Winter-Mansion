
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public class DeathSequenceController : MonoBehaviour
{
    public static DeathSequenceController Instance { get; private set; }

    [Header("Death Components")]

    [SerializeField]
    private DeathVignette _deathVignette;

    [SerializeField]
    private HeartbeatAudio _heartbeatAudio;

    [SerializeField]
    private GameOverScreen _gameOverScreen;


    [Header("Black Screen")]

    [SerializeField]
    private CanvasGroup _blackFadeGroup;

    [SerializeField, Min(0f)]
    private float _blackFadeDuration = 0.25f;

    [Header("Vignette Settings")]

    [SerializeField, Min(0f)]
    private float _vignetteDuration = 2f;

    [SerializeField, Min(0.1f)]
    private float _accelerationPower = 2f;
    

    [Header("Events")]

    [SerializeField]
    private UnityEvent _onDeathStarted;


    private float _initialListenerVolume;

    private bool _deathSequenceStarted;

    private bool _restarting;

    private Coroutine _deathCoroutine;


    public bool DeathSequenceStarted =>
        _deathSequenceStarted;


    /// <summary>
    /// True immediately after restarting the scene
    /// using the Game Over screen.
    /// </summary>

    public static bool RestartedAfterDeath { get; set; }



    private void Awake()
    {
        // Prevent duplicate controllers.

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
        SceneManager.sceneLoaded += HandleSceneLoaded;

        // Initialize vignette.

       
        if (_deathVignette == null)
        {
            Debug.LogError(
                "DeathSequenceController: DeathVignette is not assigned!",
                this
            );
        }

        // Initialize heartbeat.

        if (_heartbeatAudio != null)
        {
            _heartbeatAudio.Initialize();
        }
        else
        {
            Debug.LogError(
                "DeathSequenceController: HeartbeatAudio is not assigned!",
                this
            );
        }


        // Initialize Game Over UI.

        if (_gameOverScreen != null)
        {
            _gameOverScreen.Initialize();
        }
        else
        {
            Debug.LogError(
                "DeathSequenceController: GameOverScreen is not assigned!",
                this
            );
        }


        // Prepare black screen.

        if (_blackFadeGroup != null)
        {
            _blackFadeGroup.alpha = 0f;

            _blackFadeGroup.interactable = false;

            _blackFadeGroup.blocksRaycasts = false;
        }
        else
        {
            Debug.LogWarning(
                "DeathSequenceController: Black Fade Group is not assigned.",
                this
            );
        }
    }


    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;

        if (_deathCoroutine != null)
        {
            StopCoroutine(_deathCoroutine);

            _deathCoroutine = null;
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }
    
    private void HandleSceneLoaded(
        Scene scene,
        LoadSceneMode mode)
    {
        // Сбрасываем DeathSequence только после Restart.
        if (!_restarting)
            return;

        Debug.Log(
            "[DeathSequence] Resetting after scene reload."
        );

        Time.timeScale = 1f;

        AudioListener.volume = _initialListenerVolume;

        _deathSequenceStarted = false;
        _restarting = false;

        _deathCoroutine = null;

        // Останавливаем сердцебиение.
        _heartbeatAudio?.Stop();

        // Скрываем Game Over.
        _gameOverScreen?.ResetScreen();

        // Возвращаем чёрный экран в исходное состояние.
        if (_blackFadeGroup != null)
        {
            _blackFadeGroup.alpha = 0f;

            _blackFadeGroup.interactable = false;

            _blackFadeGroup.blocksRaycasts = false;
        }
    }
    

    public void StartDeathSequence()
    {
        if (_deathSequenceStarted)
            return;

        if (_deathVignette != null)
        {
            bool initialized = _deathVignette.Initialize();

            if (!initialized)
            {
                Debug.LogWarning("Vignette couldn't be initialized");
            }
        }

        _deathSequenceStarted = true;
        Debug.Log("Death sequence started!", this);


        // Notify other systems.

        _onDeathStarted?.Invoke();


        // Prevent normal music transitions.

        AudioSystem.Instance?.BeginDeathAudio();


        // Lock player input.

        if (InputModeController.Instance != null)
        {
            InputModeController.Instance.SetMode(
                InputMode.Locked
            );
        }


        // Freeze gameplay.

        Time.timeScale = 0f;


        // Remember current global audio volume.

        _initialListenerVolume = AudioListener.volume;


        // Start heartbeat.

        AudioSystem audio = AudioSystem.Instance;

        bool muted = audio != null && audio.IsMuted;

        float masterVolume = audio != null
            ? audio.MasterVolume
            : 1f;


        if (_heartbeatAudio != null)
        {
            _heartbeatAudio.Play(
                muted,
                masterVolume
            );
        }


        // Start death animation.

        _deathCoroutine = StartCoroutine(
            DeathRoutine()
        );
    }
    

    private IEnumerator DeathRoutine()
    {
        // Prepare black overlay.

        if (_blackFadeGroup != null)
        {
            _blackFadeGroup.gameObject.SetActive(true);

            _blackFadeGroup.transform.SetAsLastSibling();

            _blackFadeGroup.alpha = 0f;

            _blackFadeGroup.interactable = false;

            _blackFadeGroup.blocksRaycasts = true;
        }


        // Start vignette from initial state.

        if (_deathVignette != null)
        {
            _deathVignette.SetProgress(0f);
        }


        float elapsed = 0f;


        // Gradually increase vignette,
        // accelerate heartbeat and reduce world audio.

        while (elapsed < _vignetteDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = _vignetteDuration <= 0f
                ? 1f
                : Mathf.Clamp01(
                    elapsed / _vignetteDuration
                );

            float progress = Mathf.Pow(
                t,
                _accelerationPower
            );


            // Darken screen edges.

            if (_deathVignette != null)
            {
                _deathVignette.SetProgress(progress);
            }


            // Increase heartbeat volume and pitch.

            if (_heartbeatAudio != null)
            {
                _heartbeatAudio.SetProgress(progress);
            }


            // Fade out world audio.

            UpdateWorldAudio(progress);


            yield return null;
        }


        // Guarantee final values.

        if (_deathVignette != null)
        {
            _deathVignette.SetProgress(1f);
        }

        if (_heartbeatAudio != null)
        {
            _heartbeatAudio.SetProgress(1f);
        }

        UpdateWorldAudio(1f);


        // Silence all normal audio.
        // Heartbeat ignores AudioListener volume.

        AudioListener.volume = 0f;


        // Completely darken screen.

        if (_blackFadeGroup != null)
        {
            yield return FadeCanvasGroup(
                _blackFadeGroup,
                1f,
                _blackFadeDuration
            );
        }


        // Show Game Over title and buttons.

        if (_gameOverScreen != null)
        {
            yield return _gameOverScreen.Show();
        }
        else
        {
            Debug.LogError(
                "DeathSequenceController: Cannot show Game Over UI.",
                this
            );
        }


        _deathCoroutine = null;

        Debug.Log("Death sequence completed.", this);
    }


    // =========================================
    // WORLD AUDIO
    // =========================================

    private void UpdateWorldAudio(float progress)
    {
        float smoothProgress = Mathf.SmoothStep(
            0f,
            1f,
            Mathf.Clamp01(progress)
        );

        AudioListener.volume = Mathf.Lerp(
            _initialListenerVolume,
            0f,
            smoothProgress
        );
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

            float t = Mathf.Clamp01(
                elapsed / duration
            );

            group.alpha = Mathf.SmoothStep(
                startAlpha,
                targetAlpha,
                t
            );

            yield return null;
        }


        group.alpha = targetAlpha;
    }


    // =========================================
    // RESTART
    // =========================================

    public void RestartGame()
    {
        if (!_deathSequenceStarted || _restarting)
            return;

        _restarting = true;


        // Disable Game Over buttons.

        if (_gameOverScreen != null)
        {
            _gameOverScreen.SetButtonsInteractable(false);
        }


        // Stop heartbeat.

        if (_heartbeatAudio != null)
        {
            _heartbeatAudio.Stop();
        }


        // Restore global volume.

        AudioListener.volume = _initialListenerVolume;


        // Restore normal time.

        Time.timeScale = 1f;


        // Reset input.

        if (InputModeController.Instance != null)
        {
            InputModeController.Instance.SetMode(
                InputMode.Explore
            );
        }


        // Notify other scene systems.

        RestartedAfterDeath = true;

        LevelRestartFlags.PrepareRestart();


        // Reload current scene.

        Scene currentScene =
            SceneManager.GetActiveScene();


        if (currentScene.buildIndex >= 0)
        {
            SceneManager.LoadScene(
                currentScene.buildIndex
            );
        }
        else
        {
            Debug.LogError(
                $"DeathSequenceController: Scene '{currentScene.name}' " +
                "is not included in Build Settings.",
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
        if (_heartbeatAudio != null)
        {
            _heartbeatAudio.Stop();
        }


        AudioListener.volume = _initialListenerVolume;

        Time.timeScale = 1f;


        Application.Quit();


#if UNITY_EDITOR

        UnityEditor.EditorApplication.isPlaying = false;

#endif
    }
}
