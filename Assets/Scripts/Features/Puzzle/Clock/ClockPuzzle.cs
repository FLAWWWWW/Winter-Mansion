using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class ClockPuzzle : MonoBehaviour
{
    [Header("Puzzle Settings")]

    [SerializeField, Range(0, 23)]
    private int _targetHour = 14;

    [SerializeField, Range(0, 59)]
    private int _targetMinute = 32;


    [Header("UI")]

    [SerializeField] private GameObject _clockPanel;

    [SerializeField] private ClockView _view;


    [Header("Solved Feedback")]

    [Tooltip("Сколько секунд показывать сообщение об успехе.")]
    [SerializeField, Min(0f)]
    private float _solvedDisplayTime = 2f;


    [Header("Sound")]

    [SerializeField] private AudioSource _audioSource;

    [SerializeField] private AudioClip _successSound;


    [Header("On Solved")]

    [SerializeField] private UnityEvent _onSolved;


    private ClockModel _model;

    private bool _isOpen;
    private bool _isTransitioning;
    private bool _isSolved;

    private InputMode _previousInputMode;


    private ScreenFade FadeService => ScreenFade.Instance;


    private void Awake()
    {
        _model = new ClockModel();

        if (_clockPanel != null)
            _clockPanel.SetActive(false);
    }


    private void Start()
    {
        _model.Reset();

        if (_view == null)
        {
            Debug.LogError(
                "ClockPuzzle: ClockView is not assigned!",
                this
            );

            return;
        }

        _view.Initialize(_clockPanel);

        ApplyCommittedAngles();

        UpdateTimeText();

        _view.SetInitialHint();
    }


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


    private void LateUpdate()
    {
        if (!_isOpen ||
            _isTransitioning ||
            _isSolved ||
            _model == null ||
            !_model.IsDragging)
        {
            return;
        }

        UpdatePreviewTimeText();
    }


    // =========================================
    // OPEN PUZZLE
    // =========================================

    public void OpenPuzzle()
    {
        if (_isOpen || _isTransitioning || _isSolved)
            return;


        if (_clockPanel == null ||
            _view == null ||
            FadeService == null)
        {
            Debug.LogError(
                "ClockPuzzle: Missing ClockPanel, ClockView or ScreenFade.",
                this
            );

            return;
        }


        _view.Initialize(_clockPanel);


        // Сохраняем предыдущий режим управления.

        if (InputModeController.Instance != null)
        {
            _previousInputMode =
                InputModeController.Instance.Mode;

            InputModeController.Instance.SetMode(
                InputMode.Locked
            );
        }


        // Переключаем музыку на головоломку.

        AudioSystem.Instance?.SetPuzzleActive(true);


        // Показываем интерфейс часов.

        _clockPanel.SetActive(true);

        _isOpen = true;
        _isTransitioning = true;

        UpdateTimeText();


        // Затемняем экран.

        FadeService.FadeIn(() =>
        {
            _isTransitioning = false;
        });
    }


    // =========================================
    // BEGIN HAND DRAG
    // =========================================

    public bool BeginHandDrag(bool isHourHand)
    {
        if (!_isOpen ||
            _isTransitioning ||
            _isSolved ||
            _model == null)
        {
            return false;
        }

        return _model.BeginHandDrag(isHourHand);
    }


    // =========================================
    // DRAG HAND
    // =========================================

    public void DragHand(bool isHourHand, float deltaAngle)
    {
        if (!_isOpen || _isTransitioning || _isSolved)
            return;

        if (!_model.DragHand(isHourHand, deltaAngle))
            return;

        ApplyCommittedAngles();

        UpdatePreviewTimeText();
    }


    // =========================================
    // END HAND DRAG
    // =========================================

    public void EndHandDrag(bool isHourHand, bool hasMoved)
    {
        if (!_model.IsDragging ||
            _model.IsHourHandDragging != isHourHand)
        {
            return;
        }


        bool committed = _model.EndHandDrag(
            isHourHand,
            hasMoved
        );

        ApplyCommittedAngles();

        UpdateTimeText();


        // Проверяем решение только после реального движения.

        if (committed)
            CheckSolution();
    }


    // =========================================
    // CANCEL DRAG
    // =========================================

    public void CancelHandDrag(bool isHourHand)
    {
        if (!_model.CancelHandDrag(isHourHand))
            return;

        ApplyCommittedAngles();

        UpdateTimeText();
    }


    // =========================================
    // APPLY ANGLES
    // =========================================

    private void ApplyCommittedAngles()
    {
        if (_view == null || _model == null)
            return;

        _view.SetHandAngles(
            _model.HourHandAngle,
            _model.MinuteHandAngle
        );
    }


    // =========================================
    // UPDATE PREVIEW TIME
    // =========================================

    private void UpdatePreviewTimeText()
    {
        if (_view == null)
            return;

        _model.GetPreviewTime(
            out int hour,
            out int minute
        );

        _view.SetTime(hour, minute);
    }


    // =========================================
    // UPDATE COMMITTED TIME
    // =========================================

    private void UpdateTimeText()
    {
        if (_view == null || _model == null)
            return;

        _view.SetTime(
            _model.CurrentHour,
            _model.CurrentMinute
        );
    }


    // =========================================
    // CHECK SOLUTION
    // =========================================

    private void CheckSolution()
    {
        if (!_model.IsSolved(_targetHour, _targetMinute))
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

        _model.CancelCurrentDrag();

        _isTransitioning = true;


        ShowSolvedFeedback();


        // События, подключённые в Inspector.
        // Например, разблокировка ChestSlide.

        _onSolved?.Invoke();


        StartCoroutine(FinishPuzzle());
    }


    private void ShowSolvedFeedback()
    {
        if (_view == null || _model == null)
            return;

        _view.ShowSolvedFeedback(
            _model.CurrentHour,
            _model.CurrentMinute
        );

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
            if (AudioSystem.Instance != null)
            {
                AudioSystem.Instance.PlaySfx(
                    _successSound
                );
            }
            else if (_audioSource != null)
            {
                _audioSource.PlayOneShot(_successSound);
            }

            waitTime = _successSound.length;
        }


        waitTime = Mathf.Max(
            waitTime,
            _solvedDisplayTime
        );


        yield return new WaitForSecondsRealtime(waitTime);


        if (_clockPanel != null)
            _clockPanel.SetActive(false);


        FadeService.FadeOut(RestoreAfterClosing);
    }


    // =========================================
    // CLOSE PUZZLE
    // =========================================

    public void ClosePuzzle()
    {
        if (!_isOpen || _isTransitioning)
            return;


        // Отменяем незавершённое вращение.

        _model.CancelCurrentDrag();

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
        if (InputModeController.Instance != null)
        {
            InputModeController.Instance.SetMode(
                _previousInputMode
            );
        }


        AudioSystem.Instance?.SetPuzzleActive(false);


        _isTransitioning = false;
    }
}