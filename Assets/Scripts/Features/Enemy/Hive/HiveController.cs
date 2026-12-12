using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

/// <summary>
/// «Улей» — статичный враг с HP, который порождает обычных врагов, пока его не сломают.
///
/// Вне боя: стоит на месте, замечает игрока в Detection Range и начинает бой.
/// В бою:   не ходит и не атакует. На своём ходу каждые Spawn Every Turns ходов
///          выпускает Minions Per Spawn врагов (не больше Max Alive Minions одновременно).
///          Новые враги вступают в бой со следующего раунда, идут к игроку и атакуют.
///
/// Улей — это EnemyController, поэтому его можно выбрать прицелом,
/// бить заклинаниями (и цепной молнией) и он участвует в очереди ходов.
/// </summary>
public class HiveController : EnemyController
{
    [Header("Hive — Minions")]
    [Tooltip("Префаб обычного врага (Prefubs/Entity/Enemy).")]
    [SerializeField] private EnemyController _minionPrefab;

    [Tooltip("Здоровье порождённых врагов относительно обычных: 0.6 = 60%.")]
    [SerializeField, Range(0.1f, 1f)] private float _minionHealthMultiplier = 0.6f;

    [Tooltip("Точки появления. Пусто — случайная точка вокруг улья в Spawn Radius.")]
    [SerializeField] private Transform[] _spawnPoints;

    [SerializeField, Min(0.5f)] private float _spawnRadius = 2f;


    [Header("Hive — Spawn Rate")]
    [Tooltip("Выпускать врагов раз в столько ходов улья.")]
    [SerializeField, Min(1)] private int _spawnEveryTurns = 2;

    [Tooltip("Выпустить врагов уже на первом ходу улья.")]
    [SerializeField] private bool _spawnOnFirstTurn = true;

    [SerializeField, Min(1)] private int _minionsPerSpawn = 1;

    [Tooltip("Максимум живых врагов из этого улья одновременно.")]
    [SerializeField, Min(1)] private int _maxAliveMinions = 4;


    [Header("Hive — Death")]
    [Tooltip("Когда улей сломан — его враги тоже погибают.")]
    [SerializeField] private bool _killMinionsOnDeath;

    [SerializeField] private UnityEvent _onDestroyed;


    [Header("Hive — Opening")]
    [Tooltip("Animator улья (если пусто — ищется среди дочерних объектов).")]
    [SerializeField] private Animator _animator;
    [Tooltip("Имя Trigger-параметра в Animator для анимации открытия.")]
    [SerializeField] private string _openTrigger = "Open";
    [Tooltip("Сколько секунд длится анимация открытия перед спавном врагов.")]
    [SerializeField, Min(0f)] private float _openDuration = 0.8f;
    [Tooltip("Запасное HP, если в CharSheet указано 0.")]
    [SerializeField, Min(1)] private int _fallbackMaxHp = 30;
    [SerializeField] private UnityEvent _onOpened;

    [Header("Hive — Visual")]
    [Tooltip("Эффект появления врага (необязательно).")]
    [SerializeField] private GameObject _spawnEffectPrefab;
    [SerializeField, Min(0f)] private float _spawnPopDuration = 0.35f;
    [Tooltip("Пауза в ходе улья, чтобы игрок увидел появление врагов.")]
    [SerializeField, Min(0f)] private float _turnDuration = 1f;


    private readonly List<EnemyController> _minions = new List<EnemyController>();
    private int _turnsTaken;
    private bool _hasOpened;
    private bool _isOpening;

    public float TurnDuration => _turnDuration;
    public bool HasOpened => _hasOpened;
    public bool IsOpening => _isOpening;


    // Улей не двигается — NavMeshAgent и EnemyMover не нужны.
    protected override bool RequiresMover => false;

    public override IEnemyState CreateIdleState() => new HiveIdleState(this);
    public override IEnemyState CreateCombatState() => new HiveCombatState(this);


    protected override void Awake()
    {
        base.Awake();

        if (GetMaxHealth() <= 0)
            OverrideMaxHealth(_fallbackMaxHp);

        if (_animator == null)
            _animator = GetComponentInChildren<Animator>();

        if (_minionPrefab == null)
            Debug.LogError($"{name}: Minion Prefab is not assigned — hive can't spawn enemies.", this);
    }


    // =========================================
    // OPENING
    // =========================================

    /// <summary>Проигрывает анимацию открытия и после этого вводит улей в бой.</summary>
    public void OpenAndJoinCombat()
    {
        if (_hasOpened || _isOpening || GetHealth() <= 0)
            return;

        StartCoroutine(OpenAndJoinRoutine());
    }

    private IEnumerator OpenAndJoinRoutine()
    {
        yield return OpenRoutine();

        if (this != null && GetHealth() > 0 && CombatManager.Instance != null)
            CombatManager.Instance.TryJoinCombat(this);
    }

    /// <summary>Проигрывает анимацию открытия улья (Animator или процедурное раскрытие).</summary>
    public IEnumerator OpenRoutine()
    {
        if (_hasOpened || _isOpening)
            yield break;

        _isOpening = true;
        _onOpened?.Invoke();

        bool playedAnimator = false;
        if (_animator != null && !string.IsNullOrEmpty(_openTrigger))
        {
            _animator.SetTrigger(_openTrigger);
            playedAnimator = true;
        }

        if (playedAnimator)
        {
            if (_openDuration > 0f)
                yield return new WaitForSeconds(_openDuration);
        }
        else if (_openDuration > 0f)
        {
            // Запасной визуал, если на улье нет Animator: плавное раскрытие масштабом.
            Vector3 baseScale = transform.localScale;
            float elapsed = 0f;
            while (elapsed < _openDuration)
            {
                elapsed += Time.deltaTime;
                float k = Mathf.Clamp01(elapsed / _openDuration);
                float pulse = 1f + Mathf.Sin(k * Mathf.PI) * 0.2f;
                transform.localScale = baseScale * pulse;
                yield return null;
            }
            transform.localScale = baseScale;
        }

        _isOpening = false;
        _hasOpened = true;
    }


