using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CombatCardView : MonoBehaviour
{
    [Header("CharSheets")]
    [SerializeField] private CharSheet _playerCharSheet;
    [SerializeField] private CharSheet _enemyCharSheet;
    
    [SerializeField] private RawImage background;
    [SerializeField] private CanvasGroup group;
    [SerializeField] private Color playerColor = new Color(0.2f, 0.2f, 0.8f);
    [SerializeField] private Color enemyColor = new Color(0.65f, 0.1f, 0.1f);
    [SerializeField] private Color pendingColor = new Color(0.5f, 0.5f, 0.5f);
    private Color baseColor;

    [Header("Падение")]
    [SerializeField] private float dropHeight = 400f;
    [SerializeField] private float dropDuration = 0.55f;

    [Header("Свой ход")]
    [SerializeField] private float activeOffsetY = -40f;
    [SerializeField] private float activeScale = 1.15f;
    [SerializeField] private float stateDuration = 0.2f;

    [Header("Статусы")]
    [SerializeField] private Transform statusContainer;
    [SerializeField] private GameObject statusIconPrefab;

    private StatusHolder statusHolder;
    private readonly Dictionary<ActiveEffect, GameObject> statusIcons = new Dictionary<ActiveEffect, GameObject>();

    public Combatant Combatant { get; private set; }

    private RectTransform rect;
    private RectTransform rectSlider;
    private Coroutine anim;
    private bool isDropping;
    private bool isTurnActive;

    [SerializeField] private Slider hpSlider;
    private EntityController entity;
    
    [SerializeField] private HealthBarAnimator healthBarAnimator;

    private void Awake()
    {
        rect = (RectTransform)transform;
        rectSlider = hpSlider.GetComponent<RectTransform>();
    }

    public void Setup(Combatant c)
    {
        Combatant = c;
        baseColor = c.isPlayer ? playerColor : enemyColor;
        background.color = Color.white;
        background.texture = (c.isPlayer ? _playerCharSheet : _enemyCharSheet).CharSheetTexture;
        hpSlider.fillRect.GetComponent<Image>().color = c.isPlayer ? playerColor : enemyColor;

        entity = c.GetComponent<EntityController>();
        entity.OnHealthChanged += UpdateHealth;
        UpdateHealth(entity.GetHealth(), entity.GetMaxHealth());   // начальное значение

        statusHolder = c.GetComponent<StatusHolder>();
        if (statusHolder != null)
        {
            statusHolder.OnEffectAdded += AddStatusIcon;
            statusHolder.OnEffectRemoved += RemoveStatusIcon;

            foreach (ActiveEffect e in statusHolder.ActiveEffects)   // эффекты, наложенные до боя
                AddStatusIcon(e);
        }
    }

    private void UpdateHealth(int current, int max)
    {
        if (healthBarAnimator != null)
        {
            healthBarAnimator.SetHealth(current, max);
        }
        else if (hpSlider != null)
        {
            hpSlider.value = max > 0
                ? current / (float)max
                : 0f;
        }
    }

    public void PlayDrop(float delay)
    {
        Restart(DropRoutine(delay));
    }

    public void SetTurnActive(bool active)
    {
        isTurnActive = active;
        if (!isDropping) Restart(StateRoutine()); // во время падения только запоминаем
    }

    public void SetPending(bool pending)
    {
        background.color = pending ? pendingColor : baseColor;
    }

    private void Restart(IEnumerator routine)
    {
        if (anim != null) StopCoroutine(anim);
        anim = StartCoroutine(routine);
    }

    private IEnumerator DropRoutine(float delay)
    {
        isDropping = true;
        rect.anchoredPosition = new Vector2(0f, dropHeight); // старт выше экрана
        rect.localScale = Vector3.one;
        group.alpha = 0f;

        yield return new WaitForSeconds(delay);

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / dropDuration;
            float e = EaseOutBack(Mathf.Clamp01(t));
            rect.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(dropHeight, 0f, e));
            group.alpha = Mathf.Clamp01(t * 4f);
            yield return null;
        }

        rect.anchoredPosition = Vector2.zero;
        group.alpha = 1f;
        isDropping = false;

        yield return StateRoutine(); // если сейчас её ход, сразу занять позицию
    }

    private IEnumerator StateRoutine()
    {
        Vector2 fromPos = rect.anchoredPosition;
        Vector3 fromScale = rect.localScale;
        Vector2 toPos = new Vector2(0f, isTurnActive ? activeOffsetY : 0f);
        Vector3 toScale = Vector3.one * (isTurnActive ? activeScale : 1f);

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / stateDuration;
            float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
            rect.anchoredPosition = Vector2.Lerp(fromPos, toPos, e);
            rect.localScale = Vector3.Lerp(fromScale, toScale, e);
            yield return null;
        }
    }

    // Слегка «перелетает» цель и возвращается, отсюда пружинистое падение
    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }

    private void AddStatusIcon(ActiveEffect effect)
    {
        if (effect.data.icon == null || statusIcons.ContainsKey(effect)) return;

        GameObject icon = Instantiate(statusIconPrefab, statusContainer);
        icon.GetComponent<Image>().sprite = effect.data.icon;
        statusIcons[effect] = icon;
    }

    private void RemoveStatusIcon(ActiveEffect effect)
    {
        if (statusIcons.TryGetValue(effect, out GameObject icon))
        {
            Destroy(icon);
            statusIcons.Remove(effect);
        }
    }

    private void OnDestroy()
    {
        if (entity != null) entity.OnHealthChanged -= UpdateHealth;
        if (statusHolder != null)
        {
            statusHolder.OnEffectAdded -= AddStatusIcon;
            statusHolder.OnEffectRemoved -= RemoveStatusIcon;
        }
    }
}