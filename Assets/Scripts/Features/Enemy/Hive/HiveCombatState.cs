using System.Collections;
using UnityEngine;

/// <summary>
/// Улей в бою: на своём ходу не двигается и не атакует,
/// а (раз в несколько ходов) выпускает врагов, затем передаёт ход.
/// </summary>
public class HiveCombatState : IEnemyState
{
    private readonly HiveController hive;

    private Combatant me;
    private bool isMyTurn;

    public HiveCombatState(HiveController hive)
    {
        this.hive = hive;
    }

    public void Enter()
    {
        me = hive.GetComponent<Combatant>();

        CombatManager.Instance.OnTurnStarted += HandleTurnStarted;
        CombatManager.Instance.OnTurnEnded += HandleTurnEnded;
    }

    public void Exit()
    {
        if (CombatManager.Instance != null)
        {
            CombatManager.Instance.OnTurnStarted -= HandleTurnStarted;
            CombatManager.Instance.OnTurnEnded -= HandleTurnEnded;
        }

        isMyTurn = false;
    }

    public void Update() { }


    private void HandleTurnStarted(Combatant c)
    {
        if (c != me) return;
        if (me.IsStunned) return;   // оглушённый улей пропускает ход (это делает CombatManager)

        isMyTurn = true;
        hive.StartCoroutine(TurnRoutine());
    }

    private void HandleTurnEnded(Combatant c)
    {
        if (c != me) return;
        isMyTurn = false;
    }


    private IEnumerator TurnRoutine()
    {
        if (!hive.HasOpened)
            yield return hive.OpenRoutine();

        hive.TakeHiveTurn();

        // Пауза, чтобы игрок увидел, что улей сделал.
        yield return new WaitForSeconds(hive.TurnDuration);

        // Ход мог закончиться иначе (улей сломан, бой окончен).
        if (isMyTurn && CombatManager.combatActive && hive != null)
            CombatManager.Instance.EndTurn();
    }
}
