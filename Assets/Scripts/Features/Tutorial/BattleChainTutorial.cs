using UnityEngine;
using System.Collections.Generic;

public class BattleChainTutorial : MonoBehaviour
{
    [SerializeField] private SpellCastController _caster;
    [SerializeField] private TutorialController _openingTutorial;
    [SerializeField] private TutorialSubtitle _subtitle;
    [SerializeField] private TutorialComboHint _comboHint;
    [SerializeField] private SpellData _chainSpell;

    [SerializeField] private string[] _allowedActions = { "PlayMusic" };
    
    [TextArea(2, 4)] [SerializeField] private string _startText = "БОЙ НАЧАЛСЯ!\n" + "Чтобы вызвать цепную молнию, нажми F, " + "затем введи комбинацию стрелок.";
    [TextArea(2, 4)] [SerializeField] private string _targetText = "ОТЛИЧНО!\n" + "Наведи курсор на врага и нажми ЛКМ. ";
    [TextArea(2, 4)] [SerializeField] private string _retryText = "КОМБИНАЦИЯ НЕ ПОЛУЧИЛАСЬ.\n" + "Попробуй ещё раз.";
    [TextArea(2, 4)] [SerializeField] private string _nextTurnText = "Не успел? Попробуй вызвать цепную молнию в следующий ход.";
    [TextArea(2, 4)] [SerializeField] private string _successText = "ОТЛИЧНО! ЦЕПНАЯ МОЛНИЯ ВЫПУЩЕНА!";

    [SerializeField, Min(0f)] private float _retryDelay = 0.8f;
    [SerializeField, Min(0f)] private float _successTextDuration = 3f;
    
    private CombatManager _combatManager;
    private List<Direction> _sequence;
    private bool _combatStarted;
    private bool _playerTurnActive;
    private bool _tutorialCompleted;
    private bool _attemptActive;
    private bool _awaitingTarget;
    private int _progress;
    private float _retryTimer;
    private float _successTimer;
    
    private void Start()
    {
        if (!ValidateReferences())
        {
            enabled = false;
            return;
        }

        _sequence = _caster.SpellDatabase.GetSequence(_chainSpell);
        
        if (_sequence == null || _sequence.Count == 0)
        {
            Debug.LogError("[BattleChainTutorial] Chain spell is not registered in SpellDB.", this);
            enabled = false;
            return;
        }
        
        _caster.OnArrowInput += HandleArrowInput;
        _caster.OnSpellResolved += HandleSpellResolved;
        _caster.OnSpellCast += HandleSpellCast;
        _caster.OnSpellFailed += HandleSpellFailed;
        _combatManager = CombatManager.Instance;
        
        if (_combatManager == null)
        {
            Debug.LogError("[BattleChainTutorial] CombatManager was not found.", this);
            enabled = false;
            return;
        }
        
        _combatManager.OnCombatStarted += HandleCombatStarted;
        _combatManager.OnTurnStarted += HandleTurnStarted;
        _combatManager.OnTurnEnded += HandleTurnEnded;
        _combatManager.OnCombatEnded += HandleCombatEnded;
        

        if (CombatManager.combatActive)
        {
            HandleCombatStarted(null);
            if (CombatManager.currentCombatant != null)
            {
                HandleTurnStarted(CombatManager.currentCombatant);
            }
        }


        Debug.Log("[BattleChainTutorial] Initialized. Spell: " + _chainSpell.spellName, this);
        Debug.Log("[BattleChainTutorial] Combo: " + string.Join(" → ", _sequence), this);
    }


    private bool ValidateReferences()
    {
        if (_caster == null)
        {
            Debug.LogError("BattleChainTutorial: Caster is missing.", this);
            return false;
        }


        if (_subtitle == null)
        {
            Debug.LogError("BattleChainTutorial: Subtitle is missing.", this);
            return false;
        }


        if (_comboHint == null)
        {
            Debug.LogError("BattleChainTutorial: Combo Hint is missing.", this);
            return false;
        }


        if (_chainSpell == null)
        {
            Debug.LogError("BattleChainTutorial: Chain Spell is missing.", this);
            return false;
        }


        return true;
    }
    
    private void Update()
    {

        if (_successTimer > 0f)
        {
            _successTimer -= Time.unscaledDeltaTime;

            if (_successTimer <= 0f)
            {
                _subtitle.Hide();
            }
        }


        if (!_combatStarted || _tutorialCompleted)
            return;


        if (_retryTimer > 0f)
        {
            _retryTimer -= Time.unscaledDeltaTime;
            return;
        }


        if (!_playerTurnActive || _attemptActive)
            return;


        if (_openingTutorial != null && !_openingTutorial.IsCompleted)
        {
            return;
        }


        TryBeginAttempt();
    }

