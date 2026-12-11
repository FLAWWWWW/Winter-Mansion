using UnityEngine;

/// <summary>
/// Связывает игровую логику с Animator персонажа (игрок или враг).
///
/// - Speed: считается по реальному смещению объекта, поэтому работает
///   и с PlayerController (rb.MovePosition), и с NavMeshAgent.
/// - Поворот модели в сторону движения (у игрока его больше никто не делает).
/// - Hit / Die: по изменению здоровья EntityController.
/// - Cast: по событию SpellCastController.OnSpellCast (если есть).
///
/// Вешается на корень персонажа (где EntityController). Animator — на дочерней модели.
/// </summary>
public class CharacterAnimator : MonoBehaviour
{
    // Имена совпадают с MainCharacterAnimatorSetup.
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int MoveAnimSpeedHash = Animator.StringToHash("MoveAnimSpeed");
    private static readonly int IsDeadHash = Animator.StringToHash("IsDead");
    private static readonly int CastHash = Animator.StringToHash("Cast");
    private static readonly int HitHash = Animator.StringToHash("Hit");
    private static readonly int DieHash = Animator.StringToHash("Die");
    private static readonly int IdleStateHash = Animator.StringToHash("Idle");

    [Header("References")]
    [Tooltip("Animator на модели. Пусто — ищется среди дочерних.")]
    [SerializeField] private Animator _animator;
    [Tooltip("Что поворачивать в сторону движения. Пусто — объект Animator'а.")]
    [SerializeField] private Transform _model;

    [Header("Movement")]
    [Tooltip("Скорость (м/с), при которой Walk проигрывается с нормальной скоростью. " +
             "Подбери так, чтобы ноги не скользили.")]
    [SerializeField, Min(0.01f)] private float _walkAnimationSpeed = 2f;
    [SerializeField] private Vector2 _moveAnimSpeedClamp = new Vector2(0.5f, 2f);
    [Tooltip("Сглаживание скорости (меньше — резче).")]
    [SerializeField, Min(0f)] private float _speedSmoothTime = 0.08f;

    [Header("Rotation")]
    [Tooltip("Поворачивать модель по направлению движения. " +
             "Для врагов с NavMeshAgent (updateRotation) можно выключить.")]
    [SerializeField] private bool _faceMovement = true;
    [SerializeField, Min(0f)] private float _turnSpeed = 720f;

    [Header("Events")]
    [SerializeField] private bool _playHitOnDamage = true;
    [SerializeField] private bool _playCastOnSpell = true;

    private bool _hasSpeedParam;
    private bool _hasMoveAnimSpeedParam;

    private EntityController _entity;
    private SpellCastController _caster;

    private Vector3 _lastPosition;
    private float _speed;
    private float _speedVelocity;
    private int _lastHealth;
    private bool _dead;

    // Пока задана — модель смотрит на эту цель (диалог и т.п.), а не по направлению движения.
    private Transform _lookTarget;

    /// <summary>
    /// Смотреть на цель (например, на NPC во время диалога).
    /// Пока цель задана, персонаж стоит в Idle, даже если его немного сдвигают.
    /// </summary>
    public void SetLookTarget(Transform target)
    {
        _lookTarget = target;

        if (target != null)
            ForceIdle();
    }

    /// <summary>Сразу перейти в анимацию покоя.</summary>
    public void ForceIdle()
    {
        _speed = 0f;
        _speedVelocity = 0f;

        if (_animator == null) return;

        if (_hasSpeedParam)
            _animator.SetFloat(SpeedHash, 0f);

        // Плавно в Idle, не дожидаясь перехода по Speed.
        if (_animator.isActiveAndEnabled && _animator.HasState(0, IdleStateHash))
            _animator.CrossFadeInFixedTime(IdleStateHash, 0.15f, 0);
    }

    /// <summary>Перестать смотреть на цель. Если передан target — сбросить, только если смотрим именно на него.</summary>
    public void ClearLookTarget(Transform target = null)
    {
        if (target == null || _lookTarget == target)
            _lookTarget = null;
    }


    private void Awake()
    {
        if (_animator == null)
            _animator = GetComponentInChildren<Animator>();

        if (_model == null && _animator != null)
            _model = _animator.transform;

        if (_animator != null)
            _animator.applyRootMotion = false;   // движение делает код, не анимация

        CheckAnimatorSetup();

        _entity = GetComponent<EntityController>();
        _caster = GetComponent<SpellCastController>();

        _lastPosition = transform.position;
    }

    private void OnEnable()
    {
        if (_entity != null)
        {
            _lastHealth = _entity.GetHealth();
            _entity.OnHealthChanged += HandleHealthChanged;
        }

        if (_caster != null)
            _caster.OnSpellCast += HandleSpellCast;
    }

