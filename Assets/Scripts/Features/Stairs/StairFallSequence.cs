using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class StairFallSequence : MonoBehaviour
{
    [SerializeField] private TMP_Text screamText;      // 3D TextMeshPro за лестницей
    [SerializeField] private CanvasGroup fadeGroup;    // FadeOverlay
    [SerializeField] private float charsPerSecond = 25f;  // скорость печати крика
    [SerializeField] private float shakeAmount = 0.15f;
    [SerializeField] private float dialogueTime = 3f;
    [SerializeField] private float fadeOutTime = 1.5f;

    public UnityEvent onShowDialogue;
    public UnityEvent onFinished;

    private Vector3 textStartPos;
    private bool shaking;

    void Awake()
    {
        // прячем крик при старте игры
        Color c = screamText.color;
        c.a = 1f;
        screamText.color = c;
        screamText.maxVisibleCharacters = 0;
        textStartPos = screamText.transform.localPosition;
    }

    public void Play() { StartCoroutine(Routine()); }

    IEnumerator Routine()
    {
        // крик печатается и дрожит
        shaking = true;
        StartCoroutine(Shake());
        yield return TypeScream();

        // диалог поверх
        onShowDialogue.Invoke();
        yield return new WaitForSeconds(dialogueTime);

        // затемнение
        yield return FadeCanvas(fadeGroup, 0f, 1f, fadeOutTime);
        shaking = false;
        onFinished.Invoke();
    }

    IEnumerator TypeScream()
    {
        screamText.ForceMeshUpdate();
        int total = screamText.textInfo.characterCount;
        float shown = 0f;

        while (shown < total)
        {
            shown += charsPerSecond * Time.deltaTime;
            screamText.maxVisibleCharacters = Mathf.FloorToInt(shown);
            yield return null;
        }
        screamText.maxVisibleCharacters = int.MaxValue;
    }

    IEnumerator FadeCanvas(CanvasGroup g, float a, float b, float t)
    {
        float e = 0;
        while (e < t)
        {
            e += Time.deltaTime;
            g.alpha = Mathf.Lerp(a, b, e / t);
            yield return null;
        }
        g.alpha = b;
    }

    IEnumerator Shake()
    {
        while (shaking)
        {
            screamText.transform.localPosition = textStartPos + (Vector3)Random.insideUnitCircle * shakeAmount;
            yield return null;
        }
    }
}