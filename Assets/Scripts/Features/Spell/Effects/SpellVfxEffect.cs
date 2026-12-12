using UnityEngine;

public abstract class SpellVfxEffect : MonoBehaviour
{
    protected const float CasterHeight = 0.6f;
    protected const float TargetHeight = 0.2f;

    protected static Color Tint(SpellData spell, Color fallback)
    {
        return spell.visualTint.a > 0.01f ? VfxKit.WithAlpha(spell.visualTint, 1f) : fallback;
    }

    protected static Vector3 CasterPoint(EntityController caster, TargetInfo target)
    {
        return caster != null ? caster.transform.position + Vector3.up * CasterHeight : target.position;
    }

    protected static Vector3 TargetPoint(TargetInfo target)
    {
        return target.enemy != null ? target.enemy.transform.position + Vector3.up * TargetHeight : target.position;
    }

    protected static float EaseOut(float t)
    {
        return 1f - (1f - t) * (1f - t);
    }

    protected static float EaseIn(float t)
    {
        return t * t;
    }
}
