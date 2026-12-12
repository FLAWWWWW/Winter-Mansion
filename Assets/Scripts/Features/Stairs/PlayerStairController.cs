using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class PlayerStairController : MonoBehaviour
{
    [SerializeField] private float move_speed = 5f;
    [SerializeField] private float up_event_cooldown = 4f;

    public UnityEvent onTryGoUp;   // "Ты чего лезешь обратно"
    public UnityEvent onFall;      // начать падение

    private InputActionMap action_map_main;
    private InputAction move_action;
    private Rigidbody rb;

    private float moveInput;
    private float startY;
    private float nextUpEventTime;
    private bool canMove = true;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        startY = rb.position.y;

        var asset = Resources.Load<InputActionAsset>("InputSystem_Actions");
        action_map_main = asset.FindActionMap("Stair");
        move_action = action_map_main.FindAction("Move");
    }

    void OnEnable()  { action_map_main.Enable(); }
    void OnDisable() { action_map_main.Disable(); }

    void Update()
    {
        float v = canMove ? move_action.ReadValue<Vector2>().y : 0f;
        moveInput = v;

        if (v > 0.5f && Time.time >= nextUpEventTime)
        {
            nextUpEventTime = Time.time + up_event_cooldown;
            onTryGoUp.Invoke();
        }
    }

    void FixedUpdate()
    {
        if (moveInput == 0f) return;

        float newY = rb.position.y + moveInput * move_speed * Time.fixedDeltaTime;
        newY = Mathf.Min(newY, startY); // выше стартовой точки не пускаем
        rb.MovePosition(new Vector3(rb.position.x, newY, rb.position.z));
    }

    void OnTriggerEnter(Collider other)
    {
        if (!canMove) return;
        if (other.GetComponent<StairFallTrigger>() == null) return;

        canMove = false;
        moveInput = 0f;
        onFall.Invoke();
    }
}