using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Визуал и анимация атаки врага (ближний выпад или дальний снаряд).
/// Вызывается из InCombatState в момент атаки; урон применяется через onImpact
/// в момент удара/попадания, чтобы сработала анимация получения урона у игрока.
/// </summary>
public static class EnemyAttackVfx
{
    private const float ChestHeight = 0.5f;
    private const float TurnDuration = 0.12f;
    private const float LungeDuration = 0.12f;
    private const float RecoverDuration = 0.16f;
    private const float ProjectileDuration = 0.32f;

    public static IEnumerator PlayAttack(EnemyController enemy, Transform target, Action onImpact)
    {
        if (enemy == null || target == null)
        {
            onImpact?.Invoke();
            yield break;
        }

        // Поворачиваем врага к игроку перед ударом.
        yield return FaceTarget(enemy.transform, target.position, TurnDuration);

        // Если на враге есть CharacterAnimator (3D-модель с Animator), запускаем триггер Cast.
        CharacterAnimator anim = enemy.GetComponent<CharacterAnimator>();
        if (anim != null)
            anim.PlayCast();
        if (enemy.AttackSound != null &&
            AudioSystem.Instance != null)
        {
            AudioSystem.Instance.PlaySfx(enemy.AttackSound);
        }

        if (enemy.ResolvedAttackStyle == EnemyAttackStyle.Ranged)
            yield return RangedAttack(enemy, target, onImpact);
        else
            yield return MeleeAttack(enemy, target, onImpact);
    }

    private static IEnumerator MeleeAttack(EnemyController enemy, Transform target, Action onImpact)
    {
        Transform visual = GetVisualTransform(enemy);
        Vector3 startLocalPos = visual.localPosition;

        Vector3 toTarget = target.position - enemy.transform.position;
        toTarget.y = 0f;
        Vector3 dir = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : enemy.transform.forward;

        float lungeDist = Mathf.Min(0.65f, Mathf.Max(0.25f, toTarget.magnitude * 0.4f));
        Vector3 worldLunge = dir * lungeDist;
        Vector3 localLunge = visual.parent != null
            ? visual.parent.InverseTransformVector(worldLunge)
            : worldLunge;
        Vector3 peakLocalPos = startLocalPos + localLunge;

        // Рывок вперёд к игроку.
        yield return MoveLocal(visual, startLocalPos, peakLocalPos, LungeDuration);

        if (enemy == null || target == null)
        {
            if (visual != null) visual.localPosition = startLocalPos;
            onImpact?.Invoke();
            yield break;
        }

        // Удар: вспышка, дуга взмаха и искры на игроке.
        SpawnMeleeImpactVfx(enemy.transform.position, target.position, dir, enemy.AttackVfxColor);
        onImpact?.Invoke();

        // Возврат в исходную позу.
        yield return MoveLocal(visual, peakLocalPos, startLocalPos, RecoverDuration);
    }

    private static IEnumerator RangedAttack(EnemyController enemy, Transform target, Action onImpact)
    {
        Transform visual = GetVisualTransform(enemy);
        Vector3 startLocalPos = visual.localPosition;

        Vector3 toTarget = target.position - enemy.transform.position;
        toTarget.y = 0f;
        Vector3 dir = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : enemy.transform.forward;

        // Небольшая отдача назад при выстреле.
        Vector3 worldRecoil = -dir * 0.2f;
        Vector3 localRecoil = visual.parent != null
            ? visual.parent.InverseTransformVector(worldRecoil)
            : worldRecoil;
        Vector3 recoilLocalPos = startLocalPos + localRecoil;

        Vector3 from = enemy.transform.position + Vector3.up * ChestHeight + dir * 0.35f;
        Vector3 to = target.position + Vector3.up * ChestHeight;
        Color color = enemy.AttackVfxColor;

        enemy.StartCoroutine(VfxKit.Flash(from, color, 3.5f, 3f, 0.25f));
        VfxKit.Orb orb = VfxKit.CreateOrb(from, color, 0.24f, 4f);

        float elapsed = 0f;
        while (elapsed < ProjectileDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / ProjectileDuration);

            if (orb.Root != null)
            {
                Vector3 pos = Vector3.Lerp(from, to, t);
                pos.y += Mathf.Sin(t * Mathf.PI) * 0.35f;
                orb.Root.transform.position = pos;
            }

            if (visual != null)
            {
                float recoilT = t < 0.25f ? t / 0.25f : Mathf.Max(0f, 1f - (t - 0.25f) / 0.35f);
                visual.localPosition = Vector3.Lerp(startLocalPos, recoilLocalPos, recoilT);
            }

            yield return null;
        }

