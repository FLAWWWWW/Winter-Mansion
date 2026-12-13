using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class DialogueBubble : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_Text label;
    [Tooltip("The bubble's background graphic. Defaults to the Image/Graphic on this object.")]
    [SerializeField] private Graphic background;

    [System.Serializable]
    public class BubbleStyle
    {
        public Sprite backgroundSprite;
        public Color backgroundColor = new Color(1f, 1f, 1f, 0.95f);
        public Color textColor = Color.black;

        [Tooltip("Horizontal shift in pixels from the stack's centre. Negative = left, positive = right.")]
        public float horizontalOffset;
    }

    [Header("Speaker Styles")]
    [SerializeField] private BubbleStyle npcStyle = new BubbleStyle
    {
        backgroundColor = new Color(1f, 1f, 1f, 0.95f),
        textColor = Color.black,
        horizontalOffset = -50f
    };

    [SerializeField] private BubbleStyle playerStyle = new BubbleStyle
    {
        backgroundColor = new Color(0.78f, 0.9f, 1f, 0.95f),
        textColor = Color.black,
        horizontalOffset = 50f
    };

    [Header("Sizing")]
    [SerializeField] private float minWidth = 80f;
    [SerializeField] private float maxWidth = 360f;
    [Tooltip("Space between the bubble edge and the text (x = left/right, y = top/bottom).")]
    [SerializeField] private Vector2 padding = new Vector2(20f, 14f);

    [Header("Aspect Ratio")]
    [Tooltip("Keep the bubble at a fixed width:height ratio (e.g. to match the bubble sprite).")]
    [SerializeField] private bool keepAspectRatio = true;
    [Tooltip("Width:height ratio. 593:306 matches the bubble sprite; 2:1 also works.")]
    [SerializeField] private Vector2 aspectRatio = new Vector2(593f, 306f);
    [Tooltip("With a fixed ratio, the bubble may grow past Max Width if the text would not fit otherwise.")]
    [SerializeField] private float absoluteMaxWidth = 900f;

    [Header("Extra Space")]
    [Tooltip("Extra room on top of the size the text needs, in pixels (x = width, y = height). " +
             "With Keep Aspect Ratio only x is used — height follows the ratio.")]
    [SerializeField] private Vector2 extraSpace = new Vector2(30f, 20f);
    [Tooltip("Extra room as a fraction of the needed size: 0.1 = 10% bigger.")]
    [SerializeField, Range(0f, 1f)] private float extraSpacePercent = 0.1f;

    [Header("Animation")]
    [SerializeField] private float appearDuration = 0.15f;
    [SerializeField] private float fadeOutDuration = 0.35f;
    [Tooltip("How snappily the bubble moves up when a newer bubble arrives. Higher = faster.")]
    [SerializeField] private float riseSharpness = 14f;
    [Tooltip("New bubbles start this many pixels below their spot and float up into it.")]
    [SerializeField] private float spawnDropDistance = 30f;

    private RectTransform rect;
    private CanvasGroup group;
    private bool initialized;

    private float height;
    private float horizontalOffset;
    private float offsetY;
    private float targetOffsetY;
    private float appearT;
    private float leaveT;

    private int totalChars;
    private float visibleChars;
    private float charsPerSecond;

    public bool IsTyping { get; private set; }
    public bool IsLeaving { get; private set; }
    public bool IsFinished { get; private set; }
    public float Height => height;
    public DialogueSpeakerType Speaker { get; private set; }
    public float Width => rect != null ? rect.sizeDelta.x : 0f;
    public float HorizontalOffset => horizontalOffset;

    private void EnsureInit()
    {
        if (initialized) return;
        initialized = true;

        rect = (RectTransform)transform;
        group = GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        if (background == null) background = GetComponent<Graphic>();

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0f);

        if (label == null)
        {
            Debug.LogError("DialogueBubble: 'label' (TMP_Text) is not assigned.", this);
            return;
        }

        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = padding;
        labelRect.offsetMax = -padding;
    }

    public void Show(string text, float typewriterCharsPerSecond)
    {
        Show(text, typewriterCharsPerSecond, DialogueSpeakerType.NPC);
    }

    public void Show(string text, float typewriterCharsPerSecond, DialogueSpeakerType speaker)
    {
        EnsureInit();

        Speaker = speaker;
        BubbleStyle style = speaker == DialogueSpeakerType.Player ? playerStyle : npcStyle;
        horizontalOffset = style.horizontalOffset;
        if (background != null) background.color = style.backgroundColor;
        if (background is Image img && style.backgroundSprite != null)
            img.sprite = style.backgroundSprite;
        if (label != null) label.color = style.textColor;

        IsLeaving = false;
        IsFinished = false;
        appearT = 0f;
        leaveT = 0f;

        label.text = text;
        label.maxVisibleCharacters = int.MaxValue;

        // Size the bubble to the full text up front so it doesn't grow while typing.
        float width;

        if (keepAspectRatio && aspectRatio.x > 0f && aspectRatio.y > 0f)
        {
            width = FitWidthForAspect(text);
            width = width * (1f + extraSpacePercent) + extraSpace.x;
            height = width * aspectRatio.y / aspectRatio.x;
        }
        else
        {
            float maxTextWidth = Mathf.Max(1f, maxWidth - padding.x * 2f);
            Vector2 preferred = label.GetPreferredValues(text, maxTextWidth, 0f);
            width = Mathf.Clamp(preferred.x + padding.x * 2f, minWidth, maxWidth);
            height = preferred.y + padding.y * 2f;

            width = width * (1f + extraSpacePercent) + extraSpace.x;
            height = height * (1f + extraSpacePercent) + extraSpace.y;
        }

        rect.sizeDelta = new Vector2(width, height);

        label.ForceMeshUpdate();
        totalChars = label.textInfo.characterCount;

        charsPerSecond = typewriterCharsPerSecond;
        if (charsPerSecond > 0f && totalChars > 0)
        {
            IsTyping = true;
            visibleChars = 0f;
            label.maxVisibleCharacters = 0;
        }
        else
        {
            IsTyping = false;
        }

        offsetY = -spawnDropDistance;
        targetOffsetY = 0f;
        ApplyVisuals(1f);
    }

    // Smallest width (>= minWidth) at which the text fits inside a box
    // of the fixed aspect ratio. Binary search: wider box = fewer lines = text fits better.
    private float FitWidthForAspect(string text)
    {
        float ratio = aspectRatio.y / aspectRatio.x; // height per 1 px of width

        bool Fits(float w)
        {
            float textWidth = Mathf.Max(1f, w - padding.x * 2f);
            float textHeight = label.GetPreferredValues(text, textWidth, 0f).y;
            return textHeight + padding.y * 2f <= w * ratio;
        }

        float lo = minWidth;
        float hi = Mathf.Max(minWidth, maxWidth);

        if (Fits(lo)) return lo;

        // Doesn't fit even at maxWidth — allow growing up to absoluteMaxWidth.
        if (!Fits(hi))
        {
            hi = Mathf.Max(hi, absoluteMaxWidth);
            if (!Fits(hi)) return hi;
        }

        for (int i = 0; i < 12; i++)
        {
            float mid = (lo + hi) * 0.5f;
            if (Fits(mid)) hi = mid;
            else lo = mid;
        }

        return hi;
    }

    //Reveal the whole line immediately
    public void CompleteTyping()
    {
        IsTyping = false;
        label.maxVisibleCharacters = int.MaxValue;
    }

    //start fading out. The bubble reports IsFinished once it is invisible
    public void Dismiss()
    {
        if (IsLeaving) return;
        IsLeaving = true;
        leaveT = 0f;
        if (IsTyping) CompleteTyping();
    }

    public void SetTargetOffset(float y)
    {
        targetOffsetY = y;
    }

    public void SetPosition(Vector2 basePosition)
    {
        rect.anchoredPosition = basePosition + new Vector2(horizontalOffset, offsetY);
    }

    public void SetOffscreen()
    {
        rect.anchoredPosition = new Vector2(-10000f, -10000f);
    }

    public void Tick(float dt)
    {
        offsetY = Mathf.Lerp(offsetY, targetOffsetY, 1f - Mathf.Exp(-riseSharpness * dt));

        if (IsTyping)
        {
            visibleChars += charsPerSecond * dt;
            int shown = Mathf.FloorToInt(visibleChars);
            if (shown >= totalChars) CompleteTyping();
            else label.maxVisibleCharacters = shown;
        }

        appearT = appearDuration > 0f ? Mathf.MoveTowards(appearT, 1f, dt / appearDuration) : 1f;

        float fade = 1f;
        if (IsLeaving)
        {
            leaveT += fadeOutDuration > 0f ? dt / fadeOutDuration : 1f;
            fade = 1f - Mathf.Clamp01(leaveT);
            if (leaveT >= 1f) IsFinished = true;
        }

        ApplyVisuals(fade);
    }

    private void ApplyVisuals(float fade)
    {
        float ease = 1f - (1f - appearT) * (1f - appearT);
        group.alpha = Mathf.Min(ease, fade);

        float scale = Mathf.Lerp(0.85f, 1f, ease);
        rect.localScale = new Vector3(scale, scale, 1f);
    }
}