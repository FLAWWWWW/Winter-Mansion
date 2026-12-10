using UnityEngine;

public enum EnemyAttackStyle
{
    Auto,
    Melee,
    Ranged
}

public class EnemyController : EntityController
{
    [SerializeField] public float speed = 2f;
    [SerializeField] public float detectionRange = 5f;
    [SerializeField] public float alarmRange = 5f;
    [SerializeField] public Transform player;
    [SerializeField] public float attackRange = 1f;

    [Header("Attack")]
    [SerializeField] private int attackDamage = 5;
    [SerializeField] private EnemyAttackStyle attackStyle = EnemyAttackStyle.Auto;
    [SerializeField] private Color attackVfxColor = new Color(1f, 0.3f, 0.2f, 1f);
    [SerializeField] private AudioClip attackSound;

    public int AttackDamage => attackDamage;
    public Color AttackVfxColor => attackVfxColor;
    public AudioClip AttackSound => attackSound;
    public EnemyAttackStyle ResolvedAttackStyle =>
        attackStyle != EnemyAttackStyle.Auto
            ? attackStyle
            : (attackRange <= 2.5f ? EnemyAttackStyle.Melee : EnemyAttackStyle.Ranged);


    // PATROL STATE VARIABLES
    [SerializeField] public GameObject patrolPoints;

    // LINE OF SIGHT
    [Tooltip("Слои, которые закрывают обзор/атаку (стены, мебель). Игрока и врагов сюда НЕ включать.")]
    [SerializeField] private LayerMask obstacleMask = ~0;
    [Tooltip("Высота луча видимости относительно pivot врага и игрока.")]
    [SerializeField] private float eyeHeight = 0.5f;


    private IEnemyState currentState;

    public EnemyMover Mover { get; private set; }

    // Необязательный: есть только у лежащих врагов.
    public EnemyStandUp StandUp { get; private set; }

    [Header("Debug")]
    [Tooltip("Текущее состояние (только для просмотра в инспекторе).")]
    [SerializeField] private string currentStateName;

    protected override void Awake()
    {
        // Важно: EntityController.Awake заполняет HP из CharSheet.
        base.Awake();

        Mover = GetComponent<EnemyMover>();
        StandUp = GetComponent<EnemyStandUp>();

        if (Mover == null && RequiresMover)
            Debug.LogError($"{name}: EnemyMover (+ NavMeshAgent) is missing — enemy cannot move.", this);
    }

    /// <summary>Нет ли препятствия между врагом и целью.</summary>
    public bool HasLineOfSight(Transform target)
    {
        Vector3 from = transform.position + Vector3.up * eyeHeight;
        Vector3 to = target.position + Vector3.up * eyeHeight;

        if (!Physics.Linecast(from, to, out RaycastHit hit, obstacleMask, QueryTriggerInteraction.Ignore))
            return true;

        // Луч упёрся в саму цель или в нас самих — обзор свободен.
        Transform h = hit.collider.transform;
        return h.IsChildOf(target) || h.IsChildOf(transform);
    }

    // Статичным врагам (улей) NavMeshAgent не нужен.
    protected virtual bool RequiresMover => true;

    /// <summary>Состояние вне боя. Обычный враг — патруль.</summary>
    public virtual IEnemyState CreateIdleState() => new PatrolState(this);

    /// <summary>Состояние в бою. Обычный враг — идёт к игроку и атакует.</summary>
    public virtual IEnemyState CreateCombatState() => new InCombatState(this);

    private void Start()
    {
        // Заспавненный посреди боя враг уже мог получить боевое состояние до Start.
        if (currentState == null)
            SwitchState(CreateIdleState());
    }

    private void Update()
    {
        if (currentState != null)
        {
            currentState.Update();
        }
    }

    public void SwitchState(IEnemyState newState)
    {
        if (currentState != null)
        {
            currentState.Exit();
        }

        currentState = newState;
        currentStateName = newState != null ? newState.GetType().Name : "None";
        Debug.Log($"{name}: state -> {currentStateName}", this);

        if (currentState != null)
        {
            currentState.Enter();
        }
    }

    public override void TakeDamage(int amount)
    {
        base.TakeDamage(amount);
    
        // не в бою: удар втягивает врага в бой
        EnemyController enemy = GetComponent<EnemyController>();
        if (enemy != null && GetHealth() > 0)
            CombatManager.Instance.TryJoinCombat(enemy);
    }

    protected override void ProcessZeroHP()
    {
        if (GetHealth() > 0) return;
        SwitchState(null);
        base.ProcessZeroHP();
    }
}
