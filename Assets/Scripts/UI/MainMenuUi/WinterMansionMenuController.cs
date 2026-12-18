
using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class WinterMansionMenuController : MonoBehaviour
{
    [Header("UI Root")]
    [SerializeField] private GameObject _menuRoot;
    [SerializeField] private CanvasGroup _menuGroup;


    [Header("Screens")]

    [SerializeField] private TitleScreen _titleScreen;

    [SerializeField] private PauseMenu _pauseMenu;

    [SerializeField] private OptionsPanel _optionsPanel;
    
    [Header("Save Slots")]

    [SerializeField] private SaveSlotPanel _saveSlotPanel;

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
    
    // =========================================
    // GAME STATE
    // =========================================

    private float _savedTimeScale = 1f;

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

    private static bool _restartIntoGameplay;


    // =========================================
    // INITIALIZATION
    // =========================================

    private IEnumerator Start()
    {
        if (_menuRoot == null ||
            _menuGroup == null ||
            _titleScreen == null ||
            _pauseMenu== null ||
            _optionsPanel == null)
        {
            Debug.LogError(
                "Winter Mansion Menu: assign Menu Root, Canvas Group and all three pages.",
                this
            );

            enabled = false;
            yield break;
        }
        _menuRoot.SetActive(true);

        _menuGroup.alpha = 1f;
        _menuGroup.interactable = true;
        _menuGroup.blocksRaycasts = true;
        
        _pauseMenu.Hide();
        _optionsPanel.Hide();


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

        _titleScreen.SelectFirstButton();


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

        if (_optionsPanel != null && _optionsPanel.IsVisible)
        {
            BackFromOptions();
            return;
        }
        if (_saveSlotPanel != null &&
            _saveSlotPanel.IsVisible)
        {
            CloseSaveSlots();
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

    public void StartGame()
    {
        OpenSaveSlots();
    }
    
    public void NewGame()
    {
        StartGame();
    }
    
    public void LoadGame()
    {
        StartGame();
    }
    private void OpenSaveSlots()
    {
        if (_transitioning || _saveSlotPanel == null)
            return;


        ClearEventSystemSelection();


        _titleScreen.Hide();

        _pauseMenu.Hide();

        _optionsPanel.Hide();


        SetEventSystemNavigation(true);

        MenuBracketButton.UseNavigationMode();


        // Теперь открываем только единый экран профилей.

        _saveSlotPanel.OpenSelection();
    }



// =========================================
// CONTINUE GAME
// =========================================

public void ContinueGame()
{
    if (_transitioning)
        return;


    if (SaveSystem.Instance == null)
    {
        Debug.LogError("SaveSystem was not found.");
        return;
    }


    int slotIndex =
        SaveSystem.Instance.GetMostRecentSlotIndex();


    if (slotIndex < 0)
    {
        LoadGame();
        return;
    }


    LoadSaveSlot(slotIndex);
}


// =========================================
// CREATE NEW GAME IN SLOT
// =========================================

public void StartNewGameInSlot(int slotIndex)
{
    if (_transitioning)
        return;


    if (SaveSystem.Instance == null)
        return;


    bool created =
        SaveSystem.Instance.CreateNewSave(slotIndex);


    if (!created)
    {
        Debug.LogWarning(
            "Could not create save in selected slot."
        );

        _saveSlotPanel?.RefreshSlots();

        return;
    }


    // Новая игра начинается с Level_1.

    StartCoroutine(
        StartGameplayFromSave("Level_1")
    );
}


// =========================================
// LOAD SELECTED SAVE
// =========================================

public void LoadSaveSlot(int slotIndex)
{
    if (_transitioning)
        return;


    if (SaveSystem.Instance == null)
        return;


    bool selected =
        SaveSystem.Instance.SelectSaveSlot(slotIndex);


    if (!selected)
        return;


    SaveGameData data =
        SaveSystem.Instance.ActiveSaveData;


    if (data == null)
        return;


    if (!Application.CanStreamedLevelBeLoaded(data.sceneName))
    {
        Debug.LogError(
            $"Saved scene '{data.sceneName}' " +
            "is missing from Build Settings."
        );

        return;
    }


    StartCoroutine(
        StartGameplayFromSave(data.sceneName)
    );
}
private IEnumerator StartGameplayFromSave(string sceneName)
{
    if (_transitioning)
        yield break;


    if (!Application.CanStreamedLevelBeLoaded(sceneName))
    {
        Debug.LogError(
            $"Scene '{sceneName}' is missing from Build Settings."
        );

        yield break;
    }


    if (SceneLoader.Instance == null ||
        SceneLoader.Instance.IsLoading)
    {
        Debug.LogError("SceneLoader is unavailable or busy.");
        yield break;
    }


    _transitioning = true;


    // =====================================
    // 1. DISABLE MENU INPUT
    // =====================================

    // ВАЖНО:
    // Не скрываем страницы меню здесь!
    // Они должны оставаться видимыми,
    // пока FadeOverlay полностью не станет чёрным.

    _menuGroup.interactable = false;

    _menuGroup.blocksRaycasts = false;


    ClearEventSystemSelection();

    SetEventSystemNavigation(false);


    // Переключаем музыку заранее.

    AudioSystem.Instance?.SetMenuActive(false);


    // =====================================
    // 2. FADE TO BLACK AND LOAD SCENE
    // =====================================

    // SceneLoader сначала затемнит текущий экран,
    // а уже потом начнёт загружать новую сцену.

    yield return SceneLoader.Instance.LoadSceneRoutine(
        sceneName,
        false
    );


    // =====================================
    // 3. WAIT FOR SAVE SYSTEM
    // =====================================

    // Ждём, пока SaveSystem найдёт игрока
    // и восстановит его позицию.

    while (SaveSystem.Instance != null &&
           SaveSystem.Instance.IsPreparingScene)
    {
        yield return null;
    }


    // =====================================
    // 4. WAIT FOR CAMERA INITIALIZATION
    // =====================================

    // Даём камере несколько кадров,
    // чтобы она успела занять правильное положение.

    yield return null;

    yield return new WaitForEndOfFrame();

    yield return null;

    yield return new WaitForEndOfFrame();


    // =====================================
    // 5. VERIFY SCENE
    // =====================================

    if (SceneManager.GetActiveScene().name != sceneName)
    {
        Debug.LogError(
            "The requested gameplay scene was not loaded."
        );


        // Возвращаем меню.

        _menuRoot.SetActive(true);

        _menuGroup.alpha = 1f;

        _menuGroup.interactable = true;

        _menuGroup.blocksRaycasts = true;


        SetEventSystemNavigation(true);


        AudioSystem.Instance?.SetMenuActive(true);


        // Снимаем чёрное затемнение,
        // чтобы игрок не остался на чёрном экране.

        yield return FadeFromBlack();


        _transitioning = false;

        yield break;
    }


    // =====================================
    // 6. HIDE MENU WHILE SCREEN IS BLACK
    // =====================================

    // Только теперь можно выключить меню.
    // На экране всё ещё находится чёрный FadeOverlay.

    _menuRoot.SetActive(false);


    _gameStarted = true;

    _paused = false;

    _optionsOpenedFromPause = false;


    // =====================================
    // 7. PREPARE GAMEPLAY
    // =====================================

    Time.timeScale = 1f;

    SetInputMode(InputMode.Explore);


    Cursor.lockState = CursorLockMode.Locked;

    Cursor.visible = false;


    // =====================================
    // 8. SHOW GAMEPLAY
    // =====================================

    // Убираем чёрное затемнение.
    // Игрок увидит уже подготовленную сцену.

    yield return FadeFromBlack();


    _transitioning = false;


    Debug.Log(
        $"[Menu] Gameplay started successfully: {sceneName}"
    );
}


// =========================================
// CLOSE SAVE SLOTS
// =========================================

public void CloseSaveSlots()
{
    if (_saveSlotPanel != null)
        _saveSlotPanel.HideWithoutReturn();


    ShowTitlePage();

    SetEventSystemNavigation(true);

    MenuBracketButton.UsePointerMode();

    _titleScreen.SelectFirstButton();
}


// =========================================
// CONTINUE BUTTON STATE
// =========================================


    // =========================================
    // PAUSE MENU
    // =========================================

    private void PauseGame()
    {
        if (!_gameStarted || _paused || _transitioning)
            return;


        // Сохраняем состояние игры.

        _savedTimeScale = Time.timeScale;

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
        TutorialController tutorial = GetTutorial();
        
        _pauseMenu.UpdateRestartLabel(tutorial != null && tutorial.IsRunning);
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
        
        SaveSystem.Instance?.SaveActiveSlot();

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

        _titleScreen.SelectFirstButton();

        yield return FadeFromBlack();

        _transitioning = false;
    }
    // =========================================
    // OPTIONS PAGE
    // =========================================

    public void OpenOptions()
    {
        if (_transitioning || _optionsPanel == null)
            return;


        _optionsOpenedFromPause = _paused;


        // Очищаем старое выделение EventSystem.

        ClearEventSystemSelection();

        _titleScreen.ResetVisuals();
        _pauseMenu.ResetVisuals();

        _titleScreen.Hide();
        _pauseMenu.Hide();
        
        _optionsPanel.Show();
        
        MenuBracketButton.UseNavigationMode();
        
        _optionsPanel.SelectBackButton();
    }


    public void BackFromOptions()
    {
        if (_optionsPanel == null)
            return;


        // Убираем выделение кнопки Back.

        ClearEventSystemSelection();

        _optionsPanel.ResetVisuals();
        _optionsPanel.Hide();

        // Возвращаем страницу,
        // из которой открывались настройки.

        if (_optionsOpenedFromPause)
        {
            ShowPausePage();
            _pauseMenu.SelectFirstButton();
        }
        else
        {
            ShowTitlePage();
            _titleScreen.SelectFirstButton();
        }
    }


    // =========================================
    // AUDIO VOLUME CONTROL
    // =========================================

    public void SetMasterVolume(float value)
    {
        _optionsPanel.SetMasterVolume(value);
    }


    public void SetMusicVolume(float value)
    {
        _optionsPanel.SetMusicVolume(value);
    }


    public void SetSfxVolume(float value)
    {
        _optionsPanel.SetSfxVolume(value);
    }


    public void SetMuteAll(bool muted)
    {
        _optionsPanel.SetMuteAll(muted);
    }


    // =========================================
    // SYNCHRONIZE AUDIO UI
    // =========================================

    private void SyncAudioSettingsUI()
    {
        if (_optionsPanel != null)
        {
            _optionsPanel.SyncAudioSettingsUI();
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
        _pauseMenu.Hide();
        _optionsPanel.Hide();
        
        _saveSlotPanel?.HideWithoutReturn();
        _titleScreen.Show();
    }


    private void ShowPausePage()
    {
        _titleScreen.Hide();
        _optionsPanel.Hide();
        
        _pauseMenu.Show();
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
        
        _pauseMenu.ResetVisuals();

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
            _pauseMenu.SelectFirstButton();
        }
        else if (!_gameStarted)
        {
            _titleScreen.SelectFirstButton();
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
