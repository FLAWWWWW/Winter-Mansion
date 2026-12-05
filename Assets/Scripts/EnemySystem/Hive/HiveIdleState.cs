using UnityEngine;

/// <summary>
/// Улей вне боя: стоит на месте и ждёт игрока.
/// Игрок подошёл ближе Detection Range — начинается бой.
/// </summary>
public class HiveIdleState : IEnemyState
{
    private readonly HiveController hive;

    public HiveIdleState(HiveController hive)
    {
        this.hive = hive;
    }

    public void Enter() { }
    public void Exit() { }

    public void Update()
    {
        if (hive.player == null || CombatManager.Instance == null)
            return;

        if (hive.HasOpened || hive.IsOpening)
            return;

        float distance = Vector3.Distance(hive.transform.position, hive.player.position);

        if (distance <= hive.detectionRange)
            hive.OpenAndJoinCombat();
    }
}
