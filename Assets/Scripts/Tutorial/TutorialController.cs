using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Туториал после падения с лестницы (Level_2 / Main).
///
/// 1. Свет выключен, все кнопки заблокированы, кроме нужных для каста (F + стрелки).
/// 2. Для каждого шага: текст снизу → над головой игрока появляется комбинация.
/// 3. Игрок вводит комбинацию. Ошибся или не успел — стрелки мигают красным, пробует снова.
/// 4. После последнего шага ограничения снимаются.
///
/// По умолчанию шаги: Heal (лечение после падения) → Light (включает свет).
/// </summary>
public class TutorialController : MonoBehaviour
{
    [System.Serializable]
    public class TutorialStep
    {
        [Tooltip("Заклинание, которому учим. Комбинация берётся из SpellDB.")]
        public SpellData spell;

        [TextArea(2, 5)]
        public string hintText;

        [TextArea(1, 3)]
        [Tooltip("Текст после ошибки. Пусто — общий Retry Text.")]
        public string retryText;

        [Tooltip("После успешного каста плавно включить свет.")]
        public bool turnOnLights;

        [Tooltip("Засчитать шаг сразу после правильной комбинации, " +
                 "не дожидаясь выбора цели мышью (для Light и других целевых заклинаний).")]
        public bool completeOnCombo = true;

        public UnityEvent onCompleted;
    }
    

    [Header("References")]
    [Tooltip("SpellCastController игрока в Main.")]
    [SerializeField] private SpellCastController _caster;
    [SerializeField] private TutorialSubtitle _subtitle;
    [SerializeField] private TutorialComboHint _comboHint;
    [SerializeField] private TutorialLights _lights;


    [Header("Steps")]
    [SerializeField] private TutorialStep[] _steps;


    [Header("Input")]
    [Tooltip("Действия карты Main, которые остаются доступны во время туториала. " +
             "Стрелки каста (карта Music) и выбор цели (Target) работают всегда.")]
    [SerializeField] private string[] _allowedActions = { "PlayMusic" };


    [Header("Texts")]
    [TextArea(1, 3)]
    [SerializeField] private string _retryText = "Не получилось. Попробуй ещё раз.";
    [TextArea(1, 3)]
    [SerializeField] private string _finishText = "Теперь ты можешь двигаться.";
    [SerializeField, Min(0f)] private float _finishTextTime = 3f;


    [Header("Timing")]
    [SerializeField] private bool _beginOnStart = false;
    [SerializeField, Min(0f)] private float _delayBeforeStart = 0.5f;
    [SerializeField, Min(0f)] private float _delayAfterSuccess = 1f;
    [SerializeField, Min(0f)] private float _delayAfterFail = 1f;


    [Header("Fall")]
    [Tooltip("Урон от падения перед шагом лечения (0 — не трогать здоровье).")]
    [SerializeField, Min(0)] private int _fallDamage = 0;


    [Header("Events")]
    public UnityEvent onTutorialFinished;
    
    private enum CastResult { None, Success, Fail }

    private CastResult _result;
    private List<Direction> _currentSequence;
    private SpellData _currentSpell;
    private TutorialStep _currentStep;
    private int _progress;
    private bool _madeMistake;
    private bool _running;

    private bool _completed;
    private bool _skipped;   // пройден до рестарта уровня — не запускаем

    public bool IsRunning => _running;
    public bool IsCompleted => _completed;
    
    /// <summary>
    /// Погасить свет (вызывать, пока экран чёрный —
    /// StairToMainTransition.onMainActivated). Begin вызывает это сам на всякий случай.
    /// </summary>
    public void PrepareDarkness()
    {
        if (_skipped || _completed) return;

        _lights?.TurnOffInstant();
    }

    private void Awake()
    {
        // Уровень перезапущен после прохождения туториала — свет горит, обучения нет.
        if (LevelRestartFlags.SkipTutorial)
        {
            LevelRestartFlags.SkipTutorial = false;
            _skipped = true;
            _completed = true;
        }
    }

    private void Start()
    {
        if (_beginOnStart)
            Begin();
    }

    private void OnEnable()
    {
        if (_caster == null) return;

        _caster.OnArrowInput += HandleArrow;
        _caster.OnSpellResolved += HandleSpellResolved;
        _caster.OnSpellCast += HandleSpellCast;
        _caster.OnSpellFailed += HandleSpellFailed;
    }

    private void OnDisable()
    {
        if (_caster == null) return;

        _caster.OnArrowInput -= HandleArrow;
        _caster.OnSpellResolved -= HandleSpellResolved;
        _caster.OnSpellCast -= HandleSpellCast;
        _caster.OnSpellFailed -= HandleSpellFailed;
    }


    /// <summary>Запуск туториала (например, из StairToMainTransition.onMainShown).</summary>
    public void Begin()
    {
        if (_running || _skipped) return;

        if (_caster == null || _subtitle == null || _comboHint == null)
        {
            Debug.LogError("Tutorial: assign Caster, Subtitle and Combo Hint.", this);
            return;
        }

        PrepareDarkness();

        StartCoroutine(RunTutorial());
    }


    // =========================================
    // FLOW
    // =========================================

