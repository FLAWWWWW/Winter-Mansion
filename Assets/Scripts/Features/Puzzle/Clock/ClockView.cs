using TMPro;
using UnityEngine;

public class ClockView : MonoBehaviour
{
    [Header("Clock Hands")]

    [SerializeField] private RectTransform _hourHand;
    [SerializeField] private RectTransform _minuteHand;


    [Header("Text")]

    [SerializeField] private TMP_Text _timeText;
    [SerializeField] private TMP_Text _hintText;

    [SerializeField] private string _hintMessage =
        "Выставь правильное время";

    [SerializeField] private string _solvedMessage =
        "Верно! Механизм щёлкнул...";

    [SerializeField] private Color _solvedColor =
        new Color(0.55f, 1f, 0.6f, 1f);


    public void Initialize(GameObject clockPanel)
    {
        if (_hourHand == null)
            Debug.LogError("ClockView: Hour Hand is missing.", this);

        if (_minuteHand == null)
            Debug.LogError("ClockView: Minute Hand is missing.", this);

        if (_timeText == null)
            Debug.LogWarning("ClockView: Time Text is missing.", this);

        WarnIfTextOutsidePanel(_timeText, "Time Text", clockPanel);
        WarnIfTextOutsidePanel(_hintText, "Hint Text", clockPanel);
    }


    public void SetInitialHint()
    {
        if (_hintText != null)
            _hintText.text = _hintMessage;
    }


    public void SetHandAngles(float hourAngle, float minuteAngle)
    {
        if (_hourHand != null)
        {
            float angle = Mathf.Repeat(hourAngle, 360f);

            _hourHand.localRotation =
                Quaternion.Euler(0f, 0f, -angle);
        }

        if (_minuteHand != null)
        {
            float angle = Mathf.Repeat(minuteAngle, 360f);

            _minuteHand.localRotation =
                Quaternion.Euler(0f, 0f, -angle);
        }
    }


    public void SetTime(int hour, int minute)
    {
        if (_timeText == null)
            return;

        _timeText.text = $"{hour:00}:{minute:00}";
    }


    public void ShowSolvedFeedback(int hour, int minute)
    {
        if (_timeText != null)
        {
            SetTime(hour, minute);
            _timeText.color = _solvedColor;
        }

        if (_hintText != null && _hintText != _timeText)
        {
            _hintText.text = _solvedMessage;
            _hintText.color = _solvedColor;
        }
        else if (_timeText != null)
        {
            _timeText.text =
                $"{hour:00}:{minute:00}" +
                System.Environment.NewLine +
                _solvedMessage;
        }
    }


    private void WarnIfTextOutsidePanel(
        TMP_Text text,
        string fieldName,
        GameObject clockPanel)
    {
        if (text == null || clockPanel == null)
            return;

        if (!text.transform.IsChildOf(clockPanel.transform))
        {
            Debug.LogWarning(
                $"ClockView: '{fieldName}' is not inside ClockPanel.",
                text
            );
        }
    }
}