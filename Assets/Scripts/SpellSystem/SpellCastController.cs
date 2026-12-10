using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using System.Collections;

public class SpellCastController : MonoBehaviour
{
    [SerializeField] private SpellDB spellDB;
    [SerializeField] private SpellTargeting spellTargeting;
    [SerializeField] private ArrowsUI arrowsUI;

    // ---------- ЗВУКИ НОТ ----------

    [Header("Ноты (ID звука при нажатии стрелки)")]
    [SerializeField] private string noteUpId;
    [SerializeField] private string noteDownId;
    [SerializeField] private string noteLeftId;
    [SerializeField] private string noteRightId;

    // ---------- ВВОД ----------

    private InputActionMap action_map_main;
    private InputActionMap action_map_music;

    private InputAction up_key_action;
    private InputAction down_key_action;
    private InputAction left_key_action;
    private InputAction right_key_action;

    private InputAction start_play_action;

    private SpellInputBuffer spellInputBuffer;

    private Combatant myTurn;
    private SpellData pendingSpell;
    
    //Состояние курсора смотрим до выбора цели. Чтобы узнать какой курсор. Блпабала
    private CursorLockMode previousCursorLockState;

    private bool previousCursorVisible;
    //Проверяем тут , есть ли вообще курсор у нас для прицеливания.
    private bool cursorUnlockedForTargeting;
    
    [SerializeField] private float waitTime = 0.6f;
    private Coroutine recoverRoutine;

    // ---------- ДЛЯ ТУТОРИАЛА ----------

    /// <summary>Игрок нажал стрелку во время каста.</summary>
    public event System.Action<Direction> OnArrowInput;
    /// <summary>Заклинание реально применено (для целевых — после выбора цели).</summary>
    public event System.Action<SpellData> OnSpellCast;
    /// <summary>Комбинация распознана как заклинание (до выбора цели).</summary>
    public event System.Action<SpellData> OnSpellResolved;
    /// <summary>Каст не удался: неверная комбинация, таймаут или отмена выбора цели.</summary>
    public event System.Action OnSpellFailed;

    /// <summary>
    /// Если задано — сработать может только это заклинание,
    /// любая другая комбинация считается ошибкой (без дикой магии).
    /// </summary>
    public SpellData RequiredSpell { get; set; }

    public SpellDB SpellDatabase => spellDB;

    /// <summary>
    /// Тихо отменить ожидающий каст (выбор цели), не вызывая OnSpellFailed.
    /// Возвращает управление в Explore.
    /// </summary>
    public void CancelPendingCast()
    {
        if (pendingSpell == null) return;

        pendingSpell = null;
        spellTargeting.EndTargeting();
        RestoreCursorAfterTargeting();
    }

    void Awake()
    {
        spellInputBuffer = new SpellInputBuffer();
        spellInputBuffer.OnSequenceComplete += HandleSpellReady;
        spellInputBuffer.OnSequenceCancelled += HandleSequenceCancelled;

        spellTargeting.OnTargetConfirmed += (targetInfo) =>
        {
            RestoreCursorAfterTargeting();
            if (pendingSpell == null) return;
            SpellPoop.Cast(pendingSpell, GetComponent<EntityController>(), targetInfo);
            if (myTurn != null) myTurn.UseAction();
            SpellData cast = pendingSpell;
            pendingSpell = null;
            OnSpellCast?.Invoke(cast);
        };
        spellTargeting.OnTargetCancelled += () =>
        {
            RestoreCursorAfterTargeting();
            pendingSpell = null;
            OnSpellFailed?.Invoke();
        };

        var asset = Resources.Load<InputActionAsset>("InputSystem_Actions");

        action_map_music = asset.FindActionMap("Music");
        action_map_main = asset.FindActionMap("Main");

        // Music Keys
        up_key_action = action_map_music.FindAction("Up");
        down_key_action = action_map_music.FindAction("Down");
        left_key_action = action_map_music.FindAction("Left");
        right_key_action = action_map_music.FindAction("Right");

        start_play_action = action_map_main.FindAction("PlayMusic");
    }

    void Start()
    {
        CombatManager.Instance.OnTurnStarted += HandleTurnStarted;
        CombatManager.Instance.OnTurnEnded += HandleTurnEnded;
    }

    void OnDestroy()
    {
        if (CombatManager.Instance == null) return;
        CombatManager.Instance.OnTurnStarted -= HandleTurnStarted;
        CombatManager.Instance.OnTurnEnded -= HandleTurnEnded;
    }

    void Update()
    {
        if (CanCast())
        {
            EnableMusicControls();
            HandleMusicKeys();
        }

        if (InputModeController.Instance.Mode == InputMode.Music)
        {
            spellInputBuffer.Tick(Time.deltaTime);
        }
    }

    public void EnableMusicControls()
    {
        if (start_play_action.WasPressedThisFrame())
        {
            arrowsUI.ForceFinishFade();

            arrowsUI.TurnOnArrowsUI();
            InputModeController.Instance.SetMode(InputMode.Music);
        }
    }

    // ---------- СТРЕЛКИ + НОТЫ ----------

