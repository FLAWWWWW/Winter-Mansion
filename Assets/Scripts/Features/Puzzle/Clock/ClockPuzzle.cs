
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class ClockPuzzle : MonoBehaviour
{
    // =========================================
    // PUZZLE SETTINGS
    // =========================================

    [Header("Puzzle Settings")]

    [SerializeField, Range(0, 23)]
    private int _targetHour = 14;

    [SerializeField, Range(0, 59)]
    private int _targetMinute = 32;


    // =========================================
    // UI
    // =========================================

    [Header("UI")]

    [SerializeField] private GameObject _clockPanel;

    [SerializeField] private TMP_Text _timeText;

    [SerializeField] private TMP_Text _hintText;



    // =========================================
    // SOLVED FEEDBACK
    // =========================================

    [Header("Solved Feedback")]

    [SerializeField] private string _hintMessage = "Выставь правильное время";

    [SerializeField] private string _solvedMessage = "Верно! Механизм щёлкнул...";

    [SerializeField] private Color _solvedColor = new Color(0.55f, 1f, 0.6f, 1f);

    [Tooltip("Сколько секунд показывать сообщение об успехе перед закрытием часов.")]
    [SerializeField, Min(0f)] private float _solvedDisplayTime = 2f;


    // =========================================
    // CLOCK HANDS
    // =========================================

    [Header("Clock Hands")]

    [SerializeField] private ClockHand _hourHand;

    [SerializeField] private ClockHand _minuteHand;


    // =========================================
    // SCREEN FADE
    // =========================================

    [Header("Screen Fade")]
    
    private ScreenFade FadeService => ScreenFade.Instance;

    // =========================================
    // SOUND
    // =========================================

    [Header("Sound")]

    [SerializeField] private AudioSource _audioSource;

    [SerializeField] private AudioClip _successSound;


    // =========================================
    // ON SOLVED EVENT
    // =========================================

    [Header("On Solved")]

    [SerializeField] private UnityEvent _onSolved;


    // =========================================
    // PUZZLE STATE
    // =========================================

    private bool _isOpen;

    private bool _isTransitioning;

    private bool _isSolved;

    private bool _isDragging;

    private bool _draggedHourHand;


    // =========================================
    // COMMITTED TIME
    // =========================================

    private int _currentHour;

    private int _currentMinute;


    // =========================================
    // PREVIEW ANGLES
    // =========================================

    private float _previewHourAngle;

    private float _previewMinuteAngle;


    // =========================================
    // DRAG START VALUES
    // =========================================

    private int _dragStartHour;

    private int _dragStartMinute;

    private float _dragStartHourAngle;

    private float _minuteDragDeltaDegrees;

    private float _hourDragDeltaDegrees;


    // =========================================
    // HOUR HAND OFFSET
    // =========================================

    private float _hourHandOffset;


    // =========================================
    // PREVIOUS INPUT STATE
    // =========================================

    private InputMode _previousInputMode;

    private CursorLockMode _previousLockState;

    private bool _previousCursorVisibility;


    // =========================================
    // INITIALIZATION
    // =========================================

    private void Awake()
    {
        if (_clockPanel != null)
        {
            _clockPanel.SetActive(false);
        }
    }


    private void Start()
    {
        _currentHour = 0;

        _currentMinute = 0;

        _hourHandOffset = 0f;


        ApplyCommittedAngles();

        UpdateTimeText();


        if (_hintText != null)
        {
            _hintText.text = _hintMessage;
        }
    }


    // =========================================
    // INPUT
    // =========================================

    private void Update()
    {
        if (!_isOpen || _isTransitioning || _isSolved)
            return;


        if (Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            ClosePuzzle();
        }
    }


    // =========================================
    // LIVE TIME TEXT
    // =========================================

    // Каждый кадр, пока часы открыты, текст показывает время
    // ровно по текущему положению стрелок — в том числе во время вращения.

    private void LateUpdate()
    {
        if (_timeText == null ||
            _isSolved ||
            _hourHand == null ||
            _minuteHand == null ||
            _clockPanel == null ||
            !_clockPanel.activeInHierarchy)
        {
            return;
        }

        if (_isDragging)
        {
            GetPreviewTime(out int hour, out int minute);
            _timeText.text = FormatTime(hour, minute);
        }
        else
        {
            _timeText.text = FormatTime(_currentHour, _currentMinute);
        }
    }


    // =========================================
    // 24-HOUR TIME WHILE DRAGGING
    // =========================================

    // Циферблат 12-часовой, но время считаем в 24-часовом формате:
    // каждый полный оборот часовой стрелки через 12 переключает 00–11 ⇄ 12–23,
    // а минутная стрелка через 12 переносит час (23:59 → 00:00).
    private void GetPreviewTime(out int hour, out int minute)
    {
        if (_draggedHourHand)
        {
            // Угол часовой стрелки «без обрезки по 360°»: вторая половина суток = +360°.
            float startUnwrapped = _dragStartHourAngle + (_dragStartHour >= 12 ? 360f : 0f);
            float unwrapped = startUnwrapped + _hourDragDeltaDegrees;

            hour = PositiveModulo(Mathf.FloorToInt(unwrapped / 30f + 0.001f), 24);
            minute = _dragStartMinute;   // при вращении часовой минуты не меняются
        }
        else
        {
            int totalMinutes =
                _dragStartHour * 60 +
                _dragStartMinute +
                Mathf.RoundToInt(_minuteDragDeltaDegrees / 6f);

            hour = PositiveModulo(Mathf.FloorToInt(totalMinutes / 60f), 24);
            minute = PositiveModulo(totalMinutes, 60);
        }
    }


    // =========================================
    // OPEN PUZZLE
    // =========================================

    // Вызывается через существующий Interactable.
    // Interactor.cs менять не нужно.

    public void OpenPuzzle()
    {
        if (_isOpen || _isTransitioning || _isSolved)
            return;


        // Проверяем обязательные ссылки.

        if (_clockPanel == null ||
            _hourHand == null ||
            _minuteHand == null ||
            FadeService == null)
        {
            Debug.LogError(
                "ClockPuzzle has missing references!",
                gameObject
            );

            return;
        }


        WarnIfTextOutsidePanel(_timeText, "Time Text");
        WarnIfTextOutsidePanel(_hintText, "Hint Text");


        // Сохраняем предыдущий режим управления.

        if (InputModeController.Instance != null)
        {
            _previousInputMode =
                InputModeController.Instance.Mode;


            InputModeController.Instance.SetMode(
                InputMode.Locked
            );
        }


        // Сохраняем состояние курсора.

        _previousLockState = Cursor.lockState;

        _previousCursorVisibility = Cursor.visible;


        Cursor.lockState = CursorLockMode.None;

        Cursor.visible = true;


        // Переключаем музыку на головоломку.

        AudioSystem.Instance?.SetPuzzleActive(true);


        // Показываем интерфейс часов.

        _clockPanel.SetActive(true);


        _isOpen = true;

        _isTransitioning = true;


        // Затемняем экран.

        FadeService.FadeIn(() =>
        {
            _isTransitioning = false;
        });
    }


    // =========================================
    // BEGIN HAND DRAG
    // =========================================

    // Вызывается ClockHand при начале перетаскивания.

    public bool BeginHandDrag(bool isHourHand)
    {
        if (!_isOpen ||
            _isTransitioning ||
            _isSolved ||
            _isDragging)
        {
            return false;
        }


        _isDragging = true;

        _draggedHourHand = isHourHand;


        // Сохраняем зафиксированное время.

        _dragStartHour = _currentHour;

        _dragStartMinute = _currentMinute;


        _minuteDragDeltaDegrees = 0f;

        _hourDragDeltaDegrees = 0f;


        // Берём реальные визуальные углы стрелок.

        _previewHourAngle = _hourHand.ClockwiseAngle;

        _previewMinuteAngle = _minuteHand.ClockwiseAngle;


        _dragStartHourAngle = _previewHourAngle;


        return true;
    }


    // =========================================
    // DRAG HAND
    // =========================================

    // Вызывается ClockHand во время вращения.

    public void DragHand(bool isHourHand, float deltaAngle)
    {
        if (!_isDragging ||
            _isSolved ||
            _isTransitioning)
        {
            return;
        }


        // Нельзя одновременно вращать другую стрелку.

        if (_draggedHourHand != isHourHand)
            return;


        if (isHourHand)
        {
            // Вращаем только часовую стрелку.

            _previewHourAngle += deltaAngle;

            _hourDragDeltaDegrees += deltaAngle;
        }
        else
        {
            // Вращаем минутную стрелку.

            _previewMinuteAngle += deltaAngle;

            _minuteDragDeltaDegrees += deltaAngle;


            // Часовая двигается пропорционально минутной.
            // Один оборот минутной = один часовой сектор.

            _previewHourAngle += deltaAngle / 12f;
        }


        // Обновляем визуальное положение стрелок.

        _hourHand.SetAngle(_previewHourAngle);

        _minuteHand.SetAngle(_previewMinuteAngle);


        // Показываем предварительное время.

        UpdatePreviewTimeText();
    }


    // =========================================
    // END HAND DRAG
    // =========================================

    // Фиксируем значение только после отпускания стрелки.

    public void EndHandDrag(bool isHourHand, bool hasMoved)
    {
        if (!_isDragging)
            return;


        if (_draggedHourHand != isHourHand)
            return;


        _isDragging = false;


        // Если стрелка фактически не двигалась,
        // возвращаем предыдущее зафиксированное время.

        if (!hasMoved)
        {
            ApplyCommittedAngles();

            UpdateTimeText();

            return;
        }


        if (isHourHand)
        {
            // =================================
            // PLAYER MOVED HOUR HAND
            // =================================

            float normalizedAngle =
                Mathf.Repeat(_previewHourAngle, 360f);


            // Каждый сектор 30 градусов = один час,
            // полный оборот через 12 — смена половины суток (24-часовой формат).

            GetPreviewTime(out _currentHour, out _);


            // Минуты остаются неизменными.

            float normalAngle =
                (_currentHour % 12) * 30f +
                _currentMinute * 0.5f;


            // Сохраняем плавное положение часовой стрелки.

            _hourHandOffset = Mathf.DeltaAngle(
                normalAngle,
                normalizedAngle
            );
        }
        else
        {
            // =================================
            // PLAYER MOVED MINUTE HAND
            // =================================

            int movedMinutes = Mathf.RoundToInt(
                _minuteDragDeltaDegrees / 6f
            );


            int totalMinutes =
                _dragStartMinute + movedMinutes;


            // Учитываем переход через 60 и 0 минут.

            int hourCarry =
                Mathf.FloorToInt(totalMinutes / 60f);


            _currentMinute = PositiveModulo(
                totalMinutes,
                60
            );


            _currentHour = PositiveModulo(
                _dragStartHour + hourCarry,
                24
            );


            // Минутная стрелка фиксируется на минуте.

            _previewMinuteAngle = _currentMinute * 6f;


            // Часовая стрелка остаётся плавной.

            _previewHourAngle = Mathf.Repeat(
                _dragStartHourAngle +
                movedMinutes * 0.5f,
                360f
            );


            float normalAngle =
                (_currentHour % 12) * 30f +
                _currentMinute * 0.5f;


            _hourHandOffset = Mathf.DeltaAngle(
                normalAngle,
                _previewHourAngle
            );
        }


        // Применяем зафиксированные углы.

        ApplyCommittedAngles();

        UpdateTimeText();


        // Проверяем решение только после отпускания.

        CheckSolution();
    }


    // =========================================
    // CANCEL DRAG
    // =========================================

    public void CancelHandDrag(bool isHourHand)
    {
        if (!_isDragging ||
            _draggedHourHand != isHourHand)
        {
            return;
        }


        _isDragging = false;


        ApplyCommittedAngles();

        UpdateTimeText();
    }


    // =========================================
    // POSITIVE MODULO
    // =========================================

    private int PositiveModulo(int value, int modulo)
    {
        return (value % modulo + modulo) % modulo;
    }


    // =========================================
    // APPLY COMMITTED ANGLES
    // =========================================

    private void ApplyCommittedAngles()
    {
        float minuteAngle = _currentMinute * 6f;


        float hourAngle =
            (_currentHour % 12) * 30f +
            _currentMinute * 0.5f +
            _hourHandOffset;


        _previewHourAngle = hourAngle;

        _previewMinuteAngle = minuteAngle;


        if (_hourHand != null)
        {
            _hourHand.SetAngle(hourAngle);
        }


        if (_minuteHand != null)
        {
            _minuteHand.SetAngle(minuteAngle);
        }
    }


    // =========================================
    // UPDATE PREVIEW TIME TEXT
    // =========================================

    private void UpdatePreviewTimeText()
    {
        if (_timeText == null)
            return;

        GetPreviewTime(out int previewHour, out int previewMinute);

        _timeText.text = FormatTime(previewHour, previewMinute);
    }


    // =========================================
    // UPDATE COMMITTED TIME TEXT
    // =========================================

    private void UpdateTimeText()
    {
        if (_timeText == null)
            return;


        _timeText.text = FormatTime(_currentHour, _currentMinute);
    }


    // 24-часовой формат: 00:00 … 23:59.
    private string FormatTime(int hour, int minute)
    {
        return $"{hour:00}:{minute:00}";
    }


    // Текст должен лежать внутри панели часов — иначе его не видно.
    private void WarnIfTextOutsidePanel(TMP_Text text, string fieldName)
    {
        if (text == null || _clockPanel == null)
            return;

        if (!text.transform.IsChildOf(_clockPanel.transform))
        {
            Debug.LogWarning(
                $"ClockPuzzle: '{fieldName}' points to '{text.name}', which is not inside the clock panel " +
                $"('{_clockPanel.name}') — the player will not see it.",
                text
            );
        }
    }


    // =========================================
    // CHECK SOLUTION
    // =========================================

    private void CheckSolution()
    {
        // Сравниваем в 24-часовом формате: 14:32 и 02:32 — разное время.
        if (_currentHour != _targetHour)
            return;


        if (_currentMinute != _targetMinute)
            return;


        CompletePuzzle();
    }


    // =========================================
    // COMPLETE PUZZLE
    // =========================================

    private void CompletePuzzle()
    {
        if (_isSolved)
            return;


        _isSolved = true;

        _isOpen = false;

        _isDragging = false;

        _isTransitioning = true;


        ShowSolvedFeedback();


        // Вызываем события, подключённые в Inspector.
        // Например, перемещение сундука.

        _onSolved?.Invoke();


        StartCoroutine(FinishPuzzle());
    }


    private void ShowSolvedFeedback()
    {
        // Время на часах подсвечиваем «правильным» цветом.
        if (_timeText != null)
        {
            UpdateTimeText();
            _timeText.color = _solvedColor;
        }

        // Сообщение — в Hint Text, а если его нет — под временем.
        if (_hintText != null && _hintText != _timeText)
        {
            _hintText.text = _solvedMessage;
            _hintText.color = _solvedColor;
        }
        else if (_timeText != null)
        {
            _timeText.text = FormatTime(_currentHour, _currentMinute) + System.Environment.NewLine + _solvedMessage;
        }

        Debug.Log("Clock puzzle solved!");
    }


    // =========================================
    // FINISH PUZZLE
    // =========================================

    private IEnumerator FinishPuzzle()
    {
        float waitTime = 0.5f;


        if (_successSound != null)
        {
            // Сначала пробуем использовать общий AudioManager.

            if (AudioSystem.Instance != null)
            {
                AudioSystem.Instance.PlaySfx(
                    _successSound
                );
            }
            else if (_audioSource != null)
            {
                // Запасной вариант, если AudioManager отсутствует.

                _audioSource.PlayOneShot(_successSound);
            }


            waitTime = _successSound.length;
        }


        // Даём игроку прочитать сообщение об успехе.
        waitTime = Mathf.Max(waitTime, _solvedDisplayTime);


        // Используем реальное время.
        // Это работает даже при остановленном Time.timeScale.

        yield return new WaitForSecondsRealtime(waitTime);


        if (_clockPanel != null)
        {
            _clockPanel.SetActive(false);
        }


        // Плавно убираем затемнение и восстанавливаем управление.

        FadeService.FadeOut(RestoreAfterClosing);
    }


    // =========================================
    // CLOSE PUZZLE
    // =========================================

    public void ClosePuzzle()
    {
        if (!_isOpen || _isTransitioning)
            return;


        _isDragging = false;


        // Отменяем незавершённое вращение.

        ApplyCommittedAngles();

        UpdateTimeText();


        _isOpen = false;

        _isTransitioning = true;


        _clockPanel.SetActive(false);


        FadeService.FadeOut(RestoreAfterClosing);
    }


    // =========================================
    // RESTORE AFTER CLOSING
    // =========================================

    private void RestoreAfterClosing()
    {
        // Восстанавливаем курсор.

        Cursor.lockState = _previousLockState;

        Cursor.visible = _previousCursorVisibility;


        // Восстанавливаем предыдущий режим управления.

        if (InputModeController.Instance != null)
        {
            InputModeController.Instance.SetMode(
                _previousInputMode
            );
        }


        // Возвращаем музыкальную систему
        // к актуальному игровому состоянию.

        AudioSystem.Instance?.SetPuzzleActive(false);


        _isTransitioning = false;
    }
}
