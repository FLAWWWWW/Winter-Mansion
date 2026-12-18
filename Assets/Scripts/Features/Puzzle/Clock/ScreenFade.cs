using UnityEngine;
using System;
using System.Collections;

public class ScreenFade : Singleton<ScreenFade>
{
    [Header("Fade Settings")]
    [SerializeField] private CanvasGroup _fadeGroup;

    [SerializeField, Range(0f, 1f)]
    private float _darkness = 0.65f;

    [SerializeField]
    private float _fadeDuration = 0.6f;

    private Coroutine _fadeCoroutine;

    private void Awake()
    {
        base.Awake();

        if (Instance != this)
        {
            return;
        }

        if (_fadeGroup == null)
            _fadeGroup = GetComponent<CanvasGroup>();
        
        if (_fadeGroup == null)
        {
            Debug.LogError(
                "ScreenFade requires CanvasGroup!",
                this
            );

            return;
        }
        
        _fadeGroup.alpha = 0f;
        _fadeGroup.interactable = false;
        _fadeGroup.blocksRaycasts = false;
    }

    // Обычное затемнение до значения _darkness.
    // Сохраняем это поведение для существующих головоломок.

    public void FadeIn(Action onComplete = null)
    {
        FadeTo(_darkness, onComplete);
    }

    // Полное затемнение экрана до чёрного.
    // Используется при переходе к главному меню.

    public void FadeToBlack(Action onComplete = null)
    {
        if (_fadeGroup == null)
        {
            onComplete?.Invoke();
            return;
        }

        // FadeOverlay должен находиться выше MenuRoot
        // и остальных UI-элементов.
        transform.SetAsLastSibling();

        _fadeGroup.interactable = false;
        _fadeGroup.blocksRaycasts = true;

        FadeTo(1f, onComplete);
    }

    // Убирает затемнение полностью.

    public void FadeOut(Action onComplete = null)
    {
        FadeTo(0f, () =>
        {
            if (_fadeGroup != null)
            {
                _fadeGroup.interactable = false;
                _fadeGroup.blocksRaycasts = false;
            }
            onComplete?.Invoke();
        });
    }

    private void FadeTo(float target, Action onComplete)
    {
        if (_fadeGroup == null)
        {
            onComplete?.Invoke();
            return;
        }

        if (_fadeCoroutine != null)
        {
            StopCoroutine(_fadeCoroutine);
        }

        _fadeCoroutine = StartCoroutine(
            FadeRoutine(target, onComplete)
        );
    }

    private IEnumerator FadeRoutine(
        float target,
        Action onComplete)
    {
        float start = _fadeGroup.alpha;
        float elapsed = 0f;

        while (elapsed < _fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = _fadeDuration <= 0f
                ? 1f
                : Mathf.Clamp01(elapsed / _fadeDuration);

            _fadeGroup.alpha = Mathf.SmoothStep(
                start,
                target,
                t
            );

            yield return null;
        }

        _fadeGroup.alpha = target;

        _fadeCoroutine = null;

        onComplete?.Invoke();
    }
}