using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// Комбинация стрелок над головой игрока (World Space Canvas).
/// Плавно появляется, подсвечивает уже правильно нажатые стрелки,
/// мигает красным при ошибке.
/// </summary>
public class TutorialComboHint : MonoBehaviour
{
    [Header("Follow")]
    [Tooltip("За кем следовать (игрок).")]
    [SerializeField] private Transform _followTarget;
    [SerializeField] private Vector3 _offset = new Vector3(0f, 2.2f, 0f);
    [Tooltip("Пусто = Camera.main.")]
    [SerializeField] private Camera _camera;

    [Header("UI")]
    [SerializeField] private CanvasGroup _group;
    [Tooltip("Контейнер для стрелок (лучше с Horizontal Layout Group).")]
    [SerializeField] private Transform _arrowContainer;

    [Header("Arrow Prefabs (можно взять те же, что в ArrowsUI)")]
    [SerializeField] private GameObject _arrowUp;
    [SerializeField] private GameObject _arrowDown;
    [SerializeField] private GameObject _arrowLeft;
    [SerializeField] private GameObject _arrowRight;

    [Header("Backdrop")]
    [Tooltip("Подложка под каждой стрелкой (растянута на весь размер стрелки).")]
    [SerializeField] private bool _useBackdrop = true;
    [SerializeField] private Color _backdropColor = Color.white;
    [Tooltip("Спрайт подложки (пусто — сплошной прямоугольник).")]
    [SerializeField] private Sprite _backdropSprite;

    [Header("Colors")]
    [SerializeField] private Color _pendingColor = new Color(0.8f, 0.8f, 0.8f, 1f);
    [SerializeField] private Color _doneColor = new Color(0.55f, 1f, 0.6f, 1f);
    [SerializeField] private Color _wrongColor = new Color(1f, 0.35f, 0.35f, 1f);

    [Header("Animation")]
    [SerializeField, Min(0f)] private float _fadeDuration = 0.6f;
    [SerializeField, Min(0f)] private float _wrongFlashTime = 0.6f;
    [SerializeField] private float _bobAmplitude = 0.05f;
    [SerializeField] private float _bobSpeed = 2f;

    [Header("World Space")]
    [Tooltip("Рисовать стрелки поверх стен/игрока (без проверки глубины).")]
    [SerializeField] private bool _alwaysOnTop = true;

    [Tooltip("Яркость стрелок в World Space (>1 — светятся в темноте, компенсирует тонмаппинг).")]
    [SerializeField, Min(0f)] private float _brightness = 2f;

    private Material _onTopMaterial;

    private readonly List<Graphic[]> _arrows = new List<Graphic[]>();
    private Coroutine _fadeRoutine;
    private Coroutine _flashRoutine;
    private int _progress;


    private void Awake()
    {
        if (_group == null)
            _group = GetComponent<CanvasGroup>();

        _group.alpha = 0f;
        _group.interactable = false;
        _group.blocksRaycasts = false;
    }


    private void LateUpdate()
    {
        Camera cam = _camera != null ? _camera : Camera.main;

        if (IsScreenSpace())
        {
            FollowOnScreen(cam);
            return;
        }

        if (_followTarget != null)
        {
            float bob = Mathf.Sin(Time.unscaledTime * _bobSpeed) * _bobAmplitude;
            transform.position = _followTarget.position + _offset + Vector3.up * bob;
        }

        // Всегда повернуты к камере.
        if (cam != null)
            transform.rotation = cam.transform.rotation;
    }


    // Экранный режим: объект лежит в Screen Space - Overlay Canvas
    // и ставится в точку экрана над головой игрока.
    // Такой UI рисуется поверх всего — темнота, стены и пост-эффекты на него не влияют.

    [Header("Screen Space Mode")]
    [Tooltip("Смещение в пикселях над точкой головы (только для Screen Space Canvas).")]
    [SerializeField] private float _screenBobPixels = 6f;

    private Canvas _canvas;

    private bool IsScreenSpace()
    {
        if (_canvas == null)
            _canvas = GetComponentInParent<Canvas>();

        return _canvas != null &&
               _canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay &&
               _canvas.rootCanvas.transform != transform;
    }

    private void FollowOnScreen(Camera cam)
    {
        if (_followTarget == null || cam == null)
            return;

        Vector3 screen = cam.WorldToScreenPoint(_followTarget.position + _offset);

        // За камерой — прячем.
        if (screen.z < 0f)
        {
            _group.alpha = 0f;
            return;
        }

        screen.z = 0f;
        screen.y += Mathf.Sin(Time.unscaledTime * _bobSpeed) * _screenBobPixels;

        transform.position = screen;
        transform.rotation = Quaternion.identity;
    }


    // =========================================
    // PUBLIC API
    // =========================================

    public void Show(IList<Direction> sequence)
    {
        Clear();

        foreach (Direction d in sequence)
        {
            GameObject prefab = GetPrefab(d);
            if (prefab == null) continue;

            Transform parent = _arrowContainer;
            Image backdrop = null;

            if (_useBackdrop)
            {
                parent = CreateSlot(prefab, out backdrop);
            }

            GameObject arrow = Instantiate(prefab, parent);

            if (_useBackdrop)
                Stretch(arrow.GetComponent<RectTransform>());

            Graphic[] graphics = arrow.GetComponentsInChildren<Graphic>(true);

            if (!IsScreenSpace())
            {
                foreach (Graphic g in graphics)
                    g.material = GetWorldMaterial();

                if (backdrop != null)
                    backdrop.material = GetWorldMaterial();
            }

            _arrows.Add(graphics);
        }

        SetProgress(0);
        StartFade(1f);
    }

