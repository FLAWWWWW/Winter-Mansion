using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;


    [Header("Camera Follow")]
    [SerializeField] private float smoothTime = 0.4f;

    [SerializeField] private float lookAhead = 1f;

    [SerializeField] private float lookAheadSmooth = 0.4f;

    [SerializeField] private float lookAheadHoldTime = 0.15f;


    [Header("Camera Rotation")]
    [SerializeField] private bool allowManualRotation = true;

    [SerializeField, Range(0f, 180f)] private float maxRotAngle = 60f;

    [Header("Wall Detection")]
    [SerializeField] private bool useObstructionAvoidance = true;

    [SerializeField] private LayerMask obstructionMask;

    [SerializeField, Min(0.05f)]
    private float cameraCollisionRadius = 0.35f;

    [SerializeField, Min(0f)]
    private float wallPadding = 0.25f;

    [SerializeField, Min(0f)]
    private float collisionProbeHeight = 1.2f;

    [SerializeField, Min(0.01f)]
    private float obstructionSmoothTime = 0.08f;


    // =========================================
    // CAMERA REFERENCES
    // =========================================

    private Camera _viewCamera;

    // Положение настоящей Camera относительно Camera Rig.
    private Vector3 _viewCameraLocalPosition;


    // =========================================
    // BASE CAMERA STATE
    // =========================================

    private Vector3 _baseOffset;

    private Quaternion _baseRotation;

    private float _currentYaw;

    private bool _initialized;


    // =========================================
    // SMOOTHING
    // =========================================

    private Vector3 _positionVelocity;

    private Vector3 _lastTargetPosition;

    private Vector3 _currentLookAhead;

    private Vector3 _lookAheadVelocity;

    private Vector3 _desiredLook;

    private float _idleTime;


    public bool CanRotateByInput =>
        allowManualRotation &&
        _initialized &&
        isActiveAndEnabled;


    // =========================================
    // REGISTRATION
    // =========================================

    private void OnEnable()
    {
        CameraManager.Instance?.RegisterCamera(this);
    }


    private void OnDisable()
    {
        CameraManager.Instance?.UnregisterCamera(this);
    }


    // =========================================
    // INITIALIZATION
    // =========================================

    private void Start()
    {
        InitializeCamera();
    }


    private void InitializeCamera()
    {
        if (_initialized)
            return;


        if (target == null)
        {
            PlayerController player =
                FindObjectOfType<PlayerController>();

            if (player != null)
                target = player.transform;
        }


        if (target == null)
        {
            Debug.LogError(
                "[CameraFollow] Player target is missing!",
                this
            );

            enabled = false;
            return;
        }


        // Находим настоящую камеру внутри Camera Rig.

        _viewCamera = GetComponentInChildren<Camera>(true);


        if (_viewCamera == null)
        {
            Debug.LogError(
                "[CameraFollow] Child Camera was not found!",
                this
            );

            enabled = false;
            return;
        }


        // Запоминаем положение Camera относительно Camera Rig.
        // Именно его раньше не учитывала проверка стен.

        _viewCameraLocalPosition =
            transform.InverseTransformPoint(
                _viewCamera.transform.position
            );


        // Сохраняем исходное положение Rig относительно игрока.

        _baseOffset = transform.position - target.position;

        _baseRotation = transform.rotation;

        _lastTargetPosition = target.position;


        _currentYaw = 0f;

        _initialized = true;


        CameraManager.Instance?.RegisterCamera(this);


        Debug.Log(
            $"[CameraFollow] Initialized: {gameObject.name}",
            this
        );

        Debug.Log(
            $"[CameraFollow] Actual Camera: {_viewCamera.name}, " +
            $"Local offset: {_viewCameraLocalPosition}",
            this
        );
    }


    // =========================================
    // CAMERA RELATIVE MOVEMENT
    // =========================================

    public Vector3 GetCameraRelativeDirection(Vector2 input)
    {
        if (input.sqrMagnitude < 0.0001f)
            return Vector3.zero;


        Transform view = _viewCamera != null
            ? _viewCamera.transform
            : transform;


        // Горизонтальное направление взгляда камеры.

        Vector3 forward =
            Vector3.ProjectOnPlane(
                view.forward,
                Vector3.up
            );


        if (forward.sqrMagnitude < 0.0001f)
        {
            forward =
                Vector3.ProjectOnPlane(
                    transform.forward,
                    Vector3.up
                );
        }


        forward.Normalize();


        // Правое направление относительно камеры.

        Vector3 right =
            Vector3.Cross(Vector3.up, forward).normalized;


        // Преобразуем WASD в мировое направление,
        // ориентируясь на текущий поворот камеры.

        Vector3 direction =
            right * input.x +
            forward * input.y;


        if (direction.sqrMagnitude < 0.0001f)
            return Vector3.zero;


        return direction.normalized;
    }


    // =========================================
    // CAMERA ROTATION
    // =========================================

    public void RotateBy(float deltaAngle)
    {
        if (!CanRotateByInput)
            return;


        _currentYaw = Mathf.Clamp(_currentYaw + deltaAngle, -maxRotAngle, maxRotAngle);
    }


    // =========================================
    // UPDATE
    // =========================================

    private void LateUpdate()
    {
        if (!_initialized)
        {
            InitializeCamera();

            if (!_initialized)
                return;
        }


        if (target == null || _viewCamera == null)
            return;


        UpdateLookAhead();

        UpdateCameraTransform();
    }


    // =========================================
    // LOOK AHEAD
    // =========================================

    private void UpdateLookAhead()
    {
        Vector3 movement =
            target.position - _lastTargetPosition;

        movement.y = 0f;

        _lastTargetPosition = target.position;


        if (movement.sqrMagnitude > 0.000001f)
        {
            _desiredLook =
                movement.normalized * lookAhead;

            _idleTime = 0f;
        }
        else
        {
            _idleTime += Time.deltaTime;

            if (_idleTime >= lookAheadHoldTime)
            {
                _desiredLook = Vector3.zero;
            }
        }


        _currentLookAhead = Vector3.SmoothDamp(
            _currentLookAhead,
            _desiredLook,
            ref _lookAheadVelocity,
            lookAheadSmooth
        );
    }


    // =========================================
    // UPDATE CAMERA TRANSFORM
    // =========================================

    private void UpdateCameraTransform()
    {
        Quaternion yawRotation =
            Quaternion.AngleAxis(
                _currentYaw,
                Vector3.up
            );


        Quaternion desiredRotation =
            yawRotation * _baseRotation;


        Vector3 desiredRigPosition =
            target.position +
            yawRotation * _baseOffset +
            _currentLookAhead;


        // Рассчитываем положение настоящей камеры,
        // учитывая её локальное смещение внутри Camera Rig.

        Vector3 scaledCameraLocalPosition =
            Vector3.Scale(
                _viewCameraLocalPosition,
                transform.lossyScale
            );


        Vector3 desiredCameraPosition =
            desiredRigPosition +
            desiredRotation * scaledCameraLocalPosition;


        bool obstructed = false;


        // Проверяем стену до реального Main Camera.

        if (useObstructionAvoidance &&
            obstructionMask.value != 0)
        {
            Vector3 focusPoint =
                target.position +
                Vector3.up * collisionProbeHeight;


            Vector3 safeCameraPosition =
                CheckObstruction(
                    focusPoint,
                    desiredCameraPosition,
                    out obstructed
                );


            // Корректируем положение всего Camera Rig,
            // чтобы настоящая камера оказалась перед стеной.

            Vector3 cameraCorrection =
                safeCameraPosition - desiredCameraPosition;


            desiredRigPosition += cameraCorrection;


            Debug.DrawLine(
                focusPoint,
                desiredCameraPosition,
                obstructed ? Color.red : Color.green
            );
        }


        transform.rotation = desiredRotation;


        float selectedSmoothTime = obstructed
            ? obstructionSmoothTime
            : smoothTime;


        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredRigPosition,
            ref _positionVelocity,
            selectedSmoothTime
        );
    }


    // =========================================
    // OBSTRUCTION DETECTION
    // =========================================

    private Vector3 CheckObstruction(
        Vector3 origin,
        Vector3 desiredCameraPosition,
        out bool obstructed)
    {
        obstructed = false;


        Vector3 direction =
            desiredCameraPosition - origin;

        float distance = direction.magnitude;


        if (distance <= 0.01f)
            return desiredCameraPosition;


        direction.Normalize();


        if (Physics.SphereCast(
            origin,
            cameraCollisionRadius,
            direction,
            out RaycastHit hit,
            distance,
            obstructionMask,
            QueryTriggerInteraction.Ignore
        ))
        {
            obstructed = true;


            // Размещаем камеру непосредственно перед препятствием.
            // Не используем прежнее жёсткое ограничение 0.8:
            // при близкой стене камера должна иметь возможность
            // приблизиться ещё сильнее.

            float safeDistance = Mathf.Max(
                0.05f,
                hit.distance - wallPadding
            );


            safeDistance = Mathf.Min(
                safeDistance,
                distance
            );


            Vector3 safePosition =
                origin + direction * safeDistance;


            Debug.DrawLine(
                origin,
                hit.point,
                Color.red
            );


            return safePosition;
        }


        // Стены нет. Камера возвращается
        // в исходное положение плавно через SmoothDamp.

        return desiredCameraPosition;
    }


    // =========================================
    // DEBUG
    // =========================================

    private void OnDrawGizmosSelected()
    {
        if (target == null)
            return;


        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            target.position +
            Vector3.up * collisionProbeHeight,
            cameraCollisionRadius
        );
    }


    private void OnValidate()
    {
        smoothTime = Mathf.Max(0.01f, smoothTime);

        lookAheadSmooth =
            Mathf.Max(0.01f, lookAheadSmooth);

        cameraCollisionRadius =
            Mathf.Max(0.05f, cameraCollisionRadius);

        obstructionSmoothTime =
            Mathf.Max(0.01f, obstructionSmoothTime);

        maxRotAngle = Mathf.Clamp(maxRotAngle, 0f, 180f);
    }
}