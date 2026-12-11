using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Ограничение движения границами запечённого NavMesh.
/// Игрок не может выйти за пределы карты и скользит вдоль её края.
/// Если NavMesh рядом нет (сцена без сетки) — движение не ограничивается.
/// </summary>
public static class NavMeshBounds
{
    // Насколько далеко по вертикали искать сетку под объектом
    // (pivot игрока выше пола).
    private const float SampleDistance = 2.5f;

    // Отступ от края сетки, чтобы следующий шаг не начинался ровно на границе.
    private const float EdgeOffset = 0.02f;

    /// <summary>
    /// Куда реально можно переместиться из from в сторону to.
    /// Возвращает позицию с той же высотой, что у from.
    /// </summary>
    public static Vector3 ClampMove(Vector3 from, Vector3 to)
    {
        // Нет сетки рядом — ничего не ограничиваем.
        if (!NavMesh.SamplePosition(from, out NavMeshHit start, SampleDistance, NavMesh.AllAreas))
            return to;

        Vector3 startPos = start.position;
        Vector3 delta = to - from;
        delta.y = 0f;

        Vector3 target = startPos + delta;

        // Путь свободен.
        if (!NavMesh.Raycast(startPos, target, out NavMeshHit edge, NavMesh.AllAreas))
            return WithHeight(target, from.y);

        // Упёрлись в край — скользим вдоль него.
        Vector3 normal = edge.normal;
        normal.y = 0f;

        Vector3 stop = edge.position + (normal.sqrMagnitude > 0.0001f ? normal.normalized * EdgeOffset : Vector3.zero);

        Vector3 remaining = target - edge.position;
        Vector3 slide = normal.sqrMagnitude > 0.0001f
            ? Vector3.ProjectOnPlane(remaining, normal.normalized)
            : Vector3.zero;
        slide.y = 0f;

        if (slide.sqrMagnitude < 0.000001f)
            return WithHeight(stop, from.y);

        Vector3 slideTarget = stop + slide;

        if (NavMesh.Raycast(stop, slideTarget, out NavMeshHit slideHit, NavMesh.AllAreas))
            slideTarget = slideHit.position;

        return WithHeight(slideTarget, from.y);
    }

    private static Vector3 WithHeight(Vector3 p, float y)
    {
        p.y = y;
        return p;
    }
}