    public void Hide()
    {
        StartFade(0f);
    }

    /// <summary>Сколько первых стрелок уже нажато правильно.</summary>
    public void SetProgress(int correctCount)
    {
        if (_flashRoutine != null)
        {
            StopCoroutine(_flashRoutine);
            _flashRoutine = null;
        }

        _progress = correctCount;

        for (int i = 0; i < _arrows.Count; i++)
            Tint(_arrows[i], i < correctCount ? _doneColor : _pendingColor);
    }

    /// <summary>Ошибка: все стрелки мигают красным, затем сброс.</summary>
    public void FlashWrong()
    {
        if (_flashRoutine != null)
            StopCoroutine(_flashRoutine);

        _flashRoutine = StartCoroutine(FlashWrongRoutine());
    }


    // =========================================
    // INTERNAL
    // =========================================

    private IEnumerator FlashWrongRoutine()
    {
        foreach (Graphic[] arrow in _arrows)
            Tint(arrow, _wrongColor);

        yield return new WaitForSecondsRealtime(_wrongFlashTime);

        _flashRoutine = null;
        SetProgress(0);
    }

    private void StartFade(float target)
    {
        if (_fadeRoutine != null)
            StopCoroutine(_fadeRoutine);

        _fadeRoutine = StartCoroutine(FadeRoutine(target));
    }

    private IEnumerator FadeRoutine(float target)
    {
        float start = _group.alpha;
        float elapsed = 0f;

        while (elapsed < _fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            _group.alpha = Mathf.SmoothStep(start, target, Mathf.Clamp01(elapsed / _fadeDuration));
            yield return null;
        }

        _group.alpha = target;

        if (target <= 0f)
            Clear();

        _fadeRoutine = null;
    }

    // Слот = обёртка размером со стрелку:
    //   Slot
    //    ├─ Backdrop (белый Image, якоря на весь слот, отступы 0) — рисуется первым, т.е. сзади
    //    └─ Arrow (префаб стрелки, тоже растянут на весь слот)
    private Transform CreateSlot(GameObject prefab, out Image backdrop)
    {
        RectTransform prefabRect = prefab.GetComponent<RectTransform>();
        Vector2 size = prefabRect != null ? prefabRect.sizeDelta : new Vector2(100f, 100f);

        GameObject slot = new GameObject("ArrowSlot", typeof(RectTransform), typeof(LayoutElement));
        slot.layer = _arrowContainer.gameObject.layer;

        RectTransform slotRect = slot.GetComponent<RectTransform>();
        slotRect.SetParent(_arrowContainer, false);
        slotRect.sizeDelta = size;

        LayoutElement layout = slot.GetComponent<LayoutElement>();
        layout.preferredWidth = 100f;
        layout.preferredHeight = 100f;

        GameObject bg = new GameObject("Backdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bg.layer = slot.layer;

        RectTransform bgRect = bg.GetComponent<RectTransform>();
        bgRect.SetParent(slotRect, false);
        Stretch(bgRect);

        backdrop = bg.GetComponent<Image>();
        backdrop.sprite = _backdropSprite;
        backdrop.color = _backdropColor;
        backdrop.raycastTarget = false;

        return slotRect;
    }

    // Якоря на весь родитель, все отступы 0.
    private static void Stretch(RectTransform rect)
    {
        if (rect == null) return;

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        rect.anchoredPosition3D = Vector3.zero;
    }

    private void Clear()
    {
        _arrows.Clear();

        if (_arrowContainer == null) return;

        foreach (Transform child in _arrowContainer)
            Destroy(child.gameObject);
    }

    // UI-материал для World Space:
    //  - без проверки глубины (не прячется за стенами и головой игрока),
    //  - с усилением яркости (_Color > 1), чтобы стрелки светились в темноте.
    private Material GetWorldMaterial()
    {
        if (_onTopMaterial == null)
        {
            _onTopMaterial = new Material(Canvas.GetDefaultCanvasMaterial());
            _onTopMaterial.name = "TutorialHint_World";

            if (_alwaysOnTop)
            {
                _onTopMaterial.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);
                _onTopMaterial.renderQueue = 4000;   // после всей прозрачной геометрии
            }

            _onTopMaterial.SetColor("_Color", new Color(_brightness, _brightness, _brightness, 1f));
        }

        return _onTopMaterial;
    }

    private void OnDestroy()
    {
        if (_onTopMaterial != null)
            Destroy(_onTopMaterial);
    }

    private static void Tint(Graphic[] graphics, Color color)
    {
        foreach (Graphic g in graphics)
            if (g != null) g.color = color;
    }

    private GameObject GetPrefab(Direction d)
    {
        switch (d)
        {
            case Direction.Up:    return _arrowUp;
            case Direction.Down:  return _arrowDown;
            case Direction.Left:  return _arrowLeft;
            case Direction.Right: return _arrowRight;
            default:              return null;
        }
    }
}
