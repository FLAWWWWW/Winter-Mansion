using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Переход Level_2: катсцена на лестнице (Stair) → игра (Main).
///
/// На старте включён только Stair, Main выключен.
/// Когда StairFallSequence закончил затемнение (onFinished),
/// выключаем Stair, включаем Main и плавно убираем чёрный экран.
///
/// ВАЖНО: скрипт должен висеть на объекте ВНЕ Stair и Main,
/// иначе при выключении Stair корутина оборвётся.
/// </summary>
public class StairToMainTransition : MonoBehaviour
{
    [Header("Roots")]
    [SerializeField] private GameObject stairRoot;     // объект Stair (катсцена)
    [SerializeField] private GameObject mainRoot;      // объект Main (сама игра)

    [Header("Cutscene")]
    [Tooltip("Катсцена; если указана — подписываемся на её onFinished автоматически.")]
    [SerializeField] private StairFallSequence sequence;

    [Header("Fade")]
    [Tooltip("Тот же CanvasGroup, который затемняет StairFallSequence (Canvas/FadeOverlay).")]
    [SerializeField] private CanvasGroup fadeGroup;
    [Tooltip("Сколько держать полностью чёрный экран после переключения.")]
    [SerializeField] private float holdBlackTime = 0.5f;
    [Tooltip("Длительность плавного появления игры.")]
    [SerializeField] private float fadeInTime = 1.5f;

    [Header("Debug")]
    [Tooltip("Пропустить катсцену и сразу начать с Main (для тестов).")]
    [SerializeField] private bool skipCutscene;

    [Header("Events")]
    [Tooltip("Main только что включён, экран ещё чёрный. Сюда — TutorialController.PrepareDarkness.")]
    public UnityEvent onMainActivated;

    [Tooltip("Main полностью показан (после плавного появления). Сюда — TutorialController.Begin.")]
    public UnityEvent onMainShown;

    private bool _switched;

    private void Awake()
    {
        if (stairRoot == null || mainRoot == null || fadeGroup == null)
        {
            Debug.LogError("StairToMainTransition: assign Stair Root, Main Root and Fade Group.", this);
            enabled = false;
            return;
        }

        // После рестарта (смерть или меню паузы) вступление на лестнице не повторяем.
        bool restarted = LevelRestartFlags.SkipIntro || DeathSequenceController.RestartedAfterDeath;
        LevelRestartFlags.SkipIntro = false;
        DeathSequenceController.RestartedAfterDeath = false;

        if (skipCutscene || restarted)
        {
            _switched = true;
            stairRoot.SetActive(false);
            mainRoot.SetActive(true);
            onMainActivated?.Invoke();
            InputModeController.Instance?.SetMode(InputMode.Explore);
            SetFade(0f);
            StartCoroutine(InvokeShownNextFrame());
            return;
        }

        // Старт: только катсцена.
        mainRoot.SetActive(false);
        stairRoot.SetActive(true);
        SetFade(0f);
    }

    private void OnEnable()
    {
        if (sequence != null)
            sequence.onFinished.AddListener(SwitchToMain);
    }

    private void OnDisable()
    {
        if (sequence != null)
            sequence.onFinished.RemoveListener(SwitchToMain);
    }

    /// <summary>Вызывается по окончании катсцены (экран уже чёрный).</summary>
    public void SwitchToMain()
    {
        if (_switched) return;
        _switched = true;

        StartCoroutine(SwitchRoutine());
    }

    private IEnumerator SwitchRoutine()
    {
        // На всякий случай — гарантируем полностью чёрный экран.
        SetFade(1f);
        fadeGroup.blocksRaycasts = true;

        stairRoot.SetActive(false);
        mainRoot.SetActive(true);
        onMainActivated?.Invoke();
        InputModeController.Instance?.SetMode(InputMode.Explore);

        // Даём системам Main отработать Awake/Start (камера, InputModeController, враги).
        yield return null;
        yield return null;

        if (holdBlackTime > 0f)
            yield return new WaitForSecondsRealtime(holdBlackTime);

        // Плавное появление.
        float elapsed = 0f;
        while (elapsed < fadeInTime)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / fadeInTime);
            fadeGroup.alpha = Mathf.SmoothStep(1f, 0f, t);
            yield return null;
        }

        SetFade(0f);

        onMainShown?.Invoke();
    }

    private IEnumerator InvokeShownNextFrame()
    {
        // ждём Start систем Main
        yield return null;
        onMainShown?.Invoke();
    }

    private void SetFade(float alpha)
    {
        fadeGroup.alpha = alpha;
        fadeGroup.interactable = false;
        fadeGroup.blocksRaycasts = alpha > 0.001f;
    }
}
