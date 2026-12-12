
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class GameOverScreen : MonoBehaviour
{
    //UI chortov
    [SerializeField] private GameObject _root;
    [SerializeField] private CanvasGroup _mainGroup;
    [SerializeField] private CanvasGroup _buttonsGroup;
    [SerializeField] private RectTransform _buttonsRect;

    //Animation fedor animation
    [SerializeField, Min(0f)] private float _buttonsDelay = 1f;
    [SerializeField, Min(0f)] private float _fadeDuration = 0.5f;
    [SerializeField, Min(0f)] private float _slideDistance = 40f;

    private Vector2 _finalPosition;
    private Vector3 _finalScale;


    public void Initialize()
    {
        if (_root == null)
        {
            Debug.LogError("GameOverScreen: Root is missing.");
            return;
        }

        if (_mainGroup == null)
            _mainGroup = _root.GetComponent<CanvasGroup>();

        if (_buttonsGroup == null)
        {
            Transform buttons = _root.transform.Find("Buttons");

            if (buttons != null)
                _buttonsGroup = buttons.GetComponent<CanvasGroup>();
        }

        if (_buttonsRect == null && _buttonsGroup != null)
            _buttonsRect = _buttonsGroup.GetComponent<RectTransform>();

        if (_buttonsRect != null)
        {
            _finalPosition = _buttonsRect.anchoredPosition;
            _finalScale = _buttonsRect.localScale;
        }

        ResetScreen();
    }


    public IEnumerator Show()
    {
        if (_root == null || _mainGroup == null)
        {
            Debug.LogError("GameOverScreen: References are missing.");
            yield break;
        }

        _root.SetActive(true);
        _root.transform.SetAsLastSibling();

        _mainGroup.alpha = 0f;
        _mainGroup.interactable = false;
        _mainGroup.blocksRaycasts = false;

        if (_buttonsGroup != null)
        {
            _buttonsGroup.alpha = 0f;
            _buttonsGroup.interactable = false;
            _buttonsGroup.blocksRaycasts = false;
        }

        // Появляется GAME OVER.
        yield return FadeGroup(
            _mainGroup,
            1f,
            _fadeDuration
        );

        // Пауза перед появлением кнопок.
        yield return new WaitForSecondsRealtime(_buttonsDelay);

        // Кнопки появляются снизу.
        if (_buttonsGroup != null)
        {
            yield return FadeButtonsIn();

            _buttonsGroup.interactable = true;
            _buttonsGroup.blocksRaycasts = true;
        }

        _mainGroup.interactable = true;
        _mainGroup.blocksRaycasts = true;

        // Выбираем первую кнопку.
        if (EventSystem.current != null)
        {
            Button firstButton = _buttonsGroup != null
                ? _buttonsGroup.GetComponentInChildren<Button>(true)
                : null;

            MenuBracketButton.UseNavigationMode();

            EventSystem.current.SetSelectedGameObject(
                firstButton != null ? firstButton.gameObject : null
            );
        }
    }


    public void SetButtonsInteractable(bool value)
    {
        if (_buttonsGroup == null)
            return;

        _buttonsGroup.interactable = value;
        _buttonsGroup.blocksRaycasts = value;
    }


    public void ResetScreen()
    {
        if (_root == null)
            return;

        _root.SetActive(false);

        if (_mainGroup != null)
        {
            _mainGroup.alpha = 0f;
            _mainGroup.interactable = false;
            _mainGroup.blocksRaycasts = false;
        }

        if (_buttonsGroup != null)
        {
            _buttonsGroup.alpha = 0f;
            _buttonsGroup.interactable = false;
            _buttonsGroup.blocksRaycasts = false;
        }

        if (_buttonsRect != null)
        {
            _buttonsRect.anchoredPosition =
                _finalPosition + Vector2.down * _slideDistance;

            _buttonsRect.localScale = _finalScale * 0.97f;
        }
    }


    private IEnumerator FadeGroup(
        CanvasGroup group,
        float targetAlpha,
        float duration)
    {
        if (group == null)
            yield break;

        float startAlpha = group.alpha;
        float elapsed = 0f;

        if (duration <= 0f)
        {
            group.alpha = targetAlpha;
            yield break;
        }

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            group.alpha = Mathf.SmoothStep(
                startAlpha,
                targetAlpha,
                t
            );

            yield return null;
        }

        group.alpha = targetAlpha;
    }


    private IEnumerator FadeButtonsIn()
    {
        if (_buttonsGroup == null)
            yield break;

        float elapsed = 0f;

        Vector2 startPosition = _buttonsRect != null
            ? _buttonsRect.anchoredPosition
            : Vector2.zero;

        Vector3 startScale = _finalScale * 0.97f;

        if (_fadeDuration <= 0f)
        {
            _buttonsGroup.alpha = 1f;

            if (_buttonsRect != null)
            {
                _buttonsRect.anchoredPosition = _finalPosition;
                _buttonsRect.localScale = _finalScale;
            }

            yield break;
        }

        while (elapsed < _fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / _fadeDuration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);

            _buttonsGroup.alpha = eased;

            if (_buttonsRect != null)
            {
                _buttonsRect.anchoredPosition = Vector2.Lerp(
                    startPosition,
                    _finalPosition,
                    eased
                );

                _buttonsRect.localScale = Vector3.Lerp(
                    startScale,
                    _finalScale,
                    eased
                );
            }

            yield return null;
        }

        _buttonsGroup.alpha = 1f;

        if (_buttonsRect != null)
        {
            _buttonsRect.anchoredPosition = _finalPosition;
            _buttonsRect.localScale = _finalScale;
        }
    }
}
