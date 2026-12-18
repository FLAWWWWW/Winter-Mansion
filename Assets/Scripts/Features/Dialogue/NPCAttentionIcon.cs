using UnityEngine;

// Shows a "!" above an NPC while it has something NEW to say:
//  - a first conversation the player has never had, or
//  - a reaction to a world event it has not talked about yet.
// It does NOT show for the second/repeat variants, because those are not new.
// The icon is an ordinary object in the 3D world (a child of the NPC), turned to face the camera,
// so it needs no canvas and stays correct however the UI is organised.
[RequireComponent(typeof(NPCDialogue))]
public class NPCAttentionIcon : MonoBehaviour
{
    [Tooltip("The child object that shows the \"!\" (for example a TextMeshPro 3D text). Switched on and off by this script.")]
    [SerializeField] private Transform icon;

    [Tooltip("Camera the icon turns towards. Defaults to Camera.main.")]
    [SerializeField] private Camera worldCamera;

    [Tooltip("Hide the icon while this NPC's conversation is on screen.")]
    [SerializeField] private bool hideDuringDialogue = true;

    [Header("Bobbing")]
    [Tooltip("How far the icon moves up and down, in world units. 0 = no bobbing.")]
    [SerializeField] private float bobHeight = 0.05f;
    [SerializeField] private float bobSpeed = 3f;

    private NPCDialogue npc;
    private Vector3 worldOffset; // icon position minus NPC position, in WORLD space (so turning the NPC does not move it)

    private void Awake()
    {
        npc = GetComponent<NPCDialogue>();

        if (icon == null)
        {
            Debug.LogWarning("NPCAttentionIcon: 'icon' is not assigned.", this);
            return;
        }

        // Remember where you placed the icon relative to the NPC, measured in world space.
        // A local offset would swing around the NPC every time it turns to face the player.
        worldOffset = icon.position - transform.position;
        icon.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (icon == null) return;

        bool show = npc.HasSomethingNew;

        if (show && hideDuringDialogue)
        {
            DialogueManager manager = DialogueManager.Instance;
            if (manager != null && manager.IsActive) show = false;
        }

        if (icon.gameObject.activeSelf != show) icon.gameObject.SetActive(show);
    }

    // After everything has moved this frame (the NPC included), place the icon and turn it to face the camera.
    private void LateUpdate()
    {
        if (icon == null || !icon.gameObject.activeSelf) return;

        float bob = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        icon.position = transform.position + worldOffset + Vector3.up * bob;

        Camera cam = worldCamera != null ? worldCamera : Camera.main;
        if (cam != null) icon.rotation = cam.transform.rotation;
    }
}