    private void OnDisable()
    {
        if (_entity != null)
            _entity.OnHealthChanged -= HandleHealthChanged;

        if (_caster != null)
            _caster.OnSpellCast -= HandleSpellCast;
    }


    // =========================================
    // MOVEMENT
    // =========================================

    private void LateUpdate()
    {
        if (_animator == null || Time.deltaTime <= 0f)
            return;

        Vector3 delta = transform.position - _lastPosition;
        delta.y = 0f;
        _lastPosition = transform.position;

        // Во время диалога (есть цель взгляда) и после смерти персонаж всегда стоит.
        bool forceStill = _dead || _lookTarget != null;

        float rawSpeed = forceStill ? 0f : delta.magnitude / Time.deltaTime;

        if (forceStill)
        {
            _speed = 0f;
            _speedVelocity = 0f;
        }
        else
        {
            _speed = Mathf.SmoothDamp(_speed, rawSpeed, ref _speedVelocity, _speedSmoothTime);
        }

        if (_hasSpeedParam)
            _animator.SetFloat(SpeedHash, _speed);

        if (_hasMoveAnimSpeedParam)
            _animator.SetFloat(MoveAnimSpeedHash,
                Mathf.Clamp(_speed / _walkAnimationSpeed, _moveAnimSpeedClamp.x, _moveAnimSpeedClamp.y));

        if (_lookTarget != null && !_dead && _model != null)
        {
            Vector3 toTarget = _lookTarget.position - _model.position;
            toTarget.y = 0f;

            if (toTarget.sqrMagnitude > 0.0001f)
            {
                Quaternion look = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
                _model.rotation = Quaternion.RotateTowards(_model.rotation, look, _turnSpeed * Time.deltaTime);
            }
        }
        else if (_faceMovement && !_dead && _model != null && delta.sqrMagnitude > 0.000001f)
        {
            Quaternion target = Quaternion.LookRotation(delta.normalized, Vector3.up);
            _model.rotation = Quaternion.RotateTowards(_model.rotation, target, _turnSpeed * Time.deltaTime);
        }
    }


    // =========================================
    // SETUP CHECK
    // =========================================

    // Если в контроллере нет параметра Speed или состояния Idle — Walk не выключится никогда.
    private void CheckAnimatorSetup()
    {
        if (_animator == null)
        {
            Debug.LogWarning($"{name}: CharacterAnimator — Animator not found in children.", this);
            return;
        }

        if (_animator.runtimeAnimatorController == null)
        {
            Debug.LogWarning($"{name}: Animator has no Controller assigned.", _animator);
            return;
        }

        foreach (AnimatorControllerParameter p in _animator.parameters)
        {
            if (p.nameHash == SpeedHash && p.type == AnimatorControllerParameterType.Float) _hasSpeedParam = true;
            if (p.nameHash == MoveAnimSpeedHash && p.type == AnimatorControllerParameterType.Float) _hasMoveAnimSpeedParam = true;
        }

        if (!_hasSpeedParam)
            Debug.LogWarning(
                $"{name}: Animator Controller '{_animator.runtimeAnimatorController.name}' has no float parameter 'Speed' — " +
                "Idle/Walk can't switch. Run Tools → Winter Mansion → Setup Main Character Animator.", _animator);

        if (!_animator.HasState(0, IdleStateHash))
            Debug.LogWarning(
                $"{name}: Animator Controller has no state named 'Idle' on the Base Layer.", _animator);
    }


    // =========================================
    // ACTIONS (можно вызывать и из других скриптов)
    // =========================================

    public void PlayCast()
    {
        if (_animator != null && !_dead) _animator.SetTrigger(CastHash);
    }

    public void PlayHit()
    {
        if (_animator != null && !_dead) _animator.SetTrigger(HitHash);
    }

    public void PlayDeath()
    {
        if (_animator == null || _dead) return;

        _dead = true;
        _animator.SetBool(IsDeadHash, true);
        _animator.SetTrigger(DieHash);

        // Экран смерти ставит Time.timeScale = 0 — анимация смерти должна доиграть.
        _animator.updateMode = AnimatorUpdateMode.UnscaledTime;
    }


    // =========================================
    // EVENTS
    // =========================================

    private void HandleHealthChanged(int current, int max)
    {
        if (current <= 0)
            PlayDeath();
        else if (_playHitOnDamage && current < _lastHealth)
            PlayHit();

        _lastHealth = current;
    }

    private void HandleSpellCast(SpellData spell)
    {
        if (_playCastOnSpell)
            PlayCast();
    }
}
