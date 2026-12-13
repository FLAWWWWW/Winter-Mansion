using UnityEngine;
using UnityEngine.EventSystems;

public class ClockInput : MonoBehaviour,
    IPointerDownHandler,
    IDragHandler,
    IPointerUpHandler
{
    [Header("Clock Settings")]

    [SerializeField] private RectTransform _clockFace;

    [SerializeField] private ClockPuzzle _puzzle;

    [SerializeField] private bool _isHourHand;


    private bool _isDragging;
    private bool _hasMoved;

    private float _lastPointerAngle;


    private void Awake()
    {
        if (_puzzle == null)
        {
            _puzzle = FindObjectOfType<ClockPuzzle>(true);
        }

        if (_clockFace == null)
        {
            Debug.LogError(
                "ClockInput: Clock Face is not assigned.",
                this
            );
        }

        if (_puzzle == null)
        {
            Debug.LogError(
                "ClockInput: ClockPuzzle is not assigned.",
                this
            );
        }
    }


    public void OnPointerDown(PointerEventData eventData)
    {
        if (_puzzle == null)
            return;

        if (!TryGetPointerAngle(eventData, out float angle))
            return;

        if (!_puzzle.BeginHandDrag(_isHourHand))
            return;

        _isDragging = true;
        _hasMoved = false;

        _lastPointerAngle = angle;
    }


    public void OnDrag(PointerEventData eventData)
    {
        if (!_isDragging)
            return;

        if (!TryGetPointerAngle(eventData, out float angle))
            return;

        float deltaAngle = Mathf.DeltaAngle(
            _lastPointerAngle,
            angle
        );

        _lastPointerAngle = angle;

        if (Mathf.Abs(deltaAngle) < 0.001f)
            return;

        _hasMoved = true;

        _puzzle.DragHand(_isHourHand, deltaAngle);
    }


    public void OnPointerUp(PointerEventData eventData)
    {
        if (!_isDragging)
            return;

        _isDragging = false;

        _puzzle.EndHandDrag(_isHourHand, _hasMoved);

        _hasMoved = false;
    }


    private bool TryGetPointerAngle(
        PointerEventData eventData,
        out float angle)
    {
        angle = 0f;

        if (_clockFace == null)
            return false;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _clockFace,
            eventData.position,
            eventData.pressEventCamera,
            out Vector2 localPoint))
        {
            return false;
        }

        if (localPoint.sqrMagnitude < 1f)
            return false;

        angle = Mathf.Atan2(
            localPoint.x,
            localPoint.y
        ) * Mathf.Rad2Deg;

        angle = Mathf.Repeat(angle, 360f);

        return true;
    }


    private void OnDisable()
    {
        if (_isDragging && _puzzle != null)
        {
            _puzzle.CancelHandDrag(_isHourHand);
        }

        _isDragging = false;
    }
}