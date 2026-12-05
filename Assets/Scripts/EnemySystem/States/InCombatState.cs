using UnityEngine;
using System.Collections;

public class InCombatState : IEnemyState
{
    private const float Epsilon = 0.001f;
    private const float EndTurnDelay = 0.6f;     // пауза после удара перед концом хода
    private const float StopRangeFactor = 0.9f; // останавливаемся чуть ближе дистанции атаки, чтобы точно попасть

    private readonly EnemyController enemy;
    private readonly Transform player;

    private readonly EnemyMover mover;

    private Combatant me;        // моя «карточка» в бою (хранит действие и остаток движения)
    private bool isMyTurn;       // сейчас ходит именно этот враг
    private bool turnEnding;     // конец хода уже запланирован, повторно не планировать
    private bool isMoving;       // агент сейчас идёт по запланированному пути
    private bool movedThisTurn;  // путь в этом ходу уже строили (второй раз не строим)

    public InCombatState(EnemyController controller)
    {
        enemy = controller;
        player = controller.player;
        mover = controller.Mover;
    }

    public void Enter()
    {
        me = enemy.GetComponent<Combatant>();   // к этому моменту Combatant уже добавлен врагу
        mover?.Stop();                          // прекращаем патрульное движение
        mover?.SetSpeed(enemy.speed);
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

        // Враг больше не находится в боевом состоянии.
        StopMoving();
        isMyTurn = false;
        turnEnding = false;
    }

    // ---------- ЛОГИКА ХОДА (каждый кадр, пока ход мой) ----------

    public void Update()
    {
        if (!isMyTurn || turnEnding) return;

        // Лежащий враг тратит первый ход на то, чтобы встать.
        if (enemy.StandUp != null && enemy.StandUp.IsLying)
        {
            turnEnding = true;
            enemy.StartCoroutine(StandUpThenEndTurn());
            return;
        }

        // Пока идём — списываем пройденные метры и ждём конца пути.
        if (isMoving)
        {
            UpdateMovement();
            return;
        }

        if (InAttackRange())
        {
            if (me.CanCast && me.hasAction)
            {
                turnEnding = true;
                enemy.StartCoroutine(AttackThenEndTurn());
            }
            else
            {
                EndTurnLater();
            }
            return;
        }

        // идти нельзя: нет метров, есть запрет на движение
        // или уже сходили в этом ходу и всё равно не достаём
        if (!me.CanMove || movedThisTurn || mover == null)
        {
            EndTurnLater();
            return;
        }

        StartMoveTowardsPlayer();
    }

    private bool InAttackRange()
    {
        float distance = Vector3.Distance(
            enemy.transform.position,
            player.position
        );

        if (distance > enemy.attackRange + Epsilon)
            return false;

        return enemy.HasLineOfSight(player);   // не бьём сквозь стены
    }

    private void StartMoveTowardsPlayer()
    {
        movedThisTurn = true;

        float planned = mover.MoveTowardsLimited(
            player.position,
            enemy.attackRange * StopRangeFactor,
            me.remainingMovement
        );

        if (planned <= Epsilon)
        {
            EndTurnLater();     // пути нет или уже стоим вплотную
            return;
        }

        isMoving = true;
    }

    private void UpdateMovement()
    {
        float traveled = mover.ConsumeTraveledDistance();
        if (traveled > 0f)
            me.UseMovement(Mathf.Min(traveled, me.remainingMovement));

        // Дошли до конца пути, застряли, кончились метры или наложили запрет.
        if (mover.HasArrived() || !me.CanMove)
        {
            StopMoving();
            // В следующем кадре Update снова проверит дистанцию атаки.
        }
    }

    private void StopMoving()
    {
        isMoving = false;
        mover?.Stop();
    }

    private IEnumerator AttackThenEndTurn()
    {
        Debug.Log(enemy.name + " attacks player!");
        me.UseAction();

        yield return EnemyAttackVfx.PlayAttack(enemy, player, () =>
        {
            if (player == null) return;
            EntityController targetEntity = player.GetComponent<EntityController>();
            if (targetEntity != null)
                targetEntity.TakeDamage(enemy.AttackDamage);
        });

        yield return new WaitForSeconds(EndTurnDelay);

        if (isMyTurn && CombatManager.combatActive)
        {
            CombatManager.Instance.EndTurn();
        }
    }

    // ---------- НАЧАЛО И КОНЕЦ ХОДА ----------

    private void HandleTurnStarted(Combatant c)
    {
        if (c != me) return;

        if (me.IsStunned) return;   // оглушён: не ходим вообще, ход пропустит CombatManager

        isMyTurn = true;
        turnEnding = false;
        isMoving = false;
        movedThisTurn = false;
    }

    private void HandleTurnEnded(Combatant c)
    {
        if (c != me) return;

        StopMoving();
        isMyTurn = false;
    }

    private void EndTurnLater()
    {
        turnEnding = true;
        enemy.StartCoroutine(EndTurnAfterDelay());
        
    }

    private IEnumerator StandUpThenEndTurn()
    {
        yield return enemy.StandUp.StandUp(player);

        // за время подъёма ход мог закончиться по другой причине (смерть, конец боя)
        if (isMyTurn && CombatManager.combatActive)
        {
            CombatManager.Instance.EndTurn();
        }
    }

    private IEnumerator EndTurnAfterDelay()
    {
        yield return new WaitForSeconds(EndTurnDelay);

        // за это время ход мог закончиться по другой причине (смерть, конец боя)
        if (isMyTurn && CombatManager.combatActive)
        {
            CombatManager.Instance.EndTurn();
        }
    }
}