    // =========================================
    // TURN
    // =========================================

    /// <summary>Ход улья: при необходимости выпускает врагов. Вызывает HiveCombatState.</summary>
    public void TakeHiveTurn()
    {
        _turnsTaken++;

        bool due = _spawnOnFirstTurn
            ? (_turnsTaken - 1) % _spawnEveryTurns == 0
            : _turnsTaken % _spawnEveryTurns == 0;

        if (!due)
        {
            Debug.Log($"{name}: hive is growing... ({_turnsTaken})", this);
            return;
        }

        CleanupDead();

        int free = _maxAliveMinions - _minions.Count;
        int count = Mathf.Min(_minionsPerSpawn, free);

        for (int i = 0; i < count; i++)
            SpawnMinion(i);
    }


    // =========================================
    // SPAWN
    // =========================================

    private void SpawnMinion(int index)
    {
        if (_minionPrefab == null)
            return;

        Vector3 position = GetSpawnPosition(index);

        EnemyController minion = Instantiate(_minionPrefab, position, Quaternion.identity);
        minion.name = $"{name} Minion {_turnsTaken}-{index + 1}";

        // Враг из улья знает игрока и не патрулирует.
        minion.player = player;
        minion.patrolPoints = null;

        // Чуть слабее обычного.
        int hp = Mathf.Max(1, Mathf.RoundToInt(minion.GetMaxHealth() * _minionHealthMultiplier));
        minion.OverrideMaxHealth(hp);

        _minions.Add(minion);

        if (_spawnEffectPrefab != null)
            Destroy(Instantiate(_spawnEffectPrefab, position, Quaternion.identity), 5f);

        StartCoroutine(PopIn(minion.transform));

        // Сразу в бой: посреди раунда он попадёт в очередь и начнёт ходить со следующего.
        if (CombatManager.Instance != null)
            CombatManager.Instance.TryJoinCombat(minion);

        Debug.Log($"{name} spawned {minion.name} ({hp} HP).", this);
    }

    private Vector3 GetSpawnPosition(int index)
    {
        Vector3 desired;

        if (_spawnPoints != null && _spawnPoints.Length > 0)
        {
            Transform point = _spawnPoints[(_turnsTaken + index) % _spawnPoints.Length];
            desired = point != null ? point.position : transform.position;
        }
        else
        {
            Vector2 circle = Random.insideUnitCircle.normalized * _spawnRadius;
            desired = transform.position + new Vector3(circle.x, 0f, circle.y);
        }

        // Ставим на NavMesh, чтобы враг мог ходить.
        if (NavMesh.SamplePosition(desired, out NavMeshHit hit, _spawnRadius + 2f, NavMesh.AllAreas))
        {
            float baseOffset = 0f;
            NavMeshAgent agent = _minionPrefab.GetComponent<NavMeshAgent>();
            if (agent != null) baseOffset = agent.baseOffset;

            return hit.position + Vector3.up * baseOffset;
        }

        Debug.LogWarning($"{name}: no NavMesh near spawn point {desired}.", this);
        return desired;
    }

    // Враг «вырастает» из улья.
    private IEnumerator PopIn(Transform t)
    {
        if (t == null || _spawnPopDuration <= 0f)
            yield break;

        Vector3 full = t.localScale;
        float elapsed = 0f;

        while (elapsed < _spawnPopDuration && t != null)
        {
            elapsed += Time.deltaTime;
            float k = Mathf.Clamp01(elapsed / _spawnPopDuration);
            // Небольшой «перелёт» в конце.
            float s = 1f + Mathf.Sin(k * Mathf.PI) * 0.15f;
            t.localScale = full * Mathf.Lerp(0.1f, 1f, k) * s;
            yield return null;
        }

        if (t != null)
            t.localScale = full;
    }

    private void CleanupDead()
    {
        _minions.RemoveAll(m => m == null || m.GetHealth() <= 0);
    }


    // =========================================
    // DEATH
    // =========================================

    protected override void ProcessZeroHP()
    {
        if (GetHealth() > 0) return;

        Debug.Log($"{name}: hive destroyed!", this);
        _onDestroyed?.Invoke();

        if (_killMinionsOnDeath)
        {
            CleanupDead();

            // Через урон эффектом — так бой корректно узнаёт о смерти каждого.
            foreach (EnemyController m in _minions.ToArray())
                if (m != null) m.TakeEffectDamage(m.GetHealth());
        }

        base.ProcessZeroHP();
    }


#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.4f, 0.1f, 0.6f);

        if (_spawnPoints != null && _spawnPoints.Length > 0)
        {
            foreach (Transform p in _spawnPoints)
                if (p != null) Gizmos.DrawWireSphere(p.position, 0.3f);
        }
        else
        {
            Gizmos.DrawWireSphere(transform.position, _spawnRadius);
        }

        Gizmos.color = new Color(1f, 0f, 0f, 0.25f);
        Gizmos.DrawWireSphere(transform.position, detectionRange);
    }
#endif
}
