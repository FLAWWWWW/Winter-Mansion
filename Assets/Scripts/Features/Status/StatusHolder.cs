
using System.Collections.Generic;
using UnityEngine;
using System;

public class StatusHolder : MonoBehaviour
{
    [SerializeField] private List<ActiveEffect> activeEffects = new();
    public IReadOnlyList<ActiveEffect> ActiveEffects => activeEffects;
    private float outOfCombatTimer = 0f;

    private EntityController entity;

    public event Action<ActiveEffect> OnEffectAdded, OnEffectRemoved;

    private void Awake()
    {
        entity = GetComponent<EntityController>();
    }

    private void Update()
    {
        // в бою эффекты тикают по ходам, а не по времени
        // без эффектов таймер стоит, чтобы первый эффект получил полные 6 секунд
        if (CombatManager.combatActive || activeEffects.Count == 0)
        {
            outOfCombatTimer = 0f;
            return;
        }

        outOfCombatTimer += Time.deltaTime;
        if (outOfCombatTimer < CombatManager.RoundDuration) return;

        outOfCombatTimer = 0f;
        TickTurnStart();
        if (entity.GetHealth() <= 0) return;   // яд убил, дальше тикать некому
        TickTurnEnd();
    }

    // Наложение эффекта
    public void Apply(StatusEffectData data, EntityController source)
    {
        if (data == null) return;

        // Проверяем, есть ли уже такой эффект
        ActiveEffect existingEffect = activeEffects.Find(
            effect => effect.data == data
        );

        if (existingEffect != null)
        {
            existingEffect.AddRounds();
            return;
        }

        // Создаём новый эффект
        ActiveEffect newEffect = new ActiveEffect(data, entity, source);

        activeEffects.Add(newEffect);

        data.OnApply(newEffect);
        OnEffectAdded?.Invoke(newEffect);

        // враждебный эффект на спокойного врага = нападение, начинается бой
        if (data.isHostile && entity is EnemyController enemy && entity.GetHealth() > 0)
            CombatManager.Instance.TryJoinCombat(enemy);
    }

    // Снятие конкретного эффекта
    public void Remove(ActiveEffect effect)
    {
        if (effect == null) return;

        if (activeEffects.Remove(effect))
        {
            effect.data.OnRemove(effect);
            OnEffectRemoved?.Invoke(effect);
        }
    }

    // Снятие эффекта, если его можно развеять
    public void RemoveDispellable(ActiveEffect effect)
    {
        if (effect == null) return;

        if (effect.CanBeRemoved())
        {
            Remove(effect);
        }
    }
    // Снятие всех эффектов
    public void RemoveAllDispellable()
    {
        foreach (var effect in activeEffects.ToArray())
            if (effect.CanBeRemoved()) Remove(effect);
    }

    // Проверка наличия определённого статуса
    public bool Has(StatusFlags flag)
    {
        foreach (var effect in activeEffects)
        {
            if ((effect.data.flags & flag) != 0)
            {
                return true;
            }
        }

        return false;
    }

    // Начало хода
    public void TickTurnStart()
    {
        ActiveEffect[] effects = activeEffects.ToArray();

        foreach (var effect in effects)
        {
            if (activeEffects.Contains(effect))
                effect.data.OnTurnStart(effect);
        }
    }

    // Конец хода
    public void TickTurnEnd()
    {
        ActiveEffect[] effects = activeEffects.ToArray();

        foreach (var effect in effects)
        {
            if (!activeEffects.Contains(effect))
                continue;

            effect.data.OnTurnEnd(effect);

            if (!activeEffects.Contains(effect))
                continue;

            effect.DropRounds();

            if (effect.roundsLeft <= 0)
                Remove(effect);
        }
    }
}