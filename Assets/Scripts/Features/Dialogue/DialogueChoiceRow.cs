using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum ChoiceIconPlacement
{
    LeftInside,
    RightOutside
}


// One selectable answer in the choice menu: a short preview with an arrow icon beside it.
public class DialogueChoiceRow : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Empty RectTransform the arrow icon prefab is placed in.")]
    [SerializeField] private RectTransform iconHolder;
    [SerializeField] private TMP_Text label;
    [Tooltip("Graphic tinted when this row is selected. Defaults to the Image on this object.")]
    [SerializeField] private Graphic highlight;

    [Header("Layout")]
    [SerializeField] private ChoiceIconPlacement iconPlacement = ChoiceIconPlacement.RightOutside;
    [SerializeField] private float iconSize = 36f;
    [Tooltip("Space between the arrow and the text. Only used by Left Inside.")]
    [SerializeField] private float iconTextGap = 12f;
    [Tooltip("Space between the menu's right edge and the arrow. Only used by Right Outside.")]
    [SerializeField] private float outsideIconGap = 20f;
    [Tooltip("Space between the row edge and its content (x = left/right, y = top/bottom).")]
    [SerializeField] private Vector2 padding = new Vector2(10f, 6f);

    [Header("Highlight")]
    [SerializeField] private Color normalColor = new Color(1f, 1f, 1f, 0f);
    [SerializeField] private Color selectedColor = new Color(1f, 0.92f, 0.5f, 0.9f);
    [Tooltip("The arrow grows by this factor while its row is selected. 1 = no change.")]
    [SerializeField] private float selectedIconScale = 1.2f;

    private RectTransform rect;
    private GameObject arrowInstance;
    private string preview = "";

    // The hold-to-confirm bar: a child Image that is created in code and grows from the left edge.
    private RectTransform fillRect;
    private Image fillImage;
    private bool highlighted;

    public Direction Direction { get; private set; }

    // 0 = empty, 1 = full (the key has been held long enough).
    public float HoldProgress { get; private set; }


    public float OutsideIconExtent => iconPlacement == ChoiceIconPlacement.RightOutside ? outsideIconGap + iconSize : 0f;

    private bool IconOutside => iconPlacement == ChoiceIconPlacement.RightOutside;

    private RectTransform Rect
    {
        get
        {
            if (rect == null) rect = (RectTransform)transform;
            return rect;
        }
    }


    public void Initialize(Direction direction, GameObject arrowPrefab)
    {
        Direction = direction;

        if (iconHolder == null || label == null)
        {
            Debug.LogError("DialogueChoiceRow: 'iconHolder' and 'label' must be assigned.", this);
            return;
        }

        if (highlight == null) highlight = GetComponent<Graphic>();

        iconHolder.sizeDelta = new Vector2(iconSize, iconSize);

        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false;

        if (arrowPrefab == null)
        {
            Debug.LogWarning($"DialogueChoiceRow: no arrow prefab assigned for {direction}.", this);
        }
        else
        {
            arrowInstance = Instantiate(arrowPrefab, iconHolder);

            // Stretch the arrow to fill the icon holder, whatever size the prefab was authored at.
            var arrowRect = arrowInstance.GetComponent<RectTransform>();
            if (arrowRect != null)
            {
                arrowRect.anchorMin = Vector2.zero;
                arrowRect.anchorMax = Vector2.one;
                arrowRect.offsetMin = Vector2.zero;
                arrowRect.offsetMax = Vector2.zero;
                arrowRect.localScale = Vector3.one;
            }

            foreach (Graphic graphic in arrowInstance.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = false;
        }

        CreateFill();
        SetHighlighted(false);
    }

    // Builds the progress bar as the first child, so it draws behind the text and the arrow.
    // Done in code so the row prefab does not need to change.
    private void CreateFill()
    {
        GameObject fillObject = new GameObject("HoldFill", typeof(RectTransform), typeof(Image));
        fillObject.transform.SetParent(transform, false);
        fillObject.transform.SetAsFirstSibling();

        fillRect = (RectTransform)fillObject.transform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(0f, 1f); // the right edge (anchorMax.x) is what grows
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        fillImage = fillObject.GetComponent<Image>();
        fillImage.raycastTarget = false;
        fillImage.color = selectedColor; // same yellow as the "selected" colour
        fillImage.enabled = false;
    }

    // progress 0..1: how much of the row is filled, and how much the arrow has grown.
    public void SetFill(float progress)
    {
        HoldProgress = Mathf.Clamp01(progress);

        if (fillRect != null)
        {
            fillRect.anchorMax = new Vector2(HoldProgress, 1f);
            fillImage.enabled = HoldProgress > 0f;
        }

        // The arrow swells while it is being held. A fully selected row keeps the scale SetHighlighted gave it.
        if (!highlighted && iconHolder != null)
            iconHolder.localScale = Vector3.one * Mathf.Lerp(1f, selectedIconScale, HoldProgress);
    }

    public void SetPreview(string text)
    {
        preview = text ?? "";
        if (label != null) label.text = preview;
    }

    public void SetHighlighted(bool isHighlighted)
    {
        highlighted = isHighlighted;

        if (highlight != null) highlight.color = highlighted ? selectedColor : normalColor;
        if (iconHolder != null) iconHolder.localScale = highlighted ? Vector3.one * selectedIconScale : Vector3.one;
    }

    public float GetPreferredWidth()
    {
        float textWidth = label.GetPreferredValues(preview).x;
        float iconSpace = IconOutside ? 0f : iconSize + iconTextGap;
        return padding.x * 2f + iconSpace + textWidth;
    }

    public float Layout(float width, Vector2 topLeft)
    {
        float leftInset = padding.x + (IconOutside ? 0f : iconSize + iconTextGap);
        float textWidth = Mathf.Max(1f, width - leftInset - padding.x);
        float textHeight = label.GetPreferredValues(preview, textWidth, 0f).y;

        // Rows are never shorter than the arrow, so stacked arrows can't overlap.
        float height = Mathf.Max(iconSize, textHeight) + padding.y * 2f;

        Rect.anchorMin = new Vector2(0f, 1f);
        Rect.anchorMax = new Vector2(0f, 1f);
        Rect.pivot = new Vector2(0f, 1f);
        Rect.anchoredPosition = new Vector2(topLeft.x, -topLeft.y);
        Rect.sizeDelta = new Vector2(width, height);

        // The arrow is centred on its holder so it scales around its middle when selected.
        iconHolder.pivot = new Vector2(0.5f, 0.5f);
        if (IconOutside)
        {
            iconHolder.anchorMin = new Vector2(1f, 0.5f);
            iconHolder.anchorMax = new Vector2(1f, 0.5f);
            iconHolder.anchoredPosition = new Vector2(outsideIconGap + iconSize * 0.5f, 0f);
        }
        else
        {
            iconHolder.anchorMin = new Vector2(0f, 0.5f);
            iconHolder.anchorMax = new Vector2(0f, 0.5f);
            iconHolder.anchoredPosition = new Vector2(padding.x + iconSize * 0.5f, 0f);
        }

        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(leftInset, padding.y);
        labelRect.offsetMax = new Vector2(-padding.x, -padding.y);

        return height;
    }
}