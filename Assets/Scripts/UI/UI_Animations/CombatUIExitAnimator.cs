using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CombatUIExitAnimator : MonoBehaviour
{
    [Header("Card Exit")]
    [SerializeField] private float cardExitDuration = 0.45f;
    [SerializeField] private float cardExitStagger = 0.07f;

    [Header("Combat UI Fade")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private float fadeDuration = 0.35f;

    private Coroutine exitCoroutine;

    // Отслеживаем все анимации карточек.
    private readonly List<Coroutine> cardExitCoroutines =
        new List<Coroutine>();

    private readonly List<CombatCardExitAnimator> activeCardAnimators =
        new List<CombatCardExitAnimator>();

    private void Awake()
    {
        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        if (canvasGroup == null)
        {
            Debug.LogError(
                "CombatUIExitAnimator: CanvasGroup is missing!",
                this
            );
        }
    }

    public void PlayExit(
        List<CombatCardView> cards,
        Action onComplete)
    {
        CancelExit();

        exitCoroutine = StartCoroutine(
            ExitRoutine(cards, onComplete)
        );
    }

    private IEnumerator ExitRoutine(
        List<CombatCardView> cards,
        Action onComplete)
    {
        if (canvasGroup != null)
        {
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        int validCards = 0;

        for (int i = 0; i < cards.Count; i++)
        {
            CombatCardView card = cards[i];

            if (card == null)
                continue;

            CombatCardExitAnimator cardAnimator =
                card.GetComponent<CombatCardExitAnimator>();

            if (cardAnimator == null)
                continue;

            // Запускаем и сохраняем корутину карточки.
            Coroutine cardCoroutine = StartCoroutine(
                cardAnimator.PlayExit(
                    validCards * cardExitStagger,
                    cardExitDuration
                )
            );

            cardExitCoroutines.Add(cardCoroutine);
            activeCardAnimators.Add(cardAnimator);

            validCards++;
        }

        // Рассчитываем длительность выхода всех карточек.
        float cardsDuration = validCards > 0
            ? cardExitDuration +
              (validCards - 1) * cardExitStagger
            : 0f;

        if (cardsDuration > 0f)
        {
            yield return new WaitForSecondsRealtime(
                cardsDuration
            );
        }

        // Все анимации карточек завершены.
        cardExitCoroutines.Clear();
        activeCardAnimators.Clear();

        // Плавно скрываем оставшуюся часть Combat UI.
        if (canvasGroup != null)
        {
            float startAlpha = canvasGroup.alpha;

            if (fadeDuration > 0f)
            {
                float elapsed = 0f;

                while (elapsed < fadeDuration)
                {
                    elapsed += Time.unscaledDeltaTime;

                    float t = Mathf.Clamp01(
                        elapsed / fadeDuration
                    );

                    float eased = Mathf.SmoothStep(
                        0f,
                        1f,
                        t
                    );

                    canvasGroup.alpha = Mathf.Lerp(
                        startAlpha,
                        0f,
                        eased
                    );

                    yield return null;
                }
            }

            canvasGroup.alpha = 0f;
        }

        exitCoroutine = null;

        onComplete?.Invoke();
    }

    public void CancelExit()
    {
        // Останавливаем основную корутину.
        if (exitCoroutine != null)
        {
            StopCoroutine(exitCoroutine);
            exitCoroutine = null;
        }

        // Останавливаем все анимации карточек.
        foreach (Coroutine routine in cardExitCoroutines)
        {
            if (routine != null)
                StopCoroutine(routine);
        }

        cardExitCoroutines.Clear();

        // Возвращаем карточки в исходное состояние.
        foreach (CombatCardExitAnimator animator in activeCardAnimators)
        {
            if (animator != null)
                animator.ResetExit();
        }

        activeCardAnimators.Clear();

        ResetVisuals();
    }

    public void ResetVisuals()
    {
        if (canvasGroup == null)
            return;

        canvasGroup.alpha = 1f;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;
    }
}