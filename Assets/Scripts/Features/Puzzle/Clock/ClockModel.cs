using System;

public sealed class ClockModel
{
    private int _currentHour;
    private int _currentMinute;

    private float _previewHourAngle;
    private float _previewMinuteAngle;

    private float _hourHandOffset;

    private bool _isDragging;
    private bool _draggedHourHand;

    private int _dragStartHour;
    private int _dragStartMinute;

    private float _dragStartHourAngle;
    private float _minuteDragDeltaDegrees;
    private float _hourDragDeltaDegrees;


    public int CurrentHour => _currentHour;
    public int CurrentMinute => _currentMinute;

    public float HourHandAngle => _previewHourAngle;
    public float MinuteHandAngle => _previewMinuteAngle;

    public bool IsDragging => _isDragging;
    public bool IsHourHandDragging => _draggedHourHand;


    public void Reset()
    {
        _currentHour = 0;
        _currentMinute = 0;

        _hourHandOffset = 0f;

        _isDragging = false;
        _draggedHourHand = false;

        ApplyCommittedAngles();
    }


    public bool BeginHandDrag(bool isHourHand)
    {
        if (_isDragging)
            return false;

        _isDragging = true;
        _draggedHourHand = isHourHand;

        _dragStartHour = _currentHour;
        _dragStartMinute = _currentMinute;

        _minuteDragDeltaDegrees = 0f;
        _hourDragDeltaDegrees = 0f;

        _dragStartHourAngle = _previewHourAngle;

        return true;
    }


    public bool DragHand(bool isHourHand, float deltaAngle)
    {
        if (!_isDragging)
            return false;

        if (_draggedHourHand != isHourHand)
            return false;


        if (isHourHand)
        {
            // Двигается только часовая стрелка.

            _previewHourAngle += deltaAngle;
            _hourDragDeltaDegrees += deltaAngle;
        }
        else
        {
            // Двигается минутная стрелка.

            _previewMinuteAngle += deltaAngle;
            _minuteDragDeltaDegrees += deltaAngle;

            // Минутная стрелка перемещает часовую пропорционально.
            // 360 градусов минутной = 30 градусов часовой.

            _previewHourAngle += deltaAngle / 12f;
        }

        return true;
    }


    public bool EndHandDrag(bool isHourHand, bool hasMoved)
    {
        if (!_isDragging || _draggedHourHand != isHourHand)
            return false;


        // Если стрелка не двигалась, возвращаем прежнее время.

        if (!hasMoved)
        {
            _isDragging = false;

            ApplyCommittedAngles();

            return false;
        }


        if (isHourHand)
        {
            // Игрок двигал часовую стрелку.

            float normalizedAngle = Repeat(_previewHourAngle, 360f);

            GetPreviewTime(out _currentHour, out _);

            // Минуты остаются неизменными.

            float normalAngle =
                (_currentHour % 12) * 30f +
                _currentMinute * 0.5f;

            // Сохраняем плавное положение стрелки.

            _hourHandOffset = DeltaAngle(
                normalAngle,
                normalizedAngle
            );
        }
        else
        {
            // Игрок двигал минутную стрелку.

            int movedMinutes = RoundToInt(
                _minuteDragDeltaDegrees / 6f
            );

            int totalMinutes =
                _dragStartMinute + movedMinutes;

            int hourCarry = FloorToInt(totalMinutes / 60f);

            _currentMinute = PositiveModulo(totalMinutes, 60);

            _currentHour = PositiveModulo(
                _dragStartHour + hourCarry,
                24
            );

            // Минутная стрелка фиксируется на минуте.

            _previewMinuteAngle = _currentMinute * 6f;

            // Часовая сохраняет плавное положение.

            _previewHourAngle = Repeat(
                _dragStartHourAngle + movedMinutes * 0.5f,
                360f
            );

            float normalAngle =
                (_currentHour % 12) * 30f +
                _currentMinute * 0.5f;

            _hourHandOffset = DeltaAngle(
                normalAngle,
                _previewHourAngle
            );
        }


        _isDragging = false;

        ApplyCommittedAngles();

        return true;
    }


    public bool CancelHandDrag(bool isHourHand)
    {
        if (!_isDragging || _draggedHourHand != isHourHand)
            return false;

        _isDragging = false;

        ApplyCommittedAngles();

        return true;
    }


    public void CancelCurrentDrag()
    {
        if (!_isDragging)
            return;

        _isDragging = false;

        ApplyCommittedAngles();
    }


    public void GetPreviewTime(out int hour, out int minute)
    {
        if (!_isDragging)
        {
            hour = _currentHour;
            minute = _currentMinute;
            return;
        }


        if (_draggedHourHand)
        {
            // Учитываем полный оборот часовой стрелки,
            // чтобы различать 02:00 и 14:00.

            float startUnwrapped =
                _dragStartHourAngle +
                (_dragStartHour >= 12 ? 360f : 0f);

            float unwrapped =
                startUnwrapped + _hourDragDeltaDegrees;

            hour = PositiveModulo(
                FloorToInt(unwrapped / 30f + 0.001f),
                24
            );

            // При движении часовой стрелки минуты не меняются.

            minute = _dragStartMinute;
        }
        else
        {
            // При движении минутной стрелки учитываем
            // переходы через 60 минут и через полночь.

            int totalMinutes =
                _dragStartHour * 60 +
                _dragStartMinute +
                RoundToInt(_minuteDragDeltaDegrees / 6f);

            hour = PositiveModulo(
                FloorToInt(totalMinutes / 60f),
                24
            );

            minute = PositiveModulo(totalMinutes, 60);
        }
    }


    public bool IsSolved(int targetHour, int targetMinute)
    {
        return _currentHour == targetHour &&
               _currentMinute == targetMinute;
    }


    private void ApplyCommittedAngles()
    {
        _previewMinuteAngle = _currentMinute * 6f;

        _previewHourAngle =
            (_currentHour % 12) * 30f +
            _currentMinute * 0.5f +
            _hourHandOffset;
    }


    private static int PositiveModulo(int value, int modulo)
    {
        return (value % modulo + modulo) % modulo;
    }


    private static int FloorToInt(float value)
    {
        return (int)Math.Floor(value);
    }


    private static int RoundToInt(float value)
    {
        return (int)Math.Round(value, MidpointRounding.ToEven);
    }


    private static float Repeat(float value, float length)
    {
        return value -
               (float)Math.Floor(value / length) * length;
    }


    private static float DeltaAngle(float current, float target)
    {
        float delta = Repeat(target - current, 360f);

        if (delta > 180f)
            delta -= 360f;

        return delta;
    }
}