using UnityEngine;

/// Optional companion to NPCDialogue (add it to the same object). When a conversation starts:
///  - the player walks to a spot to the right of the NPC, as seen on screen, and
///  - the NPC turns to face the player.

/// This script moves the player's transform directly, like the PlayerController does. The player's own
/// input is already locked for the whole dialogue by DialogueInputLock, so the two never fight.
public class NPCTalkApproach : MonoBehaviour
{
    [Header("Player position")]
    [Tooltip("Walk the player to a spot next to the NPC when the conversation starts. " +
             "Off = the player just stays where they are (and only turns to face the NPC).")]
    [SerializeField] private bool movePlayerToSpot = false;
    [Tooltip("How far to the right of the NPC (as seen on screen) the player stands, in world units.")]
    [SerializeField] private float sideDistance = 1.5f;
    [Tooltip("How fast the player walks to the spot, in world units per second.")]
    [SerializeField] private float walkSpeed = 3f;

    [Header("NPC facing")]
    [SerializeField] private bool npcFacesPlayer = true;
    [Tooltip("How fast the NPC turns, in degrees per second.")]
    [SerializeField] private float turnSpeed = 360f;

    [Header("Camera")]
    [Tooltip("Camera that defines 'right'. Defaults to Camera.main.")]
    [SerializeField] private Camera worldCamera;

    private Transform player;
    private Rigidbody playerBody;
    private bool walking;

    private const float ArriveDistance = 0.02f;
    private const float ArriveAngle = 1f;

    public void Begin(Transform playerTransform)
    {
        if (playerTransform == null) return;

        // The Interactor may be on a child — move the player's root (the one with the Rigidbody).
        playerBody = playerTransform.GetComponentInParent<Rigidbody>();
        player = playerBody != null ? playerBody.transform : playerTransform;

        walking = movePlayerToSpot;
    }

    public void End()
    {
        player = null;
        playerBody = null;
        walking = false;
    }

    private void Update()
    {
        if (player == null) return; // not in a conversation (or the player was destroyed)

        // Without a Rigidbody the transform can be moved every frame.
        if (walking && playerBody == null) WalkPlayerToSpot(Time.deltaTime);
        if (npcFacesPlayer) TurnTowardsPlayer();
    }

    // The player has an interpolated Rigidbody: moving its transform directly fights the physics
    // (the body snaps back every step, the player never arrives and keeps "walking" on the spot).
    // So with a Rigidbody we move it in FixedUpdate through MovePosition, like PlayerController does.
    private void FixedUpdate()
    {
        if (player == null || !walking || playerBody == null) return;

        WalkPlayerToSpot(Time.fixedDeltaTime);
    }

    // Moves the player along a circle around the NPC: the angle swings towards the "right of the NPC"
    // direction while the distance eases to sideDistance. Both advance at the same time and at walkSpeed.
    private void WalkPlayerToSpot(float dt)
    {
        Vector3 current = playerBody != null ? playerBody.position : player.position;

        Vector3 center = transform.position;
        Vector3 offset = current - center;
        offset.y = 0f;

        float radius = offset.magnitude;
        float angle = Mathf.Atan2(offset.z, offset.x) * Mathf.Rad2Deg;

        Vector3 right = ScreenRight();
        float targetAngle = Mathf.Atan2(right.z, right.x) * Mathf.Rad2Deg;

        float step = walkSpeed * dt;
        radius = Mathf.MoveTowards(radius, sideDistance, step);

        // Distance along the circle = radius * angle, so the angle step is step / radius (in radians).
        float angleStep = (step / Mathf.Max(radius, 0.3f)) * Mathf.Rad2Deg;
        angle = Mathf.MoveTowardsAngle(angle, targetAngle, angleStep);

        float radians = angle * Mathf.Deg2Rad;
        Vector3 newOffset = new Vector3(Mathf.Cos(radians), 0f, Mathf.Sin(radians)) * radius;

        // Only the ground position changes, so the player keeps whatever height they have.
        Vector3 next = new Vector3(center.x + newOffset.x, current.y, center.z + newOffset.z);

        if (playerBody != null) playerBody.MovePosition(next);
        else player.position = next;

        bool arrived = Mathf.Abs(radius - sideDistance) < ArriveDistance
                       && Mathf.Abs(Mathf.DeltaAngle(angle, targetAngle)) < ArriveAngle;
        if (arrived) walking = false;
    }

    private void TurnTowardsPlayer()
    {
        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f; // turn left and right only, never tilt
        if (toPlayer.sqrMagnitude < 0.0001f) return;

        Quaternion target = Quaternion.LookRotation(toPlayer);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
    }

    // The camera's "right" flattened onto the ground, so it points along the floor as the player sees it.
    private Vector3 ScreenRight()
    {
        Camera cam = worldCamera != null ? worldCamera : Camera.main;
        Vector3 right = cam != null ? Vector3.ProjectOnPlane(cam.transform.right, Vector3.up) : Vector3.right;
        return right.sqrMagnitude > 0.0001f ? right.normalized : Vector3.right;
    }

    // Shows the talking spot in the Scene view while the NPC is selected, to help tune 'Side Distance'.
    private void OnDrawGizmosSelected()
    {
        Vector3 spot = transform.position + ScreenRight() * sideDistance;

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(transform.position, spot);
        Gizmos.DrawWireSphere(spot, 0.25f);
    }
}
