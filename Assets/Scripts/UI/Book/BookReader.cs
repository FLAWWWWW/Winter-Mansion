using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Окно чтения книги (отдельный Canvas).
/// Один BookReader на сцену — его используют все BookInteractable.
///
/// Управление:
///   ← / A и → / D — листать страницы,
///   Esc / E — закрыть.
/// </summary>
public class BookReader : MonoBehaviour
{
    // =========================================
    // REFERENCES
    // =========================================

    [Header("UI")]
    [Tooltip("Панель книги. Пусто = сам объект со скриптом (тогда он не выключается, а скрывается через Canvas Group).")]
    [SerializeField] private GameObject _bookPanel;

    [Tooltip("Canvas Group на панели. Пусто = берётся с панели автоматически.")]
    [SerializeField] private CanvasGroup _bookGroup;

    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _pageText;
    [SerializeField] private TMP_Text _pageNumberText;


    [Header("Buttons (optional)")]
    [SerializeField] private Button _previousButton;
    [SerializeField] private Button _nextButton;
    [SerializeField] private Button _closeButton;


    [Header("Screen Fade")]
    [Tooltip("Тот же ScreenFade, что используют часы (FadeOverlay).")]
    private ScreenFade FadeService => ScreenFade.Instance;

    [Header("Animation")]
    [SerializeField, Min(0f)] private float _panelFadeDuration = 0.35f;


    // =========================================
    // STATE
    // =========================================

    private string[] _pages;
    private int _currentPage;

    private bool _isOpen;
    private bool _isTransitioning;

    private InputMode _previousInputMode = InputMode.Explore;
    private CursorLockMode _previousLockState;
    private bool _previousCursorVisibility;

    private Coroutine _panelFade;

    // Панель = сам объект скрипта: его нельзя выключать,
    // иначе скрипт выключит сам себя.
    private bool PanelIsSelf => _bookPanel == gameObject;

    public bool IsOpen => _isOpen;
    public bool IsBusy => _isOpen || _isTransitioning;


    // =========================================
    // INITIALIZATION
    // =========================================

    private void Awake()
    {
        if (_bookPanel == null)
            _bookPanel = gameObject;

        if (_bookGroup == null)
            _bookGroup = _bookPanel.GetComponent<CanvasGroup>();

        if (PanelIsSelf && _bookGroup == null)
        {
            Debug.LogError(
                "BookReader: panel is the script object itself, add a Canvas Group to hide it.",
                this
            );
        }

        SetPanelActive(false);

        if (_bookGroup != null)
        {
            _bookGroup.alpha = 0f;
            _bookGroup.interactable = false;
            _bookGroup.blocksRaycasts = false;
        }

        _previousButton?.onClick.AddListener(PreviousPage);
        _nextButton?.onClick.AddListener(NextPage);
        _closeButton?.onClick.AddListener(Close);
    }


    // =========================================
    // INPUT
    // =========================================

    private void Update()
    {
        if (!_isOpen || _isTransitioning)
            return;

        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;


        if (keyboard.escapeKey.wasPressedThisFrame ||
            keyboard.eKey.wasPressedThisFrame)
        {
            Close();
            return;
        }

        if (keyboard.rightArrowKey.wasPressedThisFrame ||
            keyboard.dKey.wasPressedThisFrame)
        {
            NextPage();
        }
        else if (keyboard.leftArrowKey.wasPressedThisFrame ||
                 keyboard.aKey.wasPressedThisFrame)
        {
            PreviousPage();
        }
    }


    // =========================================
    // OPEN
    // =========================================