        if (visual != null)
            visual.localPosition = startLocalPos;

        VfxKit.ReleaseOrb(orb);
        SpawnImpactBurst(to, color);
        if (enemy != null)
            enemy.StartCoroutine(VfxKit.Flash(to, color, 4.5f, 4f, 0.35f));

        onImpact?.Invoke();
    }

    private static void SpawnMeleeImpactVfx(Vector3 enemyPos, Vector3 targetPos, Vector3 dir, Color color)
    {
        Vector3 hitPos = targetPos + Vector3.up * ChestHeight;
        Vector3 ground = VfxKit.Ground(enemyPos);

        // Дуга взмаха на уровне пола.
        GameObject arcHolder = new GameObject("EnemyMeleeArc");
        LineRenderer arc = VfxKit.FlatLine("Slash", arcHolder.transform, 0.14f, color, 4f);
        VfxKit.SetArc(arc, ground + Vector3.up * 0.4f, dir, 1.1f, 110f, 18);
        UnityEngine.Object.Destroy(arcHolder, 0.22f);

        SpawnImpactBurst(hitPos, color);

        // Вспышка света в точке удара.
        GameObject flashHost = new GameObject("EnemyMeleeFlash");
        flashHost.transform.position = hitPos;
        Light light = flashHost.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = VfxKit.WithAlpha(color, 1f);
        light.range = 3.5f;
        light.intensity = 4f;
        light.shadows = LightShadows.None;
        UnityEngine.Object.Destroy(flashHost, 0.18f);
    }

    private static void SpawnImpactBurst(Vector3 hitPos, Color color)
    {
        ParticleSystem burst = VfxKit.Particles("EnemyHitBurst", hitPos, Quaternion.identity, 3.5f);
        ParticleSystem.MainModule main = burst.main;
        main.duration = 0.2f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
        main.startColor = new ParticleSystem.MinMaxGradient(Color.white, color);
        main.gravityModifier = 0.35f;
        VfxKit.Burst(burst, 24);
        ParticleSystem.ShapeModule shape = burst.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.15f;
        VfxKit.ColorOverLife(burst, Color.white, color);
        VfxKit.ShrinkOverLife(burst);
        VfxKit.PlayAndDestroy(burst);
    }

    private static Transform GetVisualTransform(EnemyController enemy)
    {
        if (enemy.transform.childCount > 0)
            return enemy.transform.GetChild(0);

        return enemy.transform;
    }

    private static IEnumerator FaceTarget(Transform self, Vector3 targetPos, float duration)
    {
        Vector3 toTarget = targetPos - self.position;
        toTarget.y = 0f;
        if (toTarget.sqrMagnitude < 0.0001f) yield break;

        Quaternion from = self.rotation;
        Quaternion to = Quaternion.LookRotation(toTarget.normalized, Vector3.up);

        float elapsed = 0f;
        while (elapsed < duration && self != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            self.rotation = Quaternion.Slerp(from, to, t);
            yield return null;
        }

        if (self != null)
            self.rotation = to;
    }

    private static IEnumerator MoveLocal(Transform target, Vector3 from, Vector3 to, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration && target != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            target.localPosition = Vector3.Lerp(from, to, t);
            yield return null;
        }

        if (target != null)
            target.localPosition = to;
    }
}
