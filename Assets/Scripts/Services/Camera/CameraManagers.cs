using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-500)]
public class CameraManager : MonoBehaviour
{
    public static CameraManager Instance { get; private set; }
    
    //Camera povorot 
    [SerializeField, Min(1f)]  private float _rotationSpeed = 90f;
    [SerializeField]  private bool _requireExploreMode = true;
    private readonly List<CameraFollow> _registeredCameras = new List<CameraFollow>();
    private CameraFollow _activeCamera;
    public CameraFollow ActiveCamera => _activeCamera;
    //Inicializacia shtop rabotala
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("[CameraManager] Multiple CameraManagers found!", this);
            Destroy(this);
            return;
        }
        Instance = this;
        Debug.Log("[CameraManager] Initialized in Boot.");
    }


    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    //functia shtop camera povorativalas

    public void RegisterCamera(CameraFollow cameraFollow)
    {
        if (cameraFollow == null)
            return;


        _registeredCameras.Remove(cameraFollow);

        _registeredCameras.Add(cameraFollow);

        RefreshActiveCamera();


        Debug.Log(
            $"[CameraManager] Camera registered: {cameraFollow.name}"
        );
    }


    public void UnregisterCamera(CameraFollow cameraFollow)
    {
        if (cameraFollow == null)
            return;


        _registeredCameras.Remove(cameraFollow);

        RefreshActiveCamera();


        Debug.Log(
            $"[CameraManager] Camera unregistered: {cameraFollow.name}"
        );
    }


    private void RefreshActiveCamera()
    {
        _activeCamera = null;


        // Берём последнюю зарегистрированную активную камеру.
        // Это важно при переходе Level_2:
        // Stair отключается, Main включается.

        for (int i = _registeredCameras.Count - 1; i >= 0; i--)
        {
            CameraFollow candidate = _registeredCameras[i];


            if (candidate == null ||
                !candidate.isActiveAndEnabled)
            {
                _registeredCameras.RemoveAt(i);
                continue;
            }


            _activeCamera = candidate;
            return;
        }
    }


    // =========================================
    // INPUT
    // =========================================

    private void Update()
    {
        if (_activeCamera == null)
        {
            RefreshActiveCamera();
            return;
        }


        if (!_activeCamera.CanRotateByInput)
            return;


        // Во время кат-сцен, головоломок,
        // диалогов и блокировки управления камера
        // не должна реагировать на Q/E.

        if (_requireExploreMode &&
            InputModeController.Instance != null &&
            InputModeController.Instance.Mode != InputMode.Explore)
        {
            return;
        }


        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;


        float direction = 0f;


        // Q — поворот влево.

        if (keyboard.qKey.isPressed)
            direction -= 1f;


        // E — поворот вправо.

        if (keyboard.eKey.isPressed)
            direction += 1f;


        if (Mathf.Approximately(direction, 0f))
            return;


        float rotationDelta =
            direction * _rotationSpeed * Time.deltaTime;


        _activeCamera.RotateBy(rotationDelta);
    }
}