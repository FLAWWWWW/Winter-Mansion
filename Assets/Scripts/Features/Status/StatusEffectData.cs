using UnityEngine;
using System;

[Flags]
public enum StatusFlags
{
    None = 0,
    SkipTurn = 1 << 0,
    CannotMove = 1 << 1,
    CannotCast = 1 << 2
}

[CreateAssetMenu(fileName = "NewStatus", menuName = "Status/Effect")]
public class StatusEffectData : ScriptableObject
{
    [Header("Effect Info")]
    public string effectName;
    public int durationRounds = 3;
    public Sprite icon;

    [Header("Properties")]
    public bool dispellable = true;
    public StatusFlags flags;
    public bool isHostile = true; // Враждебный ли эффект

    public void OnApply(ActiveEffect effect) { }

    public void OnTurnStart(ActiveEffect effect) { }

    public void OnTurnEnd(ActiveEffect effect) { }

    public void OnRemove(ActiveEffect effect) { }
}
