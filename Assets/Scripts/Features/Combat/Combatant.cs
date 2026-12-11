using UnityEngine;

public class Combatant : MonoBehaviour
{
    private IHealth _health;
    private IStats _stats;

    private StatusHolder _status;

    public bool IsStunned => _status != null && _status.Has(StatusFlags.SkipTurn);
    public bool CanMove  => hasMovement && (_status == null || !_status.Has(StatusFlags.CannotMove));
    public bool CanCast  => hasAction   && (_status == null || !_status.Has(StatusFlags.CannotCast));

    public int initiative;
    public bool hasAction;
    public bool hasMovement;
    public float remainingMovement;
    public bool isAlive;
    public bool isPlayer;
    public const float MovementPerTurn = 10.0f;

    public event System.Action useActionEvent;
    public event System.Action useMovementEvent;
    public event System.Action<Combatant> onDiedEvent;

    public void Initialize(IHealth health, IStats stats, GameObject entityPrefab, bool playerControlled)
    {
        _health = health;
        _stats = stats;
        _status = GetComponent<StatusHolder>();
        isPlayer = playerControlled;
        isAlive = true;
        ResetTurn();
    }

    public void TickTurnStart() => _status?.TickTurnStart();
    public void TickTurnEnd()   => _status?.TickTurnEnd();

    public void ResetTurn()
    {
        hasAction = true;
        hasMovement = true;
        remainingMovement = MovementPerTurn;
    }

    public void CheckDeath()
    {
        if (!isAlive || _health.GetHealth() > 0) return;
        isAlive = false;
        onDiedEvent?.Invoke(this);
    }

    public void UseAction()
    {
        hasAction = false;
        useActionEvent?.Invoke();
    }

    public void UseMovement(float distance)
    {
        remainingMovement = Mathf.Max(0, remainingMovement - distance);

        hasMovement = remainingMovement > 0.001f;

        useMovementEvent?.Invoke();
    }

    public int GetDexterity()
    {
        return _stats.GetDexterity();
    }
}