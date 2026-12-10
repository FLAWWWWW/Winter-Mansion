using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Движение врага по NavMesh.
/// Патруль: обычный SetDestination.
/// Бой: путь считается заранее и обрезается по лимиту метров на ход
/// и по дистанции атаки, чтобы враг обходил препятствия и не тратил
/// больше движения, чем у него есть.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class EnemyMover : MonoBehaviour
{
    [Tooltip("Насколько далеко искать ближайшую точку NavMesh от цели.")]
    [SerializeField] private float sampleRadius = 2f;

    [Tooltip("Считаем, что дошли, если до конца пути осталось меньше.")]
    [SerializeField] private float arriveThreshold = 0.05f;

    [Tooltip("Если враг стоит вне NavMesh — в каком радиусе искать ближайшую точку сетки, чтобы поставить его туда.")]
    [SerializeField] private float snapToNavMeshRadius = 3f;

    [Tooltip("Если агент почти не движется столько секунд — считаем, что застрял.")]
    [SerializeField] private float stuckTimeout = 0.5f;

    private NavMeshAgent _agent;
    private NavMeshPath _path;

    private bool _warnedNoNavMesh;

    private Vector3 _lastPosition;
    private float _stuckTimer;

    public NavMeshAgent Agent => _agent;

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _path = new NavMeshPath();

        // Сами решаем, где остановиться (обрезанный путь), поэтому 0.
        _agent.stoppingDistance = 0f;
        _agent.autoBraking = true;
    }

    private void Start()
    {
        EnsureOnNavMesh();
    }

    /// <summary>
    /// Если враг стоит чуть в стороне от сетки (у стены, в мебели, слишком высоко),
    /// агент не может на неё встать. Переносим его на ближайшую точку NavMesh.
    /// </summary>
    public bool EnsureOnNavMesh()
    {
        if (_agent == null || !_agent.enabled)
            return false;

        if (_agent.isOnNavMesh)
            return true;

        // Ищем от точки «ног» (pivot минус Base Offset).
        Vector3 feet = transform.position - Vector3.up * _agent.baseOffset;

        if (NavMesh.SamplePosition(feet, out NavMeshHit hit, snapToNavMeshRadius, _agent.areaMask))
        {
            if (_agent.Warp(hit.position))
            {
                Debug.Log($"{name}: snapped to NavMesh ({Vector3.Distance(feet, hit.position):0.00} m).", this);
                return true;
            }
        }

        // Предупреждаем один раз, а не каждый кадр.
        if (!_warnedNoNavMesh)
        {
            _warnedNoNavMesh = true;
            Debug.LogWarning(
                $"{name}: no NavMesh within {snapToNavMeshRadius} m of {feet}. " +
                "Move the enemy onto the blue NavMesh area or re-bake.", this);
        }

        return false;
    }

    public void SetSpeed(float speed)
    {
        _agent.speed = speed;
    }

    // ---------- ПАТРУЛЬ ----------

    /// <summary>Идти к точке без ограничения дистанции.</summary>
    public bool MoveTo(Vector3 destination)
    {
        if (!IsReady()) return false;

        if (!SamplePosition(destination, out Vector3 point))
            return false;

        _agent.isStopped = false;
        ResetStuck();
        return _agent.SetDestination(point);
    }

    // ---------- БОЙ ----------

    /// <summary>
    /// Построить путь к цели и пойти по нему, но не дальше maxDistance
    /// и остановиться за stopDistance до цели (по длине пути).
    /// Возвращает длину запланированного пути (0 — идти некуда/нельзя).
    /// </summary>
    public float MoveTowardsLimited(Vector3 target, float stopDistance, float maxDistance)
    {
        if (maxDistance <= 0f) return 0f;

        if (!IsReady())
        {
            Debug.LogWarning($"{name}: NavMeshAgent is not on the NavMesh — cannot move. " +
                             "Check Base Offset / enemy position / baked NavMesh.", this);
            return 0f;
        }

        if (!SamplePosition(target, out Vector3 targetOnMesh))
        {
            Debug.LogWarning($"{name}: target {target} is not near the NavMesh (radius {sampleRadius}).", this);
            return 0f;
        }

        // Считаем путь от позиции агента НА NavMesh.
        // transform.position выше сетки на Base Offset, и NavMesh.CalculatePath
        // от такой точки путь не находит.
        if (!_agent.CalculatePath(targetOnMesh, _path))
        {
            Debug.LogWarning($"{name}: path to target not found.", this);
            return 0f;
        }

        // Частичный путь (цель недостижима) тоже используем —
        // враг подойдёт как можно ближе.
        if (_path.status == NavMeshPathStatus.PathInvalid || _path.corners.Length < 2)
        {
            Debug.LogWarning($"{name}: path is invalid ({_path.status}).", this);
            return 0f;
        }

        float pathLength = GetPathLength(_path.corners);
        float travel = Mathf.Min(maxDistance, pathLength - stopDistance);

        if (travel <= arriveThreshold)
            return 0f;

        Vector3 end = GetPointAlongPath(_path.corners, travel);

        _agent.isStopped = false;
        ResetStuck();

        if (!_agent.SetDestination(end))
            return 0f;

        return travel;
    }

    // ---------- ОБЩЕЕ ----------

    /// <summary>Агент дошёл до точки назначения (или застрял).</summary>
    public bool HasArrived()
    {
        if (!IsReady()) return true;
        if (_agent.pathPending) return false;
        if (!_agent.hasPath) return true;

        if (_agent.remainingDistance <= arriveThreshold)
            return true;

        return _stuckTimer >= stuckTimeout;
    }

    /// <summary>
    /// Сколько агент прошёл с прошлого вызова (для списания метров хода).
    /// Вызывать раз в кадр, пока идёт движение.
    /// </summary>
    public float ConsumeTraveledDistance()
    {
        Vector3 pos = transform.position;
        Vector3 delta = pos - _lastPosition;
        delta.y = 0f;                           // ступеньки/склоны не считаем
        _lastPosition = pos;

        float d = delta.magnitude;

        if (Time.deltaTime > 0f && d < 0.001f)
            _stuckTimer += Time.deltaTime;
        else
            _stuckTimer = 0f;

        return d;
    }

    public void Stop()
    {
        if (!IsReady()) return;

        _agent.isStopped = true;
        _agent.ResetPath();
        _agent.velocity = Vector3.zero;
    }

    private bool IsReady()
    {
        if (_agent == null || !_agent.enabled)
            return false;

        return _agent.isOnNavMesh || EnsureOnNavMesh();
    }

    private void ResetStuck()
    {
        _lastPosition = transform.position;
        _stuckTimer = 0f;
    }

    private bool SamplePosition(Vector3 source, out Vector3 result)
    {
        if (NavMesh.SamplePosition(source, out NavMeshHit hit, sampleRadius, _agent.areaMask))
        {
            result = hit.position;
            return true;
        }

        result = source;
        return false;
    }

    private static float GetPathLength(Vector3[] corners)
    {
        float length = 0f;
        for (int i = 1; i < corners.Length; i++)
            length += Vector3.Distance(corners[i - 1], corners[i]);
        return length;
    }

    private static Vector3 GetPointAlongPath(Vector3[] corners, float distance)
    {
        for (int i = 1; i < corners.Length; i++)
        {
            float segment = Vector3.Distance(corners[i - 1], corners[i]);

            if (distance <= segment)
                return Vector3.Lerp(corners[i - 1], corners[i], segment > 0f ? distance / segment : 1f);

            distance -= segment;
        }

        return corners[corners.Length - 1];
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (_agent == null || !_agent.hasPath) return;

        Gizmos.color = Color.cyan;
        Vector3[] corners = _agent.path.corners;
        for (int i = 1; i < corners.Length; i++)
            Gizmos.DrawLine(corners[i - 1], corners[i]);
    }
#endif
}
