using UnityEngine;

///  - The Interactor already decides WHAT is in reach and WHEN the player may interact (it outlines the
///    object and stops working outside Explore mode). It now also calls Show(object) for the object in
///    reach, or Hide() when there is none. That is all the Interactor does for the prompt.
///  - This controller decides HOW it looks: where the icon goes and how it animates.
public class InteractionPromptController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RectTransform icon;
    [SerializeField] private Canvas canvas;
    [SerializeField] private Camera worldCamera;

    [Header("Placement")]
    [SerializeField] private Vector3 worldOffset = new Vector3(0f, 0.3f, 0f);

    [Header("Animation")]
    [SerializeField] private float popDuration = 0.12f;
    [SerializeField] private float bobHeight = 5f;
    [SerializeField] private float bobSpeed = 3f;

    private GameObject target;       // what the Interactor last asked us to point at
    private Collider targetCollider; // its collider, looked up once when the target changes (we need its bounds)
    private GameObject shownTarget;  // what the icon is currently shown for (used to restart the pop-in)
    private CanvasGroup group;
    private float popT;
    private RectTransform parentRect;   // the rect the icon lives in (this canvas)
    private Camera uiCamera;            // null for an Overlay root canvas, the canvas camera otherwise

    private void Reset()
    {
        canvas = GetComponent<Canvas>();
    }

    private void Awake()
    {
        if (canvas == null) canvas = GetComponentInParent<Canvas>();
        if (canvas == null) Debug.LogError("InteractionPromptController: no Canvas found. Put this component on a Canvas.", this);

        if (icon == null)
        {
            Debug.LogError("InteractionPromptController: 'icon' is not assigned.", this);
            return;
        }

        parentRect = icon.parent as RectTransform;
        if (parentRect == null) Debug.LogError("InteractionPromptController: the icon must be a child of a RectTransform.", this);

        // Anchor the icon to the parent's pivot, so anchoredPosition is measured from that same point.
        // (ScreenPointToLocalPointInRectangle returns the position relative to the parent's pivot.)
        Vector2 anchor = parentRect != null ? parentRect.pivot : new Vector2(0.5f, 0.5f);
        icon.anchorMin = anchor;
        icon.anchorMax = anchor;
        icon.pivot = new Vector2(0.5f, 0f);

        Canvas root = canvas != null ? canvas.rootCanvas : null;
        uiCamera = (root != null && root.renderMode != RenderMode.ScreenSpaceOverlay) ? root.worldCamera : null;

        group = icon.GetComponent<CanvasGroup>();
        if (group == null) group = icon.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        icon.gameObject.SetActive(false);
    }

    public void Show(GameObject newTarget)
    {
        // Called every frame, so only do the collider lookup when the target actually changes.
        if (newTarget == target) return;

        target = newTarget;
        targetCollider = newTarget != null ? newTarget.GetComponent<Collider>() : null;
    }

    public void Hide()
    {
        target = null;
        targetCollider = null;
    }

    private void LateUpdate()
    {
        if (icon == null || canvas == null) return;

        Camera cam = worldCamera != null ? worldCamera : Camera.main;

        // Work out where the icon should be, and whether it should be visible at all.
        bool visible = false;
        Vector3 screen = Vector3.zero;

        if (target != null && targetCollider != null && cam != null)
        {
            Vector3 world = TopCenter(targetCollider.bounds) + worldOffset;
            screen = cam.WorldToScreenPoint(world);
            visible = screen.z > 0f; // z < 0 means the point is behind the camera
        }

        if (!visible)
        {
            if (icon.gameObject.activeSelf) icon.gameObject.SetActive(false);
            shownTarget = null;
            return;
        }

        // First frame for this object: show the icon and restart the pop-in.
        if (!icon.gameObject.activeSelf || shownTarget != target)
        {
            icon.gameObject.SetActive(true);
            shownTarget = target;
            popT = 0f;
        }

        popT = popDuration > 0f ? Mathf.MoveTowards(popT, 1f, Time.unscaledDeltaTime / popDuration) : 1f;
        float ease = 1f - (1f - popT) * (1f - popT); // fast start, soft landing

        float bob = Mathf.Sin(Time.unscaledTime * bobSpeed) * bobHeight;

        if (parentRect == null ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, new Vector2(screen.x, screen.y), uiCamera, out Vector2 local))
            return;

        icon.anchoredPosition = local + new Vector2(0f, bob);
        icon.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, ease);
        group.alpha = ease;
    }

    // The middle of the top face of the collider: above an NPC's head, above a chest's lid, and so on.
    private static Vector3 TopCenter(Bounds bounds)
    {
        return new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
    }
}