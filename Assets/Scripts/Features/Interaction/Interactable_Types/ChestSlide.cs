using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Тайный люк (SecretHatch).
/// Открывается после решения часов (UnlockFromPuzzle), по E:
///   1. приподнимается вверх на Lift Height,
///   2. отъезжает на Slide Offset (по умолчанию −3 по X),
///   3. (опционально) опускается обратно на пол.
/// В конце вызывает On Opened — сюда подключается Hole (SceneTransitionTrigger.Arm).
/// </summary>
public class ChestSlide : MonoBehaviour, IInteractable
{
    [Header("Interaction")]
    [SerializeField] private string _prompt = "Move hatch";

    [Header("Lift")]
    [Tooltip("На сколько метров поднять перед сдвигом.")]
    [SerializeField] private float _liftHeight = 1f;
    [SerializeField, Min(0f)] private float _liftDuration = 0.6f;

    [Header("Slide")]
    [Tooltip("Сдвиг в мировых координатах. (-3, 0, 0) = на 3 м в сторону −X.")]
    [SerializeField] private Vector3 _slideOffset = new Vector3(-3f, 0f, 0f);
    [SerializeField, Min(0f)] private float _slideDuration = 1.2f;

    [Header("Lower")]
    [Tooltip("После сдвига опустить обратно на исходную высоту.")]
    [SerializeField] private bool _lowerAfterSlide;
    [SerializeField, Min(0f)] private float _lowerDuration = 0.4f;

    [Header("Interaction Layers")]
    [SerializeField] private int _lockedLayer = 0;
    [SerializeField] private int _interactableLayer = 6;

    [Header("Events")]
    [Tooltip("Люк полностью открыт. Сюда — Hole → SceneTransitionTrigger.Arm.")]
    [SerializeField] private UnityEvent _onOpened;

    private bool _isUnlocked;
    private bool _isMoving;
    private bool _hasMoved;

    public string InteractionPrompt => _prompt;
    public bool IsOpened => _hasMoved;


    private void Awake()
    {
        // До решения головоломки люк нельзя обнаружить через Interactor.
        gameObject.layer = _lockedLayer;
    }


    // Вызывается после решения часов (ClockPuzzle → On Solved).
    public void UnlockFromPuzzle()
    {
        if (_isUnlocked)
            return;

        _isUnlocked = true;
        gameObject.layer = _interactableLayer;

        Debug.Log("Secret hatch unlocked!");
    }


    public bool Interact(Interactor interactor)
    {
        if (!_isUnlocked || _isMoving || _hasMoved)
            return false;

        StartCoroutine(OpenRoutine());
        return true;
    }


    private IEnumerator OpenRoutine()
    {
        _isMoving = true;

        // Пока двигается — с ним больше не взаимодействуем.
        gameObject.layer = _lockedLayer;

        Vector3 start = transform.position;
        Vector3 lifted = start + Vector3.up * _liftHeight;
        Vector3 slid = lifted + _slideOffset;

        // 1. Вверх.
        yield return MoveTo(start, lifted, _liftDuration);

        // 2. В сторону.
        yield return MoveTo(lifted, slid, _slideDuration);

        // 3. Обратно вниз (по желанию).
        if (_lowerAfterSlide)
            yield return MoveTo(slid, slid - Vector3.up * _liftHeight, _lowerDuration);

        _isMoving = false;
        _hasMoved = true;

        Debug.Log("Secret hatch opened. Hole revealed!");

        _onOpened?.Invoke();
    }


    private IEnumerator MoveTo(Vector3 from, Vector3 to, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            transform.position = Vector3.Lerp(from, to, t);

            yield return null;
        }

        transform.position = to;
    }
}