    private IEnumerator RunTutorial()
    {
        _running = true;

        // Блокируем всё, кроме нужного.
        InputModeController input = InputModeController.Instance;

        if (input != null)
        {
            input.SetMode(InputMode.Explore);
            input.SetRestriction(_allowedActions);
        }
        Debug.Log(
            "[Tutorial] Input mode: Explore. Allowed actions: " +
            string.Join(", ", _allowedActions),
            this
        );

        ApplyFallDamage();

        yield return new WaitForSeconds(_delayBeforeStart);

        foreach (TutorialStep step in _steps)
            yield return RunStep(step);

        // Финал.
        _caster.RequiredSpell = null;
        InputModeController.Instance?.ClearRestriction();

        // Страховка: туториал закончился — свет должен гореть.
        _lights?.FadeOn();

        // Гарантированно возвращаем управление (вне боя).
        if (!CombatManager.combatActive && InputModeController.Instance != null)
            InputModeController.Instance.SetMode(InputMode.Explore);

        if (!string.IsNullOrEmpty(_finishText))
        {
            _subtitle.Show(_finishText);
            yield return new WaitForSeconds(_finishTextTime);
            _subtitle.Hide();
        }

        _running = false;
        _completed = true;
        onTutorialFinished?.Invoke();
    }


    /// <summary>
    /// Начать туториал заново (кнопка Restart в меню паузы, пока туториал идёт).
    /// </summary>
    public void RestartTutorial()
    {
        if (!_running) return;

        StopAllCoroutines();

        _caster.CancelPendingCast();
        _caster.RequiredSpell = null;

        _comboHint.Hide();
        _subtitle.Hide();

        _currentSequence = null;
        _currentSpell = null;
        _currentStep = null;
        _result = CastResult.None;
        _running = false;

        // Если свет уже включили на прошлой попытке — снова темно.
        _lights?.TurnOffInstant();

        Begin();
    }


    private IEnumerator RunStep(TutorialStep step)
    {
        if (step.spell == null)
            yield break;

        List<Direction> sequence = _caster.SpellDatabase != null
            ? _caster.SpellDatabase.GetSequence(step.spell)
            : null;

        if (sequence == null || sequence.Count == 0)
        {
            Debug.LogError($"Tutorial: spell '{step.spell.name}' is not in SpellDB.", this);
            yield break;
        }

        _currentSpell = step.spell;
        _currentStep = step;
        _currentSequence = sequence;

        Debug.Log($"[Tutorial] Step '{step.spell.name}': press F, then {string.Join(" ", sequence)}", this);
        _caster.RequiredSpell = step.spell;

        _subtitle.Show(step.hintText);
        _comboHint.Show(sequence);

        // Повторяем, пока не получится.
        while (true)
        {
            ResetAttempt();

            yield return new WaitUntil(() => _result != CastResult.None);

            if (_result == CastResult.Success)
                break;

            Debug.Log($"[Tutorial] '{step.spell.name}' failed, retry.", this);

            // Ошибка или не успел.
            _comboHint.FlashWrong();
            _subtitle.Show(string.IsNullOrEmpty(step.retryText) ? _retryText : step.retryText);

            yield return new WaitForSeconds(_delayAfterFail);

            _subtitle.Show(step.hintText);
        }

        // Шаг засчитан по комбинации — выбор цели больше не нужен,
        // иначе игрок застрянет в режиме Targeting без движения.
        if (step.completeOnCombo)
            _caster.CancelPendingCast();

        // Успех.
        Debug.Log($"[Tutorial] '{step.spell.name}' done. Turn on lights: {step.turnOnLights}", this);
        _comboHint.SetProgress(sequence.Count);
        _caster.RequiredSpell = null;
        _currentSequence = null;
        _currentSpell = null;
        _currentStep = null;

        yield return new WaitForSeconds(_delayAfterSuccess);

        _comboHint.Hide();
        _subtitle.Hide();

        if (step.turnOnLights)
            _lights?.FadeOn();

        step.onCompleted?.Invoke();

        yield return new WaitForSeconds(_delayAfterSuccess);
    }


    private void ResetAttempt()
    {
        _result = CastResult.None;
        _progress = 0;
        _madeMistake = false;
    }


    private void ApplyFallDamage()
    {
        if (_fallDamage <= 0) return;

        EntityController player = _caster.GetComponent<EntityController>();
        if (player == null) return;

        // Не убиваем игрока в туториале.
        int damage = Mathf.Min(_fallDamage, player.GetHealth() - 1);
        if (damage > 0)
            player.TakeDamage(damage);
    }


    // =========================================
    // CAST EVENTS
    // =========================================

    private void HandleArrow(Direction direction)
    {
        if (_currentSequence == null || _result != CastResult.None || _madeMistake)
            return;

        if (_progress < _currentSequence.Count && _currentSequence[_progress] == direction)
        {
            _progress++;
            _comboHint.SetProgress(_progress);
        }
        else
        {
            // Дальше подсвечивать нечего — ждём, пока буфер закончит ввод
            // (OnSpellFailed придёт после третьей стрелки).
            _madeMistake = true;
        }
    }

    private void HandleSpellResolved(SpellData spell)
    {
        if (_currentSpell == null || _result != CastResult.None)
            return;

        if (spell == _currentSpell && _currentStep != null && _currentStep.completeOnCombo)
            _result = CastResult.Success;
    }

    private void HandleSpellCast(SpellData spell)
    {
        if (_currentSpell == null || _result != CastResult.None)
            return;

        _result = spell == _currentSpell ? CastResult.Success : CastResult.Fail;
    }

    private void HandleSpellFailed()
    {
        if (_currentSpell == null || _result != CastResult.None)
            return;

        _result = CastResult.Fail;
    }


    private void OnDestroy()
    {
        // Если сцену выгрузили посреди туториала — не оставляем ограничений.
        if (_running)
            InputModeController.Instance?.ClearRestriction();
    }
}
