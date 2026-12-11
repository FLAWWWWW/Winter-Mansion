using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

/// <summary>
/// Враг, который лежит на полу (например, повернут на 90° по Z).
/// В бою его первый ход уходит на то, чтобы встать,
/// со следующего хода он ходит и атакует как обычно.
///
/// Сейчас подъём — плавный поворот в вертикаль + заглушка print("StartingAnim").
/// Позже сюда подключается анимация (см. PlayStandUpAnimation).
/// </summary>
public class EnemyStandUp : MonoBehaviour
{
    [Tooltip("Враг лежит на старте сцены.")]
    [SerializeField] private bool _startsLying = true;

    [Tooltip("Сколько длится подъём (потом — длина анимации).")]
    [SerializeField, Min(0f)] private float _standUpDuration = 1f;

    [Tooltip("После подъёма развернуться лицом к цели.")]
    [SerializeField] private bool _faceTargetOnStand = true;

    [Tooltip("Вызывается в начале подъёма (звук, анимация, диалог).")]
    public UnityEvent onStandUpStarted;

    [Tooltip("Вызывается, когда враг полностью встал.")]
    public UnityEvent onStandUpFinished;

    private NavMeshAgent _agent;

    public bool IsLying { get; private set; }
    public bool IsStandingUp { get; private set; }


    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();

        IsLying = _startsLying;

        // Пока лежит — агент полностью выключен.
        // Включённый NavMeshAgent сам ставит объект на сетку (Y по Base Offset)
        // и выравнивает его «вверх» (updateUpAxis) — враг вставал бы сразу.
        if (IsLying && _agent != null)
            _agent.enabled = false;
    }


    /// <summary>Поднять врага. Корутина завершается, когда он встал.</summary>
    public IEnumerator StandUp(Transform target)
    {
        if (!IsLying || IsStandingUp)
            yield break;

        IsStandingUp = true;

        PlayStandUpAnimation();
        onStandUpStarted?.Invoke();


        Quaternion from = transform.rotation;
        Quaternion to = GetStandingRotation(target);

        float elapsed = 0f;

        while (elapsed < _standUpDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / _standUpDuration));

            transform.rotation = Quaternion.Slerp(from, to, t);

            yield return null;
        }

        transform.rotation = to;


        // Встал — возвращаем агента, он сам поставит врага на NavMesh.
        if (_agent != null)
        {
            _agent.enabled = true;
            GetComponent<EnemyMover>()?.EnsureOnNavMesh();
        }

        IsLying = false;
        IsStandingUp = false;

        onStandUpFinished?.Invoke();
    }


    // ЗАГЛУШКА: сюда позже добавить запуск анимации, например
    // GetComponentInChildren<Animator>().SetTrigger("StandUp");
    // и выставить _standUpDuration равным длине клипа.
    private void PlayStandUpAnimation()
    {
        print("StartingAnim");
    }


    private Quaternion GetStandingRotation(Transform target)
    {
        Vector3 forward = transform.forward;

        if (_faceTargetOnStand && target != null)
            forward = target.position - transform.position;

        forward.y = 0f;

        // Лежащий враг может смотреть forward вертикально — берём текущий yaw.
        if (forward.sqrMagnitude < 0.0001f)
            return Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

        return Quaternion.LookRotation(forward.normalized, Vector3.up);
    }
}