    public bool Open(string title, string[] pages)
    {
        if (IsBusy)
            return false;


        if (_pageText == null ||
            FadeService == null)
        {
            Debug.LogError(
                "BookReader has missing references!",
                gameObject
            );

            return false;
        }


        _pages = pages != null && pages.Length > 0
            ? pages
            : new[] { string.Empty };

        _currentPage = 0;


        // Сохраняем и блокируем режим управления.

        if (InputModeController.Instance != null)
        {
            _previousInputMode = InputModeController.Instance.Mode;

            InputModeController.Instance.SetMode(InputMode.Locked);
        }


        // Показываем курсор.

        _previousLockState = Cursor.lockState;
        _previousCursorVisibility = Cursor.visible;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;


        // Заполняем книгу.

        if (_titleText != null)
            _titleText.text = title;

        ShowPage(0);


        // Книга должна быть поверх FadeOverlay в том же Canvas.
        _bookPanel.transform.SetAsLastSibling();

        SetPanelActive(true);

        _isOpen = true;
        _isTransitioning = true;


        // Затемняем фон и плавно показываем книгу.

        FadeService.FadeIn();

        StartPanelFade(1f, () =>
        {
            _isTransitioning = false;

            if (_bookGroup != null)
            {
                _bookGroup.interactable = true;
                _bookGroup.blocksRaycasts = true;
            }
        });

        return true;
    }


    // =========================================
    // CLOSE
    // =========================================

    public void Close()
    {
        if (!_isOpen || _isTransitioning)
            return;


        _isOpen = false;
        _isTransitioning = true;


        if (_bookGroup != null)
        {
            _bookGroup.interactable = false;
            _bookGroup.blocksRaycasts = false;
        }


        StartPanelFade(0f, () =>
        {
            SetPanelActive(false);
        });


        // Режим управления возвращаем только после
        // полного исчезновения затемнения, как у часов.
        // Так Esc не откроет сразу меню паузы.

        FadeService.FadeOut(RestoreAfterClosing);
    }


    private void RestoreAfterClosing()
    {
        Cursor.lockState = _previousLockState;
        Cursor.visible = _previousCursorVisibility;

        if (InputModeController.Instance != null)
        {
            InputModeController.Instance.SetMode(_previousInputMode);
        }

        _isTransitioning = false;
    }


    // =========================================
    // PAGES
    // =========================================

    public void NextPage()
    {
        if (!_isOpen || _pages == null)
            return;

        if (_currentPage < _pages.Length - 1)
            ShowPage(_currentPage + 1);
    }


    public void PreviousPage()
    {
        if (!_isOpen || _pages == null)
            return;

        if (_currentPage > 0)
            ShowPage(_currentPage - 1);
    }


    private void ShowPage(int index)
    {
        _currentPage = Mathf.Clamp(index, 0, _pages.Length - 1);

        _pageText.text = _pages[_currentPage];

        if (_pageNumberText != null)
        {
            _pageNumberText.text = _pages.Length > 1
                ? $"{_currentPage + 1} / {_pages.Length}"
                : string.Empty;
        }

        if (_previousButton != null)
            _previousButton.gameObject.SetActive(_currentPage > 0);

        if (_nextButton != null)
            _nextButton.gameObject.SetActive(_currentPage < _pages.Length - 1);
    }


    // =========================================
    // PANEL FADE
    // =========================================

    private void SetPanelActive(bool active)
    {
        // Сам объект скрипта не выключаем — только прячем через alpha.
        if (!PanelIsSelf)
            _bookPanel.SetActive(active);
    }

    private void StartPanelFade(float target, System.Action onComplete)
    {
        if (_panelFade != null)
            StopCoroutine(_panelFade);

        _panelFade = StartCoroutine(PanelFadeRoutine(target, onComplete));
    }


    private IEnumerator PanelFadeRoutine(float target, System.Action onComplete)
    {
        if (_bookGroup != null)
        {
            float start = _bookGroup.alpha;
            float elapsed = 0f;

            // unscaled — работает даже при паузе времени.
            while (elapsed < _panelFadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;

                float t = Mathf.Clamp01(elapsed / _panelFadeDuration);

                _bookGroup.alpha = Mathf.SmoothStep(start, target, t);

                yield return null;
            }

            _bookGroup.alpha = target;
        }

        _panelFade = null;

        onComplete?.Invoke();
    }
}
