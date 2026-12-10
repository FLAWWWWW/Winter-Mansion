using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum InputMode
{
    Explore,
    Music,
    Targeting,
    Locked
}


public class InputModeController : Singleton<InputModeController>
{
    public InputMode Mode { get; private set; }

    public event Action<InputMode> OnModeChanged;


    private InputActionMap mainMap;
    private InputActionMap musicMap;
    private InputActionMap targetingMap;


    // Ограничение доступных действий для туториала.
    private HashSet<string> allowedMainActions;

    private CombatManager _combatManager;


    public bool IsRestricted =>
        allowedMainActions != null;


    public bool IsActionAllowed(string actionName)
    {
        return allowedMainActions == null ||
               allowedMainActions.Contains(actionName);
    }


    protected override void Awake()
    {
        base.Awake();

        if (Instance != this)
            return;

        // InputActionAsset находится в Assets/Resources.
        InputActionAsset asset =
            Resources.Load<InputActionAsset>(
                "InputSystem_Actions"
            );

        if (asset == null)
        {
            Debug.LogError(
                "InputModeController: InputSystem_Actions not found."
            );

            return;
        }

        mainMap = asset.FindActionMap("Main", false);
        musicMap = asset.FindActionMap("Music", false);
        targetingMap = asset.FindActionMap("Target", false);

        if (mainMap == null)
            Debug.LogError("Main Action Map is missing.");

        SetMode(InputMode.Explore);
    }


    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }


    private void Start()
    {
        BindCombatManager();
    }

    private void Update()
    {
        if (_combatManager == null && CombatManager.Instance != null)
        {
            BindCombatManager();
        }
    }
    
    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;

        UnbindCombatManager();
    }


    // Вызывается после загрузки каждой новой сцены.
    private void HandleSceneLoaded(
        Scene scene,
        LoadSceneMode mode)
    {
        BindCombatManager();
    }


    // =========================================
    // COMBAT SUBSCRIPTION
    // =========================================

    private void BindCombatManager()
    {
        CombatManager manager = CombatManager.Instance;

        if (manager == _combatManager)
            return;

        UnbindCombatManager();

        _combatManager = manager;

        if (_combatManager == null)
            return;

        _combatManager.OnTurnStarted += HandleTurnStarted;

        _combatManager.OnCombatEnded += HandleCombatEnded;
    }


    private void UnbindCombatManager()
    {
        if (_combatManager == null)
            return;

        _combatManager.OnTurnStarted -= HandleTurnStarted;

        _combatManager.OnCombatEnded -= HandleCombatEnded;

        _combatManager = null;
    }


    private void HandleTurnStarted(Combatant combatant)
    {
        SetMode(
            combatant.isPlayer
                ? InputMode.Explore
                : InputMode.Locked
        );
    }


    private void HandleCombatEnded()
    {
        SetMode(InputMode.Explore);
    }


    // =========================================
    // ACTION RESTRICTIONS
    // =========================================

    public void SetRestriction(
        IEnumerable<string> allowedActions)
    {
        if (allowedActions == null)
        {
            ClearRestriction();
            return;
        }

        allowedMainActions =
            new HashSet<string>(allowedActions);

        SetMode(Mode);
    }


    public void ClearRestriction()
    {
        allowedMainActions = null;

        SetMode(Mode);
    }


    // =========================================
    // INPUT MODE
    // =========================================

    public void SetMode(InputMode mode)
    {
        Mode = mode;

        mainMap?.Disable();
        musicMap?.Disable();
        targetingMap?.Disable();

        switch (mode)
        {
            case InputMode.Explore:

                EnableMainMap();

                break;

            case InputMode.Music:

                musicMap?.Enable();

                break;

            case InputMode.Targeting:

                targetingMap?.Enable();

                break;

            case InputMode.Locked:

                // Все карты управления выключены.

                break;
        }

        OnModeChanged?.Invoke(mode);
    }


    private void EnableMainMap()
    {
        if (mainMap == null)
            return;

        mainMap.Enable();

        if (allowedMainActions == null)
            return;

        foreach (InputAction action in mainMap.actions)
        {
            if (!allowedMainActions.Contains(action.name))
                action.Disable();
        }
    }
}