    private void HandleMusicKeys()
    {
        if (up_key_action.WasPressedThisFrame())
            HandleArrow(Direction.Up, arrowsUI.SpawnUpArrow);

        if (down_key_action.WasPressedThisFrame())
            HandleArrow(Direction.Down, arrowsUI.SpawnDownArrow);

        if (left_key_action.WasPressedThisFrame())
            HandleArrow(Direction.Left, arrowsUI.SpawnLeftArrow);

        if (right_key_action.WasPressedThisFrame())
            HandleArrow(Direction.Right, arrowsUI.SpawnRightArrow);
    }

    // Общая обработка стрелки: звук, картинка, событие, буфер.
    // Звук играет ДО AddInput, чтобы последняя нота прозвучала,
    // даже если эта стрелка завершает комбинацию.
    private void HandleArrow(Direction direction, System.Action spawnArrow)
    {
        PlayNote(direction);
        spawnArrow();
        OnArrowInput?.Invoke(direction);
        spellInputBuffer.AddInput(direction);
    }

    private void PlayNote(Direction direction)
    {
        if (AudioSystem.Instance == null) return;

        string id = direction switch
        {
            Direction.Up    => noteUpId,
            Direction.Down  => noteDownId,
            Direction.Left  => noteLeftId,
            Direction.Right => noteRightId,
            _ => null
        };

        if (!string.IsNullOrEmpty(id))
            AudioSystem.Instance.PlaySound(id);
    }

    // ---------- РЕЗУЛЬТАТ КОМБИНАЦИИ ----------
    private void ShowCursorForTargeting()
    {
        if (cursorUnlockedForTargeting)
            return;

        // Сохраняем предыдущее состояние.
        previousCursorLockState = Cursor.lockState;
        previousCursorVisible = Cursor.visible;

        cursorUnlockedForTargeting = true;

        // Показываем курсор.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }


    private void RestoreCursorAfterTargeting()
    {
        if (!cursorUnlockedForTargeting)
            return;

        // Возвращаем предыдущее состояние.
        Cursor.lockState = previousCursorLockState;
        Cursor.visible = previousCursorVisible;

        cursorUnlockedForTargeting = false;
    }
    private void HandleSpellReady(List<Direction> sequence)
    {
        arrowsUI.ForceFinishFade();

        List<Direction> spellSequence = new List<Direction>(sequence);

        SpellData result;

        if (RequiredSpell != null)
        {
            // Туториал: только нужное заклинание, без дикой магии.
            SpellData found = spellDB.FindSpell(spellSequence);
            result = found == RequiredSpell ? found : null;
        }
        else
        {
            result = SpellChecker.Resolve(spellSequence, spellDB);
        }

        if (myTurn != null && result == null) myTurn.UseAction();

        if (result != null)
        {
            Debug.Log("Cast spell: " + result.spellName);
            OnSpellResolved?.Invoke(result);

            if (result.scopeType == ScopeType.Self)
            {
                SpellPoop.Cast(result, GetComponent<EntityController>(), new TargetInfo());
                if (myTurn != null) myTurn.UseAction();
                OnSpellCast?.Invoke(result);

                WaitingTimeBeforeExplore();
            }
            else if (result.scopeType == ScopeType.SingleTarget
                  || result.scopeType == ScopeType.GroundPoint
                  || result.scopeType == ScopeType.Cone)
            {
                pendingSpell = result;
                ShowCursorForTargeting();
                spellTargeting.StartTargeting(result, GetComponent<EntityController>());
            }
        }
        else
        {
            WaitingTimeBeforeExplore();
            OnSpellFailed?.Invoke();
        }

        spellInputBuffer.Reset();

        arrowsUI.TurnOffArrowsUI();
    }

    private void HandleSequenceCancelled()
    {
        arrowsUI.ForceFinishFade();

        Debug.Log("Spell sequence cancelled due to timeout.");

        WaitingTimeBeforeExplore();

        spellInputBuffer.Reset();

        arrowsUI.TurnOffArrowsUI();

        OnSpellFailed?.Invoke();
    }

    // ---------- ДЛЯ БОЯ И НЕ БОЯ ----------

    private void HandleTurnStarted(Combatant c)
    {
        if (c.isPlayer) myTurn = c;
    }

    private void HandleTurnEnded(Combatant c)
    {
        if (!c.isPlayer) return;
        myTurn = null;
        if (InputModeController.Instance.Mode == InputMode.Music) HandleSequenceCancelled();
    }

    private bool CanCast()
    {
        if (!CombatManager.combatActive) return true;
        return myTurn != null && myTurn.hasAction;
    }

    // ---------- ПАУЗА ПОСЛЕ КАСТА ----------

    private void WaitingTimeBeforeExplore()
    {
        if (recoverRoutine != null) StopCoroutine(recoverRoutine);
        recoverRoutine = StartCoroutine(RecoverRoutine());
    }

    private IEnumerator RecoverRoutine()
    {
        InputModeController.Instance.SetMode(InputMode.Locked);   // пока ждём, ввод выключен
        yield return new WaitForSeconds(waitTime);

        if (!CombatManager.combatActive || myTurn != null)        // только если ход ещё мой
            InputModeController.Instance.SetMode(InputMode.Explore);

        recoverRoutine = null;
    }
}