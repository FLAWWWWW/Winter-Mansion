using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class CombatUI : MonoBehaviour
{
    [SerializeField] private GameObject combatUI;
    [SerializeField] private RectTransform cardsContainer;
    [SerializeField] private GameObject cardSlotPrefab;
    [SerializeField] private float dropStagger = 0.12f; // пауза между карточками
    [SerializeField] private RawImage actionIndicator;

    [Header("Action Indicator Textures")]
    [Tooltip("Действие доступно. Пусто — берётся текстура, которая стоит на Action Indicator в сцене.")]
    [SerializeField] private Texture actionAvailableTexture;
    [Tooltip("Действие потрачено. Пусто — вместо смены текстуры индикатор станет полупрозрачным.")]
    [SerializeField] private Texture actionUsedTexture;
    [SerializeField, Range(0f, 1f)] private float usedAlphaFallback = 0.5f;
    [SerializeField] private Slider movementSlider;
    [SerializeField] private Button endTurnButton;

    private Combatant playerCombatant;
    private readonly List<CombatCardView> cards = new List<CombatCardView>();
    
    [SerializeField] private CombatUIExitAnimator exitAnimator;

    private void Start()
    {
        // Изначальная текстура индикатора — та, что выставлена в сцене.
        if (actionAvailableTexture == null && actionIndicator != null)
            actionAvailableTexture = actionIndicator.texture;

        CombatManager.Instance.OnTurnStarted += HandleTurnStarted;
        CombatManager.Instance.OnTurnEnded += HandleTurnEnded;
        CombatManager.Instance.OnCombatStarted += HandleCombatStarted;
        CombatManager.Instance.OnCombatEnded += HandleCombatEnded;
        CombatManager.Instance.OnCombatantPending += HandleCombatantPending;
        CombatManager.Instance.OnPendingMerged += HandlePendingMerged;
        CombatManager.Instance.OnCombatantRemoved += HandleCombatantRemoved;

        endTurnButton.onClick.AddListener(() => CombatManager.Instance.EndTurn());
    }

    private void OnDestroy()
    {
        if (CombatManager.Instance == null) return;
        CombatManager.Instance.OnTurnStarted -= HandleTurnStarted;
        CombatManager.Instance.OnTurnEnded -= HandleTurnEnded;
        CombatManager.Instance.OnCombatStarted -= HandleCombatStarted;
        CombatManager.Instance.OnCombatEnded -= HandleCombatEnded;
        CombatManager.Instance.OnCombatantPending -= HandleCombatantPending;
        CombatManager.Instance.OnPendingMerged -= HandlePendingMerged;
        CombatManager.Instance.OnCombatantRemoved -= HandleCombatantRemoved;
    }

    private void HandleCombatStarted(IReadOnlyList<Combatant> order)
    {
        if (exitAnimator != null)
        {
            exitAnimator.CancelExit();
            exitAnimator.ResetVisuals();
        }
        combatUI.SetActive(true);
        ClearCards();

        for (int i = 0; i < order.Count; i++)
        {
            GameObject slot = Instantiate(cardSlotPrefab, cardsContainer);
            CombatCardView card = slot.GetComponentInChildren<CombatCardView>();
            card.Setup(order[i]);
            card.PlayDrop(i * dropStagger);
            cards.Add(card);
        }
    }

    private void HandleCombatEnded()
    {
        if (exitAnimator != null)
        {
            exitAnimator.PlayExit(cards, () =>
            {
                ClearCards();
                combatUI.SetActive(false);
            });
        }
        else
        {
            // Fallback if the animator is not assigned.
            ClearCards();
            combatUI.SetActive(false);
        }
    }

    private void HandleTurnStarted(Combatant c)
    {
        foreach (CombatCardView card in cards)
            card.SetTurnActive(card.Combatant == c);

        if (!c.isPlayer) return;

        playerCombatant = c;
        c.useActionEvent += UpdateUI;
        c.useMovementEvent += UpdateUI;

        actionIndicator.gameObject.SetActive(true);
        movementSlider.gameObject.SetActive(true);
        endTurnButton.gameObject.SetActive(true);

        UpdateUI();
    }

    private void HandleTurnEnded(Combatant c)
    {
        if (!c.isPlayer) return;

        c.useActionEvent -= UpdateUI;
        c.useMovementEvent -= UpdateUI;
        playerCombatant = null;

        actionIndicator.gameObject.SetActive(false);
        movementSlider.gameObject.SetActive(false);
        endTurnButton.gameObject.SetActive(false);
    }
    
    private void HandleCombatantPending(Combatant c)
    {
        GameObject slot = Instantiate(cardSlotPrefab, cardsContainer);
        CombatCardView card = slot.GetComponentInChildren<CombatCardView>();
        card.Setup(c);
        card.SetPending(true);   // серая
        card.PlayDrop(0f);       // падает сразу
        cards.Add(card);
    }

    private void HandlePendingMerged(IReadOnlyList<Combatant> order)
    {
        foreach (CombatCardView card in cards)
            card.SetPending(false);   // серые становятся цветными

        // расставляем слоты в порядке инициативы
        for (int i = 0; i < order.Count; i++)
        {
            CombatCardView card = cards.Find(x => x.Combatant == order[i]);
            if (card != null)
                card.transform.parent.SetSiblingIndex(i);
        }
    }
    private void HandleCombatantRemoved(Combatant c)
    {
        CombatCardView card = cards.Find(x => x.Combatant == c);

        if (card != null)
        {
            cards.Remove(card);
            StartCoroutine(RemoveCardWithAnimation(card));
        }
    }


    private IEnumerator RemoveCardWithAnimation(CombatCardView card)
    {
        if (card == null)
            yield break;

        CombatCardExitAnimator exitAnimator =
            card.GetComponent<CombatCardExitAnimator>();

        if (exitAnimator != null)
        {
            yield return exitAnimator.PlayExit(0f, 0.35f);
        }

        if (card != null)
        {
            Destroy(card.transform.parent.gameObject);
        }
    }

    private void UpdateUI()
    {
        if (playerCombatant == null) return;

        UpdateActionIndicator(playerCombatant.hasAction);

        movementSlider.value = playerCombatant.remainingMovement / Combatant.MovementPerTurn;
    }

    // Действие доступно — изначальная текстура; потрачено — текстура «использовано».
    // В начале следующего хода hasAction снова true (Combatant.ResetTurn),
    // и HandleTurnStarted → UpdateUI возвращает изначальную текстуру.
    private void UpdateActionIndicator(bool hasAction)
    {
        if (actionIndicator == null) return;

        Color col = actionIndicator.color;

        if (actionUsedTexture != null)
        {
            actionIndicator.texture = hasAction ? actionAvailableTexture : actionUsedTexture;
            col.a = 1f;
        }
        else
        {
            // Запасной вариант, если вторая текстура не назначена.
            actionIndicator.texture = actionAvailableTexture;
            col.a = hasAction ? 1f : usedAlphaFallback;
        }

        actionIndicator.color = col;
    }

    private void ClearCards()
    {
        foreach (CombatCardView card in cards)
            if (card != null) Destroy(card.transform.parent.gameObject);
        cards.Clear();
    }
}