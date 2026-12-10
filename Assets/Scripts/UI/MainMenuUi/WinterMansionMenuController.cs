
using System;
using System.Collections;
using TMPro;
using UI.MainMenuUi;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class WinterMansionMenuController : MonoBehaviour
{
    // =========================================
    // UI ROOT AND PAGES
    // =========================================

    [Header("UI Root and Pages")]

    [SerializeField] private GameObject _menuRoot;
    [SerializeField] private CanvasGroup _menuGroup;

    [SerializeField] private GameObject _titlePage;
    [SerializeField] private GameObject _pausePage;
    [SerializeField] private GameObject _optionsPage;


    // =========================================
    // DEFAULT BUTTON SELECTIONSt

    [Header("Default Selection")]

    [SerializeField] private Button _firstTitleButton;
    [SerializeField] private Button _firstPauseButton;
    [SerializeField] private Button _optionsBackButton;


    // =========================================
    // AUDIO OPTIONS
    // =========================================

    [Header("Audio Options")]

    [SerializeField] private Slider _masterVolumeSlider;
    [SerializeField] private Slider _musicVolumeSlider;
    [SerializeField] private Slider _sfxVolumeSlider;

    [SerializeField] private Toggle _muteAllToggle;


    // =========================================
    // STATUS
    // =========================================

    [Header("Status")]

    [SerializeField] private TMP_Text _statusText;


    // =========================================
    // TRANSITION
    // =========================================

    [Header("Transition")] [SerializeField]
    private float _fadeDuration = 0.35f;
    [SerializeField] private Blackout _blackout;
    [SerializeField] private ScreenFade _screenFade;
    
    // =========================================
    // GAME STATE
    // =========================================

    private float _savedTimeScale = 1f;

    private CursorLockMode _savedCursorLock;
    private bool _savedCursorVisible;

    private InputMode _savedInputMode = InputMode.Explore;

    
    [Header("Options")]
    [Tooltip("False on main menu and true on the scene")]
    [SerializeField] private bool _gameStarted;
    private bool _paused;
    private bool _transitioning;

    private bool _optionsOpenedFromPause;


    // =========================================
    // RESTART (TUTORIAL / GAME)
    // =========================================

    [Header("Restart")]
    [Tooltip("Туториал уровня (если есть). Пусто — ищется на сцене автоматически.")]
    [SerializeField] private TutorialController _tutorial;
    [Tooltip("Текст на кнопке Restart в меню паузы (необязательно).")]
    [SerializeField] private TMP_Text _restartButtonLabel;
    [SerializeField] private string _restartGameText = "Restart";
    [SerializeField] private string _restartTutorialText = "Restart Tutorial";

    private static bool _restartIntoGameplay;


    // =========================================
    // INITIALIZATION
    // =========================================

    private IEnumerator Start()
    {
        if (_menuRoot == null ||
            _menuGroup == null ||
            _titlePage == null ||
            _pausePage == null ||
            _optionsPage == null)
        {
            Debug.LogError(
                "Winter Mansion Menu: assign Menu Root, Canvas Group and all three pages.",
                this
            );

            enabled = false;
            yield break;
        }
        _menuRoot.SetActive(true);

        _savedCursorLock = Cursor.lockState;
        _savedCursorVisible = Cursor.visible;
        _savedTimeScale = Time.timeScale;
        
        _menuGroup.alpha = 1f;
        _menuGroup.interactable = true;
        _menuGroup.blocksRaycasts = true;


        // Если сцена перезапущена кнопкой Restart
        // или это игровая сцена (_gameStarted = true в инспекторе),
        // пропускаем стартовое меню.

        if (_restartIntoGameplay || _gameStarted)
        {
            _restartIntoGameplay = false;

            _gameStarted = true;

            _menuRoot.SetActive(false);

            Time.timeScale = 1f;

            yield return null;

            SetInputMode(InputMode.Explore);

            AudioSystem.Instance?.SetMenuActive(false);

            yield break;
        }


        // Обычный запуск игры: показываем главное меню.

        ShowTitlePage();

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Time.timeScale = 0f;

        AudioSystem.Instance?.SetMenuActive(true);


        // Ждём завершения Start других игровых систем.

        yield return null;


        _savedInputMode =
            InputModeController.Instance != null
            ? InputModeController.Instance.Mode
            : InputMode.Explore;


        SetInputMode(InputMode.Locked);

        MenuBracketButton.UsePointerMode();

        SelectButton(_firstTitleButton);


        // Загружаем сохранённые значения громкости.

        SyncAudioSettingsUI();
    }


    // =========================================
    // INPUT
    // =========================================

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        if (!Keyboard.current.escapeKey.wasPressedThisFrame)
            return;

        if (_transitioning)
            return;


        // Если открыта страница Options,
        // Escape возвращает на предыдущую страницу.

        if (_optionsPage.activeSelf)
        {
            BackFromOptions();
            return;
        }


        // На главном меню Escape ничего не делает.

        if (!_gameStarted)
            return;


        // Если игра уже на паузе,
        // Escape продолжает игру.

        if (_paused)
        {
            ResumeGame();
            return;
        }


        // Не перехватываем Escape у головоломок,
        // режима выбора цели и других систем.

        if (InputModeController.Instance != null &&
            InputModeController.Instance.Mode != InputMode.Explore)
        {
            return;
        }


        PauseGame();
    }


    // =========================================
    // TITLE MENU
    // =========================================

    public IEnumerator NewGameStart()
    {
        if (_transitioning)
            yield break;

        if (!Application.CanStreamedLevelBeLoaded("Level_1"))
        {
            Debug.LogError("Level_1 is missing from Build Settings.");
            yield break;
        }

        if (SceneLoader.Instance == null ||
            SceneLoader.Instance.IsLoading)
        {
            Debug.LogError("SceneLoader is unavailable or busy.");
            yield break;
        }

        _transitioning = true;

        _menuGroup.interactable = false;
        _menuGroup.blocksRaycasts = false;

        ClearEventSystemSelection();
        
        SetEventSystemNavigation(false);
        
        AudioSystem.Instance?.SetMenuActive(false);

        // Контроллер находится в Boot и не уничтожится
        // при загрузке новой сцены.
        yield return SceneLoader.Instance.LoadSceneRoutine(
            "Level_1",
            false
        );

        _gameStarted = true;
        _paused = false;

        _menuRoot.SetActive(false);

        Time.timeScale = 1f;

        SetInputMode(InputMode.Explore);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        yield return FadeFromBlack();

        _transitioning = false;
    }

    private IEnumerator WaitLoad(AsyncOperation op)
    {
        while (op.progress < 0.9f)
        {
            yield return null;
        }
    }
    
    public void NewGame()
    {
        StartCoroutine(NewGameStart());
    }


    public void ContinueGame()
    {
        ShowStatus("No save data found yet.");
    }


    public void LoadGame()
    {
        ShowStatus("Loading saved games is not implemented yet.");
    }


    // =========================================
    // PAUSE MENU
    // =========================================

    private void PauseGame()
    {
        if (!_gameStarted || _paused || _transitioning)
            return;


        // Сохраняем состояние игры.

        _savedTimeScale = Time.timeScale;

        _savedCursorLock = Cursor.lockState;
        _savedCursorVisible = Cursor.visible;

        _savedInputMode =
            InputModeController.Instance != null
            ? InputModeController.Instance.Mode
            : InputMode.Explore;


        // Блокируем управление игроком.

        SetInputMode(InputMode.Locked);

        Time.timeScale = 0f;


        // Показываем курсор.

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;


        _paused = true;


        // Возвращаем меню в активное состояние.

        _menuRoot.SetActive(true);

        _menuGroup.alpha = 0f;
        _menuGroup.interactable = false;
        _menuGroup.blocksRaycasts = false;


        // Переключаем музыку на Menu.

        AudioSystem.Instance?.SetMenuActive(true);


        // Escape был нажат с клавиатуры,
        // поэтому включаем навигационное выделение.

        MenuBracketButton.UseNavigationMode();

        SetEventSystemNavigation(true);
        
        ShowPausePage();

        UpdateRestartLabel();

        StartCoroutine(FadeAndEnable(1f));
    }


    public void ResumeGame()
    {
        if (!_gameStarted || !_paused || _transitioning)
            return;

        StartCoroutine(LeaveMenuToGameplay());
    }


    public void RestartGame()
    {
        bool restartingAfterDeath =
            DeathSequenceController.Instance != null &&
            DeathSequenceController.Instance.DeathSequenceStarted;

        if (_transitioning || !_gameStarted)
            return;

        if (!_paused && !restartingAfterDeath)
            return;

        // Идёт туториал — перезапускаем только его, без перезагрузки уровня.
        TutorialController tutorial = GetTutorial();

        if (!restartingAfterDeath && tutorial != null && tutorial.IsRunning)
        {
            StartCoroutine(RestartTutorialRoutine(tutorial));
            return;
        }

        StartCoroutine(ReloadCurrentScene(true));
    }


    private IEnumerator RestartTutorialRoutine(TutorialController tutorial)
    {
        // Закрываем паузу как при Resume, затем перезапускаем туториал.
        yield return LeaveMenuToGameplay();

        tutorial.RestartTutorial();
    }


    private TutorialController GetTutorial()
    {
        if (_tutorial == null)
            _tutorial = FindObjectOfType<TutorialController>();

        return _tutorial;
    }


    private void UpdateRestartLabel()
    {
        if (_restartButtonLabel == null)
            return;

        TutorialController tutorial = GetTutorial();

        _restartButtonLabel.text = tutorial != null && tutorial.IsRunning
            ? _restartTutorialText
            : _restartGameText;
    }


    public void ReturnToTitle()
    {
        if (!_gameStarted || !_paused || _transitioning)
            return;

        StartCoroutine(ReturnToTitleRoutine());
    }

    private IEnumerator ReturnToTitleRoutine()
    {
        if (SceneLoader.Instance == null ||
            SceneLoader.Instance.IsLoading)
        {
            yield break;
        }

        _transitioning = true;

        _menuGroup.interactable = false;
        _menuGroup.blocksRaycasts = false;

        ClearEventSystemSelection();

        AudioSystem.Instance?.SetMenuActive(true);

        yield return SceneLoader.Instance.LoadSceneRoutine(
            "Menu",
            false
        );

        // Возвращаем постоянное меню в начальное состояние.
        _gameStarted = false;
        _paused = false;
        _optionsOpenedFromPause = false;

        _menuRoot.SetActive(true);

        _menuGroup.alpha = 1f;
        _menuGroup.interactable = true;
        _menuGroup.blocksRaycasts = true;

        ShowTitlePage();
        
        SetEventSystemNavigation(true);

        Time.timeScale = 0f;

        SetInputMode(InputMode.Locked);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        AudioSystem.Instance?.SetMenuActive(true);

        MenuBracketButton.UsePointerMode();

        SelectButton(_firstTitleButton);

        yield return FadeFromBlack();

        _transitioning = false;
    }
    // =========================================
    // OPTIONS PAGE
    // =========================================

    public void OpenOptions()
    {
        if (_transitioning || _optionsPage == null)
            return;


        _optionsOpenedFromPause = _paused;


        // Очищаем старое выделение EventSystem.

        ClearEventSystemSelection();

        ResetBracketVisuals(_titlePage);
        ResetBracketVisuals(_pausePage);


        // Переключаем страницы.

        _titlePage.SetActive(false);
        _pausePage.SetActive(false);
        _optionsPage.SetActive(true);


        // Обновляем значения всех регуляторов.

        SyncAudioSettingsUI();


        // Выбираем кнопку Back.

        MenuBracketButton.UseNavigationMode();

        SelectButton(_optionsBackButton);
    }


    public void BackFromOptions()
    {
        if (_optionsPage == null)
            return;


        // Убираем выделение кнопки Back.

        ClearEventSystemSelection();

        ResetBracketVisuals(_optionsPage);

        _optionsPage.SetActive(false);


        // Возвращаем страницу,
        // из которой открывались настройки.

        if (_optionsOpenedFromPause)
        {
            ShowPausePage();
        }
        else
        {
            ShowTitlePage();
        }


        SelectButton(
            _optionsOpenedFromPause
            ? _firstPauseButton
            : _firstTitleButton
        );
    }


    // =========================================
    // AUDIO VOLUME CONTROL
    // =========================================

    public void SetMasterVolume(float value)
    {
        AudioSystem.Instance?.SetMasterVolume(value);
    }


    public void SetMusicVolume(float value)
    {
        Debug.Log($"[MENU] Slider sent value: {value}");

        if (AudioSystem.Instance == null)
        {
            Debug.LogError("[MENU] AudioManager Instance is NULL!");
            return;
        }

        AudioSystem.Instance.SetMusicVolume(value);

        Debug.Log(
            $"[MENU] AudioManager now has: " +
            $"{AudioSystem.Instance.MusicVolume * 100f}%"
        );
    }


    public void SetSfxVolume(float value)
    {
        AudioSystem.Instance?.SetSfxVolume(value);
    }


    public void SetMuteAll(bool muted)
    {
        AudioSystem.Instance?.SetMuteAll(muted);
    }


    // =========================================
    // SYNCHRONIZE AUDIO UI
    // =========================================

    private void SyncAudioSettingsUI()
    {
        AudioSystem audio =
            AudioSystem.Instance;

        if (audio == null)
        {
            Debug.LogWarning(
                "AudioSystem was not found."
            );

            return;
        }


        if (_masterVolumeSlider != null)
        {
            _masterVolumeSlider.SetValueWithoutNotify(
                audio.MasterVolume
            );
        }


        if (_musicVolumeSlider != null)
        {
            _musicVolumeSlider.SetValueWithoutNotify(
                audio.MusicVolume
            );
        }


        if (_sfxVolumeSlider != null)
        {
            _sfxVolumeSlider.SetValueWithoutNotify(
                audio.SfxVolume
            );
        }


        if (_muteAllToggle != null)
        {
            _muteAllToggle.SetIsOnWithoutNotify(
                audio.IsMuted
            );
        }
    }


    // =========================================
    // QUIT
    // =========================================

    public void QuitGame()
    {
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }


    // =========================================
    // PAGE SETUP
    // =========================================

    private void ShowTitlePage()
    {
        _titlePage.SetActive(true);
        _pausePage.SetActive(false);
        _optionsPage.SetActive(false);

        ClearStatus();
    }


    private void ShowPausePage()
    {
        _titlePage.SetActive(false);
        _pausePage.SetActive(true);
        _optionsPage.SetActive(false);

        ClearStatus();
    }


    private void ShowStatus(string message)
    {
        if (_statusText != null)
            _statusText.text = message;

        Debug.Log(message);
    }


    private void ClearStatus()
    {
        if (_statusText != null)
            _statusText.text = string.Empty;
    }


    // =========================================
    // EVENT SYSTEM AND BRACKETS
    // =========================================

    private void ClearEventSystemSelection()
    {
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }
    private void SetEventSystemNavigation(bool enabled)
    {
        EventSystem eventSystem = EventSystem.current;

        if (eventSystem == null)
            return;

        eventSystem.sendNavigationEvents = enabled;

        if (!enabled)
        {
            eventSystem.SetSelectedGameObject(null);
        }
    }

    private static void ResetBracketVisuals(GameObject page)
    {
        if (page == null)
            return;


        MenuBracketButton[] bracketButtons =
            page.GetComponentsInChildren<MenuBracketButton>(true);


        foreach (MenuBracketButton bracketButton in bracketButtons)
        {
            if (bracketButton != null)
            {
                bracketButton.ResetVisualState();
            }
        }
    }


    private void SelectButton(Button button)
    {
        if (button == null || EventSystem.current == null)
            return;


        EventSystem.current.SetSelectedGameObject(null);

        EventSystem.current.SetSelectedGameObject(
            button.gameObject
        );
    }


    // =========================================
    // GAMEPLAY TRANSITIONS
    // =========================================

    [Obsolete("No use this")]
    private void EnterGameplay()
    {
        _transitioning = true;


        // Плавно скрываем меню.

       


        _menuRoot.SetActive(false);


        // Запускаем игровое время.

        


        // Возвращаем управление игроку.

        SetInputMode(InputMode.Explore);


        Cursor.lockState = _savedCursorLock;
        Cursor.visible = _savedCursorVisible;


        _gameStarted = true;
        _paused = false;


        // Переключаем музыку на исследование.


        _transitioning = false;
    }


    private IEnumerator LeaveMenuToGameplay()
    {
        _transitioning = true;


        yield return FadeTo(0f, _fadeDuration);


        _menuRoot.SetActive(false);
        
        SetEventSystemNavigation(false);

        // Восстанавливаем время.

        Time.timeScale = _savedTimeScale;


        // Восстанавливаем предыдущий режим управления.

        SetInputMode(_savedInputMode);


        Cursor.lockState = _savedCursorLock;
        Cursor.visible = _savedCursorVisible;


        _paused = false;


        // Возвращаем музыку текущего игрового состояния.

        AudioSystem.Instance?.SetMenuActive(false);


        _transitioning = false;
    }


    private IEnumerator ReloadCurrentScene(bool restartIntoGameplay)
    {
        if (_transitioning)
            yield break;

        if (SceneLoader.Instance == null ||
            SceneLoader.Instance.IsLoading)
        {
            yield break;
        }

        string currentScene =
            SceneManager.GetActiveScene().name;

        if (!Application.CanStreamedLevelBeLoaded(currentScene))
        {
            Debug.LogError(
                $"Scene '{currentScene}' is missing from Build Settings."
            );

            yield break;
        }

        _transitioning = true;

        _menuGroup.interactable = false;
        _menuGroup.blocksRaycasts = false;

        ClearEventSystemSelection();

        ResetBracketVisuals(_pausePage);

        if (restartIntoGameplay)
        {
            LevelRestartFlags.PrepareRestart();
        }

        yield return SceneLoader.Instance.LoadSceneRoutine(
            currentScene,
            false
        );

        _gameStarted = true;
        _paused = false;

        _menuRoot.SetActive(false);

        Time.timeScale = 1f;

        SetInputMode(InputMode.Explore);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        AudioSystem.Instance?.SetMenuActive(false);

        yield return FadeFromBlack();

        _transitioning = false;
    }

    // =========================================
    // MENU FADE
    // =========================================

    private IEnumerator FadeAndEnable(float target)
    {
        _transitioning = true;

        _menuGroup.interactable = false;
        _menuGroup.blocksRaycasts = false;


        yield return FadeTo(target, _fadeDuration);


        _menuGroup.interactable = true;
        _menuGroup.blocksRaycasts = true;


        _transitioning = false;


        if (_paused)
        {
            SelectButton(_firstPauseButton);
        }
        else if (!_gameStarted)
        {
            SelectButton(_firstTitleButton);
        }
    }


    private IEnumerator FadeTo(float targetAlpha, float fadeDuration)
    {
        float start = _menuGroup.alpha;


        if (fadeDuration <= 0f)
        {
            _menuGroup.alpha = targetAlpha;
            yield break;
        }


        float elapsed = 0f;


        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;


            float t = Mathf.Clamp01(
                elapsed / fadeDuration
            );


            _menuGroup.alpha = Mathf.Lerp(
                start,
                targetAlpha,
                Mathf.SmoothStep(0f, 1f, t)
            );


            yield return null;
        }


        _menuGroup.alpha = targetAlpha;
    }


    // =========================================
    // INPUT MODE
    // =========================================

    private void SetInputMode(InputMode mode)
    {
        if (InputModeController.Instance != null)
        {
            InputModeController.Instance.SetMode(mode);
        }
    }
    
    private IEnumerator FadeFromBlack()
    {
        ScreenFade fade = ScreenFade.Instance;

        if (fade == null)
        {
            Debug.LogError("ScreenFade service not found.");
            yield break;
        }

        bool completed = false;

        fade.FadeOut(() =>
        {
            completed = true;
        });

        while (!completed)
            yield return null;
    }
}
