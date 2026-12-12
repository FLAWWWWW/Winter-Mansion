
using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Controls the cinematic camera movement when the player
/// interacts with the clock puzzle.
///
/// Attach this component to the actual Main Camera object,
/// not to the Camera Follow parent object.
/// </summary>
[DisallowMultipleComponent]
public class ClockCameraTransition : MonoBehaviour
{
    [Header("Camera Target")]

    [SerializeField]
    private Transform _clockCameraPoint;

    [SerializeField]
    private GameObject _clockPanel;


    [Header("Movement Duration")]

    [SerializeField, Min(0.1f)]
    private float _focusDuration = 1.4f;

    [SerializeField, Min(0.1f)]
    private float _returnDuration = 1.1f;


    [Header("Camera Zoom")]

    [SerializeField, Range(20f, 70f)]
    private float _focusFieldOfView = 48f;


    [Header("Movement Curve")]

    [SerializeField]
    private AnimationCurve _movementCurve =
        AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);


    private Camera _camera;

    private CameraFollow _cameraFollow;

    private bool _cameraFollowWasEnabled;

    private Vector3 _savedLocalPosition;

    private Quaternion _savedLocalRotation;

    private float _savedFieldOfView;

    private InputMode _savedInputMode;

    private bool _hadInputMode;

    private bool _isMoving;

    private bool _isFocused;

    private bool _waitingForPanelClose;

    private bool _panelWasOpened;

    private Coroutine _movementCoroutine;


    public bool IsBusy => _isMoving || _isFocused;


    // =========================================
    // INITIALIZATION
    // =========================================

    private void Awake()
    {
        // This script must be attached to the real Camera.
        _camera = GetComponent<Camera>();

        if (_camera == null)
        {
            Debug.LogError(
                "ClockCameraTransition must be attached " +
                "to an object with a Camera component!",
                this
            );
        }

        // CameraFollow is located on the parent object.
        // We temporarily disable it during the cinematic.
        _cameraFollow = GetComponentInParent<CameraFollow>();

        if (_clockCameraPoint == null)
        {
            Debug.LogWarning(
                "ClockCameraPoint has not been assigned.",
                this
            );
        }

        if (_clockPanel == null)
        {
            Debug.LogWarning(
                "ClockPanel has not been assigned.",
                this
            );
        }
    }


    // =========================================
    // UPDATE
    // =========================================

    private void Update()
    {
        if (!_isFocused ||
            _isMoving ||
            !_waitingForPanelClose ||
            _clockPanel == null)
        {
            return;
        }

        // Remember that the puzzle UI has been opened.
        if (_clockPanel.activeInHierarchy)
        {
            _panelWasOpened = true;
        }
        // When it closes, return the camera.
        else if (_panelWasOpened)
        {
            BeginReturnToPlayer();
        }
    }


    // =========================================
    // FOCUS ON CLOCK
    // =========================================

    public bool FocusOnClock(Action onArrived)
    {
        if (IsBusy)
            return false;

        if (_camera == null ||
            _clockCameraPoint == null ||
            _clockPanel == null)
        {
            Debug.LogError(
                "Clock camera transition has missing references!",
                this
            );

            return false;
        }

        if (_clockCameraPoint == transform ||
            _clockCameraPoint.IsChildOf(transform))
        {
            Debug.LogError(
                "ClockCameraPoint cannot be a child of Main Camera!",
                this
            );

            return false;
        }


        // Save the original camera transform.
        // We save LOCAL values so they can be restored exactly.

        _savedLocalPosition = transform.localPosition;

        _savedLocalRotation = transform.localRotation;

        _savedFieldOfView = _camera.fieldOfView;


        // Save the current input mode.
        if (InputModeController.Instance != null)
        {
            _hadInputMode = true;

            _savedInputMode =
                InputModeController.Instance.Mode;

            // Prevent player movement during the cinematic.
            InputModeController.Instance.SetMode(
                InputMode.Locked
            );
        }
        else
        {
            _hadInputMode = false;
        }


        // Temporarily stop CameraFollow.
        // The parent camera rig remains in its current position.

        if (_cameraFollow != null)
        {
            _cameraFollowWasEnabled = _cameraFollow.enabled;

            _cameraFollow.enabled = false;
        }


        _isMoving = true;

        _isFocused = true;

        _waitingForPanelClose = false;

        _panelWasOpened = false;


        // Start the cinematic movement.
        _movementCoroutine = StartCoroutine(
            MoveToClock(onArrived)
        );

        return true;
    }


    // =========================================
    // MOVE TO CLOCK
    // =========================================

    private IEnumerator MoveToClock(Action onArrived)
    {
        Vector3 startPosition = transform.position;

        Quaternion startRotation = transform.rotation;

        float startFov = _camera.fieldOfView;


        Vector3 targetPosition = _clockCameraPoint.position;

        Quaternion targetRotation = _clockCameraPoint.rotation;


        yield return AnimateCamera(
            startPosition,
            targetPosition,
            startRotation,
            targetRotation,
            startFov,
            _focusFieldOfView,
            _focusDuration
        );


        // Set the final position exactly.
        transform.position = targetPosition;

        transform.rotation = targetRotation;

        _camera.fieldOfView = _focusFieldOfView;


        _isMoving = false;

        _waitingForPanelClose = true;

        _movementCoroutine = null;


        Debug.Log("Clock camera focus completed.");


        // Open the existing clock puzzle.
        onArrived?.Invoke();


        // ClockPuzzle activates its panel synchronously.
        // Check whether it actually opened.

        _panelWasOpened =
            _clockPanel != null &&
            _clockPanel.activeInHierarchy;


        // If the puzzle failed to open, do not leave
        // the camera stuck in the cinematic position.

        if (!_panelWasOpened)
        {
            Debug.LogWarning(
                "ClockPanel did not open. Returning camera."
            );

            BeginReturnToPlayer();
        }
    }


    // =========================================
    // RETURN TO PLAYER
    // =========================================

    private void BeginReturnToPlayer()
    {
        if (!_isFocused || _isMoving)
            return;

        _isMoving = true;

        _waitingForPanelClose = false;

        _movementCoroutine = StartCoroutine(
            ReturnToPlayerRoutine()
        );
    }


    private IEnumerator ReturnToPlayerRoutine()
    {
        // Convert the saved local position back to world space.
        // The CameraFollow parent has remained stationary
        // throughout the cinematic.

        Vector3 targetPosition = transform.parent != null
            ? transform.parent.TransformPoint(_savedLocalPosition)
            : _savedLocalPosition;

        Quaternion targetRotation = transform.parent != null
            ? transform.parent.rotation * _savedLocalRotation
            : _savedLocalRotation;


        Vector3 startPosition = transform.position;

        Quaternion startRotation = transform.rotation;

        float startFov = _camera.fieldOfView;


        yield return AnimateCamera(
            startPosition,
            targetPosition,
            startRotation,
            targetRotation,
            startFov,
            _savedFieldOfView,
            _returnDuration
        );


        // Restore exact original local transform.

        transform.localPosition = _savedLocalPosition;

        transform.localRotation = _savedLocalRotation;

        _camera.fieldOfView = _savedFieldOfView;


        // Restore the original CameraFollow state.

        if (_cameraFollow != null)
        {
            _cameraFollow.enabled = _cameraFollowWasEnabled;
        }


        // Restore the input mode that existed before
        // the cinematic started.

        if (_hadInputMode &&
            InputModeController.Instance != null)
        {
            InputModeController.Instance.SetMode(
                _savedInputMode
            );
        }


        _isMoving = false;

        _isFocused = false;

        _waitingForPanelClose = false;

        _panelWasOpened = false;

        _movementCoroutine = null;


        Debug.Log("Clock camera returned to player.");
    }


    // =========================================
    // CAMERA ANIMATION
    // =========================================

    private IEnumerator AnimateCamera(
        Vector3 startPosition,
        Vector3 targetPosition,
        Quaternion startRotation,
        Quaternion targetRotation,
        float startFov,
        float targetFov,
        float duration)
    {
        float elapsed = 0f;

        if (duration <= 0f)
        {
            transform.position = targetPosition;

            transform.rotation = targetRotation;

            _camera.fieldOfView = targetFov;

            yield break;
        }


        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            float curveValue = _movementCurve != null
                ? Mathf.Clamp01(_movementCurve.Evaluate(t))
                : Mathf.SmoothStep(0f, 1f, t);


            transform.position = Vector3.Lerp(
                startPosition,
                targetPosition,
                curveValue
            );

            transform.rotation = Quaternion.Slerp(
                startRotation,
                targetRotation,
                curveValue
            );

            _camera.fieldOfView = Mathf.Lerp(
                startFov,
                targetFov,
                curveValue
            );

            yield return null;
        }


        transform.position = targetPosition;

        transform.rotation = targetRotation;

        _camera.fieldOfView = targetFov;
    }
}
