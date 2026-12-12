using System.Collections;
using UnityEngine;

public class ArrowsUI : MonoBehaviour
{
    [SerializeField] private GameObject arrowsUI;
    [SerializeField] private GameObject arrowUP;
    [SerializeField] private GameObject arrowDOWN;
    [SerializeField] private GameObject arrowLEFT;
    [SerializeField] private GameObject arrowRIGHT;

    // ЗАТЕМНЕНИЕ СТРЕЛОК
    [SerializeField] private CanvasGroup arrowsCanvasGroup;
    [SerializeField] private float holdDuration = 1f;
    [SerializeField] private float fadeDuration = 0.5f;

    private Coroutine activeFadeCoroutine;

    public void TurnOnArrowsUI()
    {
        arrowsUI.SetActive(true);
        if (activeFadeCoroutine != null)
        {
            StopCoroutine(activeFadeCoroutine);
            activeFadeCoroutine = null;
        }
        arrowsCanvasGroup.alpha = 1f; // сразу делаем видимыми
    }

    public void TurnOffArrowsUI()
    {
        if (activeFadeCoroutine != null)
        {
            StopCoroutine(activeFadeCoroutine);
        }
        activeFadeCoroutine = StartCoroutine(FadeOutAndReset());
    }

    public void SpawnUpArrow()
    {
        Instantiate(arrowUP, arrowsUI.transform);
    }

    public void SpawnDownArrow()
    {
        Instantiate(arrowDOWN, arrowsUI.transform);
    }

    public void SpawnLeftArrow()
    {
        Instantiate(arrowLEFT, arrowsUI.transform);
    }

    public void SpawnRightArrow()
    {
        Instantiate(arrowRIGHT, arrowsUI.transform);
    }

    private IEnumerator FadeOutAndReset()
    {
        yield return new WaitForSeconds(holdDuration); // просто ждём, стрелки видны как есть

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            arrowsCanvasGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
            yield return null; // подождать один кадр и продолжить цикл
        }

        arrowsCanvasGroup.alpha = 1f; // возвращаем alpha в исходное состояние для следующего раза
        ResetMusicControls();
    }

    private void ResetMusicControls()
    {
        DeleteAllArrows();
        
        arrowsUI.SetActive(false);
    }

    private void DeleteAllArrows()
    {
        foreach (Transform child in arrowsUI.transform)
        {
            Destroy(child.gameObject);
        }
    }

    public void ForceFinishFade()
    {
        if (activeFadeCoroutine != null)
        {
            StopCoroutine(activeFadeCoroutine);
            activeFadeCoroutine = null;
            arrowsCanvasGroup.alpha = 1f;
            DeleteAllArrows();
            arrowsUI.SetActive(false);
        }   
    }
}
