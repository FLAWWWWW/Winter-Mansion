using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class CombatCardExitAnimator : MonoBehaviour
{
    [SerializeField] private float exitDistance = 90f;
    [SerializeField] private float exitScale = 0.92f;

    private RectTransform rect;
    private CanvasGroup group;

    // Сохраняем исходное состояние карточки.
    private Vector2 cachedPosition;
    private Vector3 cachedScale;
    private float cachedAlpha;

    private bool hasCachedStartValues;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        group = GetComponent<CanvasGroup>();

        if (group == null)
            group = gameObject.AddComponent<CanvasGroup>();
    }

    public IEnumerator PlayExit(float delay, float duration)
    {
        if (delay > 0f)
            yield return new WaitForSecondsRealtime(delay);

        if (rect == null || group == null)
            yield break;

        // Запоминаем состояние перед анимацией.
        cachedPosition = rect.anchoredPosition;
        cachedScale = rect.localScale;
        cachedAlpha = group.alpha;

        hasCachedStartValues = true;

        Vector2 targetPosition =
            cachedPosition + Vector2.up * exitDistance;

        Vector3 targetScale =
            cachedScale * exitScale;

        if (duration <= 0f)
        {
            rect.anchoredPosition = targetPosition;
            rect.localScale = targetScale;
            group.alpha = 0f;

            yield break;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            float eased = t * t;

            rect.anchoredPosition = Vector2.Lerp(
                cachedPosition,
                targetPosition,
                eased
            );

            rect.localScale = Vector3.Lerp(
                cachedScale,
                targetScale,
                eased
            );

            group.alpha = Mathf.Lerp(
                cachedAlpha,
                0f,
                t
            );

            yield return null;
        }

        rect.anchoredPosition = targetPosition;
        rect.localScale = targetScale;
        group.alpha = 0f;
    }

    // Возвращает карточку в состояние до начала выхода.
    public void ResetExit()
    {
        if (!hasCachedStartValues)
            return;

        if (rect == null)
            rect = GetComponent<RectTransform>();

        if (group == null)
            group = GetComponent<CanvasGroup>();

        if (rect == null || group == null)
            return;

        rect.anchoredPosition = cachedPosition;
        rect.localScale = cachedScale;
        group.alpha = cachedAlpha;

        hasCachedStartValues = false;
    }
}