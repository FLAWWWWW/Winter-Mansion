using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Плавный текст подсказки внизу экрана (Screen Space Canvas).
/// </summary>
public class TutorialSubtitle : MonoBehaviour
{
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private TMP_Text _text;
    [SerializeField, Min(0f)] private float _fadeDuration = 0.5f;

    private Coroutine _routine;

    private void Awake()
    {
        if (_group == null)
            _group = GetComponent<CanvasGroup>();

        _group.alpha = 0f;
        _group.interactable = false;
        _group.blocksRaycasts = false;
    }

    /// <summary>Показать текст. Если уже что-то показано — плавно сменить.</summary>
    public void Show(string message)
    {
        Restart(ShowRoutine(message));
    }

    public void Hide()
    {
        Restart(FadeTo(0f));
    }

    private void Restart(IEnumerator routine)
    {
        if (_routine != null)
            StopCoroutine(_routine);

        _routine = StartCoroutine(routine);
    }

    private IEnumerator ShowRoutine(string message)
    {
        if (_group.alpha > 0.01f)
            yield return FadeTo(0f);

        _text.text = message;

        yield return FadeTo(1f);
    }

    private IEnumerator FadeTo(float target)
    {
        float start = _group.alpha;
        float elapsed = 0f;

        while (elapsed < _fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            _group.alpha = Mathf.SmoothStep(start, target, Mathf.Clamp01(elapsed / _fadeDuration));
            yield return null;
        }

        _group.alpha = target;
    }
}
