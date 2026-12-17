using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : EntityController
{
    private InputActionMap action_map_main;
    private InputAction move_action;
    [SerializeField] private float move_speed;

    private Rigidbody rb;
    private Vector2 moveInput;

    private Combatant myTurn;

    

    protected override void Awake()
    {
        base.Awake();
        rb = GetComponent<Rigidbody>();

        // Движение идёт в FixedUpdate (50 раз/с), а камера и анимация — каждый кадр.
        // Без интерполяции позиция меняется «ступеньками» и картинка дёргается.
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        var asset = Resources.Load<InputActionAsset>("InputSystem_Actions");

        action_map_main = asset.FindActionMap("Main");

        move_action = action_map_main.FindAction("Move");
    }

    void Start()
    {
        CombatManager.Instance.OnTurnStarted += HandleTurnStarted;
        CombatManager.Instance.OnTurnEnded += HandleTurnEnded;
    }

    void OnDestroy()
    {
        if (CombatManager.Instance == null) return;
        CombatManager.Instance.OnTurnStarted -= HandleTurnStarted;
        CombatManager.Instance.OnTurnEnded -= HandleTurnEnded;
    }

    void Update()   
    {
        moveInput = CanMove() ? move_action.ReadValue<Vector2>() : Vector2.zero;
    }
    void FixedUpdate()
    {
        if (moveInput == Vector2.zero) return;
        if (CombatManager.combatActive && myTurn == null) return;   // ход мог смениться между кадрами

        float distance = moveInput.magnitude * move_speed * Time.fixedDeltaTime;

        if (CombatManager.combatActive)
        {
            distance = Mathf.Min(distance, myTurn.remainingMovement);   // не дальше остатка
            if (distance <= 0f) return;
        }

        Vector3 dir;

        CameraFollow activeCamera = CameraManager.Instance != null ? CameraManager.Instance.ActiveCamera : null;

        if (activeCamera != null)
        {
            dir = activeCamera.GetCameraRelativeDirection(moveInput);
        }
        else
        {
            dir = new Vector3(moveInput.x, 0f, moveInput.y).normalized;
        }

        if (dir.sqrMagnitude < 0.0001f) return;
        // Не даём выйти за пределы карты (границы NavMesh).
        Vector3 desiredPosition = rb.position + dir * distance;

        Vector3 target = NavMeshBounds.ClampMove(rb.position, desiredPosition);
        
        if (CombatManager.combatActive)
        {
            // Списываем реально пройденное (у края карты — меньше).
            Vector3 moved = target - rb.position;
            moved.y = 0f;
            if (moved.sqrMagnitude > 0f)
                myTurn.UseMovement(moved.magnitude);
        }

        rb.MovePosition(target);
    }

    private bool CanMove()
    {
        if (!CombatManager.combatActive) return true;   // вне боя ходим свободно
        return myTurn != null && myTurn.CanMove;        // в бою только на своём ходу и если не запрещено
    }

    private void HandleTurnStarted(Combatant c)
    {
        if (c.isPlayer) myTurn = c;
    }

    private void HandleTurnEnded(Combatant c)
    {
        if (c.isPlayer) myTurn = null;
    }

    protected override void ProcessZeroHP()
    {
        if (GetHealth() <= 0)
        {
            if (DeathSequenceController.Instance != null)
            {
                DeathSequenceController.Instance.StartDeathSequence();
            }
            else
            {
                Debug.LogError("DeathControllSystem was not found in the scene");
            }
        }
    }
}