    private void HandleCombatStarted(
        IReadOnlyList<Combatant> order)
    {
        if (_tutorialCompleted)
            return;


        _combatStarted = true;

        Debug.Log("[BattleChainTutorial] Combat started. Waiting for player's turn.");
    }


    private void HandleTurnStarted(Combatant combatant)
    {
        if (combatant == null)
            return;


        _playerTurnActive = combatant.isPlayer;


        if (_playerTurnActive)
        {
            Debug.Log("[BattleChainTutorial] Player turn. Tutorial can begin.");
        }
    }


    private void HandleTurnEnded(Combatant combatant)
    {
        if (combatant == null || !combatant.isPlayer)
            return;


        _playerTurnActive = false;

        if (_attemptActive)
        {
            EndAttempt(_nextTurnText, false);
        }
    }


    private void HandleCombatEnded()
    {
        _combatStarted = false;

        _playerTurnActive = false;


        if (_attemptActive)
        {
            CleanupAttempt();
        }


        _comboHint.Hide();

        _subtitle.Hide();
    }


    private void TryBeginAttempt()
    {
        if (_attemptActive || _tutorialCompleted)
            return;


        Combatant current = CombatManager.currentCombatant;

        if (current == null ||
            !current.isPlayer ||
            !current.hasAction)
        {
            return;
        }


        _attemptActive = true;

        _awaitingTarget = false;

        _progress = 0;
        

        InputModeController.Instance?.SetRestriction(
            _allowedActions
        );


        _caster.RequiredSpell = _chainSpell;


        _comboHint.Show(_sequence);

        _subtitle.Show(_startText);


        Debug.Log("[BattleChainTutorial] Chain spell attempt started.", this);
    }


    private void HandleArrowInput(Direction direction)
    {
        if (!_attemptActive || _awaitingTarget)
            return;


        if (_progress >= _sequence.Count)
            return;


        if (_sequence[_progress] == direction)
        {
            _progress++;

            _comboHint.SetProgress(_progress);


            Debug.Log($"[BattleChainTutorial] Arrow {_progress}/{_sequence.Count}: {direction}");
        }
    }

    private void HandleSpellResolved(SpellData spell)
    {
        if (!_attemptActive || spell != _chainSpell)
            return;

        _awaitingTarget = true;

        _comboHint.SetProgress(_sequence.Count);

        _subtitle.Show(_targetText);


        Debug.Log("[BattleChainTutorial] Correct combo. Waiting for target selection.");
    }

    private void HandleSpellCast(SpellData spell)
    {
        if (!_attemptActive || spell != _chainSpell)
            return;


        _tutorialCompleted = true;

        _attemptActive = false;

        _awaitingTarget = false;


        _caster.RequiredSpell = null;

        InputModeController.Instance?.ClearRestriction();


        _comboHint.SetProgress(_sequence.Count);

        _comboHint.Hide();


        _subtitle.Show(_successText);

        _successTimer = _successTextDuration;


        Debug.Log("[BattleChainTutorial] Tutorial completed successfully!");
    }

    private void HandleSpellFailed()
    {
        if (!_attemptActive)
            return;


        EndAttempt(
            _retryText,
            true
        );
    }


    private void EndAttempt(string message, bool flashWrong)
    {
        if (!_attemptActive)
            return;


        _attemptActive = false;

        _awaitingTarget = false;


        _caster.RequiredSpell = null;

        InputModeController.Instance?.ClearRestriction();


        if (flashWrong)
        {
            _comboHint.FlashWrong();
        }
        else
        {
            _comboHint.Hide();
        }


        _subtitle.Show(message);

        _retryTimer = _retryDelay;


        Debug.Log("[BattleChainTutorial] Attempt ended. Waiting for retry.", this);
    }


    private void CleanupAttempt()
    {
        _attemptActive = false;

        _awaitingTarget = false;

        _caster.RequiredSpell = null;

        InputModeController.Instance?.ClearRestriction();
    }


    private void OnDestroy()
    {
        if (_caster != null)
        {
            _caster.OnArrowInput -= HandleArrowInput;

            _caster.OnSpellResolved -= HandleSpellResolved;

            _caster.OnSpellCast -= HandleSpellCast;

            _caster.OnSpellFailed -= HandleSpellFailed;
        }


        if (_combatManager != null)
        {
            _combatManager.OnCombatStarted -= HandleCombatStarted;

            _combatManager.OnTurnStarted -= HandleTurnStarted;

            _combatManager.OnTurnEnded -= HandleTurnEnded;

            _combatManager.OnCombatEnded -= HandleCombatEnded;
        }


        if (_attemptActive)
        {
            CleanupAttempt();
        }
    }
}
