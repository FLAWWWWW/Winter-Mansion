using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class TargetingPreview : MonoBehaviour
{
    [SerializeField] private int arcSegments = 24;
    [SerializeField] private float lineHeight = 0.05f;   // чуть выше пола, чтобы не мерцало
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color hitColor = Color.red;

    private LineRenderer line;

    private void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.loop = false;
        line.widthMultiplier = 0.08f;
        line.enabled = false;
    }

    public void ShowCone(Vector3 origin, float floorY, Vector3 direction, float range, float angle, bool hasTargets)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f) { Hide(); return; }
        direction.Normalize();

        origin.y = floorY + lineHeight;

        int count = arcSegments + 3;          // центр, дуга, возврат в центр
        line.positionCount = count;
        line.SetPosition(0, origin);

        float start = -angle / 2f;
        for (int i = 0; i <= arcSegments; i++)
        {
            float a = start + angle * i / arcSegments;
            Vector3 dir = Quaternion.Euler(0f, a, 0f) * direction;
            line.SetPosition(i + 1, origin + dir * range);
        }
        line.SetPosition(count - 1, origin);

        SetColor(hasTargets);
        line.enabled = true;
    }

    public void ShowCircle(Vector3 center, float floorY, float radius)
    {
        center.y = floorY + lineHeight;

        line.positionCount = arcSegments + 1;
        for (int i = 0; i <= arcSegments; i++)
        {
            float a = 2f * Mathf.PI * i / arcSegments;
            line.SetPosition(i, center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius);
        }

        SetColor(false);
        line.enabled = true;
    }

    public void Hide()
    {
        line.enabled = false;
    }

    private void SetColor(bool hit)
    {
        Color c = hit ? hitColor : normalColor;
        line.startColor = c;
        line.endColor = c;
    }
}