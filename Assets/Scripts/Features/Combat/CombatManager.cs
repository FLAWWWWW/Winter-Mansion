using UnityEngine;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using System.Collections;

public class CombatManager : MonoBehaviour
{
    public static CombatManager Instance { get; private set; }
    public const float RoundDuration = 6f;

    [SerializeField] private List<Combatant> combatants = new List<Combatant>();        // ходят в текущем раунде
    [SerializeField] private List<Combatant> pendingCombatants = new List<Combatant>(); // подключились посреди раунда
    static public bool combatActive { get; private set; } = false;
    static public Combatant currentCombatant;

    private int currentTurnIndex = 0;
    private int round = 1;
    
    public event System.Action<Combatant> OnTurnStarted;
    public event System.Action<Combatant> OnTurnEnded;
    public event System.Action<IReadOnlyList<Combatant>> OnCombatStarted;
    public event System.Action OnCombatEnded;
    public event System.Action<Combatant> OnCombatantRemoved;
    public event System.Action<Combatant> OnCombatantPending;
    public event System.Action<IReadOnlyList<Combatant>> OnPendingMerged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Статические поля переживают перезагрузку сцены.
        // Если игрок умер посреди боя и сцена перезапустилась,
        // combatActive остался бы true — и новые враги навсегда
        // застревали бы в pending, не получая ходов.
        combatActive = false;
        currentCombatant = null;
    }

    private void OnDestroy()
    {
        if (Instance != this) return;

        Instance = null;
        combatActive = false;
        currentCombatant = null;
    }

    // ---------- ВХОД В БОЙ ----------

    public void TryJoinCombat(EnemyController spotter)
    {
        if (spotter.GetComponent<Combatant>() != null) return; // уже в бою

        List<Combatant> newcomers = CreateEnemyCombatants(spotter);

        if (!combatActive)
            StartCombat(spotter.player, newcomers);
        else
        {
            pendingCombatants.AddRange(newcomers); // ждут следующего раунда
            foreach (Combatant c in newcomers)
                OnCombatantPending?.Invoke(c);
        }
            
    }

    private void StartCombat(Transform player, List<Combatant> enemies)
    {
        combatants.Add(CreatePlayerCombatant(player));
        combatants.AddRange(enemies);
        combatActive = true;
        currentTurnIndex = 0;
        round = 1;
        SortByInitiative();

        OnCombatStarted?.Invoke(combatants);
        StartTurn();
    }

    // ---------- СОЗДАНИЕ УЧАСТНИКОВ ----------

    // Заметивший враг + все враги в радиусе тревоги
    private List<Combatant> CreateEnemyCombatants(EnemyController spotter) // соседи
    {
        List<Combatant> result = new List<Combatant>();
        result.Add(CreateEnemyCombatant(spotter));

        foreach (EnemyController neighbor in FindEnemiesInAlarmRange(spotter))
        {
            result.Add(CreateEnemyCombatant(neighbor));
        }
        return result;
    }

    private Combatant CreateEnemyCombatant(EnemyController enemy)
    {
        Combatant c = AttachCombatant(enemy.gameObject, false);
        enemy.SwitchState(enemy.CreateCombatState());
        return c;
    }

    private Combatant CreatePlayerCombatant(Transform player)
    {
        return AttachCombatant(player.gameObject, true);
    }

    // Общая часть для игрока и врага
    private Combatant AttachCombatant(GameObject target, bool isPlayer)
    {
        Combatant c = target.AddComponent<Combatant>();
        c.Initialize(target.GetComponent<EntityController>(), target.GetComponent<EntityController>(), target, isPlayer);
        c.onDiedEvent += HandleCombatantDied;
        RollInitiative(c);
        return c;
    }

    // Только ищет, ничего не меняет
    private List<EnemyController> FindEnemiesInAlarmRange(EnemyController spotter)
    {
        List<EnemyController> found = new List<EnemyController>();
        Collider[] hits = Physics.OverlapSphere(spotter.transform.position, spotter.alarmRange);

        foreach (Collider hit in hits)
        {
            EnemyController other = hit.GetComponentInParent<EnemyController>();

            if (other == null || other == spotter) continue;
            if (other.GetComponent<Combatant>() != null) continue; // уже в бою
            if (found.Contains(other)) continue;                   // уже нашли (у врага несколько коллайдеров)

            found.Add(other);
        }
        return found;
    }

    // ---------- ИНИЦИАТИВА ----------

    private void RollInitiative(Combatant c)
    {
        c.initiative = Random.Range(1, 21) + c.GetDexterity();
    }

    private void SortByInitiative()
    {
        combatants.Sort((a, b) => b.initiative.CompareTo(a.initiative));
    }

    // ---------- ХОДЫ ----------
    private void StartTurn()
    {
        Combatant current = combatants[currentTurnIndex];
        currentCombatant = current;

        current.ResetTurn();
        current.TickTurnStart();  
        if (!current.isAlive) return;

        Debug.Log($"Раунд {round}, ход: {current.name}");
        OnTurnStarted?.Invoke(current);

        if (current.IsStunned)                       // оглушён: ход пропускается с паузой
            StartCoroutine(SkipTurnAfterDelay(current));
    }
    private IEnumerator SkipTurnAfterDelay(Combatant c)
    {
        yield return new WaitForSeconds(1f);
        if (combatActive && currentCombatant == c) EndTurn();   // ход мог закончиться по другой причине
    }

    public void EndTurn()
    {
        if (!combatActive) return;

        Combatant ending = combatants[currentTurnIndex];
        ending.TickTurnEnd();                        // спасбросок яда, счётчик раундов
        OnTurnEnded?.Invoke(ending);

        currentTurnIndex++;
        StartNextTurn();
    }

    private void StartNextTurn()
    {
        if (currentTurnIndex >= combatants.Count)
        {
            currentTurnIndex = 0;
            round++;
            MergePendingCombatants();
        }
        currentCombatant = null;
        StartTurn();
    }

    // ---------- РАУНДЫ И ЗАВЕРШЕНИЕ ----------

    // Вызовем из NextTurn(), когда раунд дойдёт до конца
    private void MergePendingCombatants()
    {
        if (pendingCombatants.Count == 0) return;

        combatants.AddRange(pendingCombatants);
        pendingCombatants.Clear();
        SortByInitiative();

        OnPendingMerged?.Invoke(combatants);
    }

    public void EndCombat()
    {
        if (!combatActive)
            return;

        // Сохраняем всех участников до очистки списков.
        List<Combatant> allCombatants =
            new List<Combatant>(combatants);

        allCombatants.AddRange(pendingCombatants);

        // Завершаем текущий ход.
        if (currentCombatant != null)
        {
            OnTurnEnded?.Invoke(currentCombatant);
        }

        // Очищаем списки участников.
        combatants.Clear();
        pendingCombatants.Clear();

        // Завершаем состояние боя.
        combatActive = false;
        currentCombatant = null;

        currentTurnIndex = 0;
        round = 1;

        // Обрабатываем всех участников.
        foreach (Combatant c in allCombatants)
        {
            if (c == null)
                continue;

            // Живых врагов возвращаем к патрулированию.
            if (!c.isPlayer && c.isAlive)
            {
                EnemyController enemy =
                    c.GetComponent<EnemyController>();

                if (enemy != null)
                {
                    enemy.SwitchState(enemy.CreateIdleState());
                }
            }

            // Удаляем боевой компонент.
            Destroy(c);
        }

        // Сообщаем остальным системам об окончании боя.
        OnCombatEnded?.Invoke();
    }

    private void HandleCombatantDied(Combatant c)
    {
        c.onDiedEvent -= HandleCombatantDied;
        RemoveCombatant(c);
    }

    public void RemoveCombatant(Combatant c)
    {
        // 1. Умер игрок: поражение
        if (c.isPlayer)
        {
            Debug.Log("Поражение!");
            EndCombat();
            return;
        }

        // 2. Убираем из списка и поправляем индекс
        int index = combatants.IndexOf(c);
        bool wasCurrent = (c == currentCombatant);

        if (index >= 0)
        {
            combatants.RemoveAt(index);
            if (index < currentTurnIndex) currentTurnIndex--;   // удалили того, кто был раньше текущего
        }
        else
        {
            pendingCombatants.Remove(c);
        }

        OnCombatantRemoved?.Invoke(c);

        // 3. Победа: врагов не осталось ни в бою, ни в ожидании
        bool enemiesLeft = combatants.Exists(x => !x.isPlayer) || pendingCombatants.Count > 0;
        if (!enemiesLeft)
        {
            Debug.Log("Победа!");
            EndCombat();
            return;
        }

        // 4. Умер тот, чей ход: индекс уже указывает на следующего
        if (wasCurrent) StartNextTurn();
    }
}