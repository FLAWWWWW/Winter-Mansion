using UnityEngine;

public class PatrolState : IEnemyState
{
    private const float WaitAtPoint = 2f;   // время ожидания на каждой точке патруля

    private readonly EnemyController enemyController;
    private readonly EnemyMover mover;
    private readonly GameObject patrolPoints;

    private int currentPatrolIndex = 0;
    private bool isPatrolling;
    private bool waiting;
    private float waitTime;

    public PatrolState(EnemyController controller)
    {
        enemyController = controller;
        mover = controller.Mover;
        patrolPoints = controller.patrolPoints;
    }

    public void Enter()
    {
        isPatrolling = mover != null &&
                       patrolPoints != null &&
                       patrolPoints.transform.childCount > 0;

        if (mover != null)
            mover.SetSpeed(enemyController.speed);

        if (isPatrolling)
            GoToCurrentPoint();
    }

    public void Exit()
    {
        mover?.Stop();
    }

    public void Update()
    {
        if (isPatrolling)
            Walk();

        CheckForPlayer();
    }

    private void CheckForPlayer()
    {
        if (enemyController.player == null) return;

        float distanceToPlayer = Vector3.Distance(
            enemyController.transform.position,
            enemyController.player.position
        );

        if (distanceToPlayer <= enemyController.detectionRange)
        {
            Debug.Log("Player detected!");
            CombatManager.Instance.TryJoinCombat(enemyController);
        }
    }

    private void Walk()
    {
        mover.ConsumeTraveledDistance();   // обновляет детектор застревания

        if (waiting)
        {
            waitTime -= Time.deltaTime;
            if (waitTime > 0f) return;

            waiting = false;
            currentPatrolIndex = (currentPatrolIndex + 1) % patrolPoints.transform.childCount;
            GoToCurrentPoint();
            return;
        }

        if (mover.HasArrived())
        {
            waiting = true;
            waitTime = WaitAtPoint;
        }
    }

    private void GoToCurrentPoint()
    {
        Transform point = patrolPoints.transform.GetChild(currentPatrolIndex);

        if (!mover.MoveTo(point.position))
        {
            Debug.LogWarning(
                $"{enemyController.name}: patrol point '{point.name}' is not on the NavMesh.",
                point
            );
        }
    }
}
