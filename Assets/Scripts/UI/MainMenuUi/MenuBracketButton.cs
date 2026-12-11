using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class MenuBracketButton : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler,
    ISelectHandler, IDeselectHandler
{
    [Header("Visual References")]
    [SerializeField] private TMP_Text _label;
    [SerializeField] private TMP_Text _leftBracket;
    [SerializeField] private TMP_Text _rightBracket;

    [Header("Colors")]
    [SerializeField] private Color _normalColor = new Color(0.78f, 0.75f, 0.69f, 1f);
    [SerializeField] private Color _selectedColor = new Color(0.96f, 0.89f, 0.75f, 1f);
    [SerializeField] private Color _bracketColor = new Color(0.91f, 0.83f, 0.68f, 1f);

    [Header("Button Image")]
    [Tooltip("Make the button Image an invisible hit area (for text buttons with brackets). " +
             "Ignored when Label is not assigned — then the Image stays visible.")]
    [SerializeField] private bool _hideButtonImage = true;

    [Header("Animation")]
    [SerializeField, Min(0.1f)] private float _fadeSpeed = 10f;
    [SerializeField] private float _bracketTravel = 10f;

    // Mouse hover and keyboard/gamepad selection are separate input modes.
    // This prevents the EventSystem's default selected button from staying highlighted
    // while the player is using the mouse.
    private static bool _pointerMode = true;

    private RectTransform _leftRect;
    private RectTransform _rightRect;
    private Vector2 _leftShown;
    private Vector2 _leftHidden;
    private Vector2 _rightShown;
    private Vector2 _rightHidden;

    private bool _pointerInside;
    private bool _selected;
    private float _visibility;

    public static void UsePointerMode()
    {
        _pointerMode = true;
    }

    public static void UseNavigationMode()
    {
        _pointerMode = false;
    }

    private void Awake()
    {
        if (_leftBracket != null)
        {
            _leftRect = _leftBracket.rectTransform;
            _leftShown = _leftRect.anchoredPosition;
            _leftHidden = _leftShown + Vector2.right * _bracketTravel;
            _leftBracket.raycastTarget = false;
            SetTextAlpha(_leftBracket, 0f);
            _leftRect.anchoredPosition = _leftHidden;
        }

        if (_rightBracket != null)
        {
            _rightRect = _rightBracket.rectTransform;
            _rightShown = _rightRect.anchoredPosition;
            _rightHidden = _rightShown + Vector2.left * _bracketTravel;
            _rightBracket.raycastTarget = false;
            SetTextAlpha(_rightBracket, 0f);
            _rightRect.anchoredPosition = _rightHidden;
        }

        if (_label != null)
        {
            _label.raycastTarget = false;
            _label.color = _normalColor;
        }

        // Text-style button (label + brackets): the Image is only an invisible hit area.
        // Image-style button (no label assigned): keep the Image visible,
        // otherwise the whole button becomes transparent.
        bool textStyle = _hideButtonImage && _label != null;

        Button button = GetComponent<Button>();
        Image image = GetComponent<Image>();

        if (textStyle)
        {
            button.transition = Selectable.Transition.None;

            if (image != null)
            {
                image.color = new Color(1f, 1f, 1f, 0f);
                image.raycastTarget = true;
                button.targetGraphic = image;
            }
        }
    }

    private void Update()
    {
        DetectInputMode();

        // In mouse mode, show brackets only while the pointer is over this button.
        // In keyboard/gamepad mode, show brackets only on the EventSystem selection.
        bool visible = _pointerMode ? _pointerInside : _selected;
        float target = visible ? 1f : 0f;

        _visibility = Mathf.MoveTowards(
            _visibility,
            target,
            Time.unscaledDeltaTime * _fadeSpeed
        );

        float eased = Mathf.SmoothStep(0f, 1f, _visibility);

        if (_leftBracket != null)
        {
            _leftRect.anchoredPosition = Vector2.Lerp(_leftHidden, _leftShown, eased);
            _leftBracket.color = _bracketColor;
            SetTextAlpha(_leftBracket, eased);
        }

        if (_rightBracket != null)
        {
            _rightRect.anchoredPosition = Vector2.Lerp(_rightHidden, _rightShown, eased);
            _rightBracket.color = _bracketColor;
            SetTextAlpha(_rightBracket, eased);
        }

        if (_label != null)
            _label.color = Color.Lerp(_normalColor, _selectedColor, eased);
    }

    private static void DetectInputMode()
    {
        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            Vector2 mouseDelta = mouse.delta.ReadValue();
            if (mouseDelta.sqrMagnitude > 0.01f || mouse.leftButton.wasPressedThisFrame)
                _pointerMode = true;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null &&
            (keyboard.upArrowKey.wasPressedThisFrame ||
             keyboard.downArrowKey.wasPressedThisFrame ||
             keyboard.leftArrowKey.wasPressedThisFrame ||
             keyboard.rightArrowKey.wasPressedThisFrame ||
             keyboard.wKey.wasPressedThisFrame ||
             keyboard.aKey.wasPressedThisFrame ||
             keyboard.sKey.wasPressedThisFrame ||
             keyboard.dKey.wasPressedThisFrame ||
             keyboard.enterKey.wasPressedThisFrame ||
             keyboard.numpadEnterKey.wasPressedThisFrame ||
             keyboard.spaceKey.wasPressedThisFrame))
        {
            _pointerMode = false;
        }

        Gamepad gamepad = Gamepad.current;
        if (gamepad != null)
        {
            Vector2 stick = gamepad.leftStick.ReadValue();
            bool navigationPressed =
                gamepad.dpad.up.wasPressedThisFrame ||
                gamepad.dpad.down.wasPressedThisFrame ||
                gamepad.dpad.left.wasPressedThisFrame ||
                gamepad.dpad.right.wasPressedThisFrame ||
                gamepad.buttonSouth.wasPressedThisFrame ||
                stick.sqrMagnitude > 0.25f;

            if (navigationPressed)
                _pointerMode = false;
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _pointerMode = true;
        _pointerInside = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _pointerInside = false;
    }

    public void OnSelect(BaseEventData eventData)
    {
        _selected = true;
    }

    public void OnDeselect(BaseEventData eventData)
    {
        _selected = false;
    }

    // Can be called by the menu controller before switching pages.
    // This explicitly removes stale hover/selection visuals even if the
    // EventSystem still remembers a button from the page being hidden.
    public void ResetVisualState()
    {
        _pointerInside = false;
        _selected = false;
        _visibility = 0f;

        if (_leftBracket != null && _leftRect != null)
        {
            _leftRect.anchoredPosition = _leftHidden;
            SetTextAlpha(_leftBracket, 0f);
        }

        if (_rightBracket != null && _rightRect != null)
        {
            _rightRect.anchoredPosition = _rightHidden;
            SetTextAlpha(_rightBracket, 0f);
        }

        if (_label != null)
            _label.color = _normalColor;
    }

    private void OnDisable()
    {
        ResetVisualState();
    }

    private static void SetTextAlpha(TMP_Text text, float alpha)
    {
        if (text == null) return;
        Color color = text.color;
        color.a = alpha;
        text.color = color;
    }
}
