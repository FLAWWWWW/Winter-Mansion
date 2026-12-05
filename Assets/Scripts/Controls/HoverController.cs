using UnityEngine;
using System.Collections.Generic;

public class HoverController : MonoBehaviour
{
    [SerializeField] private Material outlineMaterial;

    // кто что хочет обвести
    private readonly Dictionary<object, HashSet<Renderer>> wantedByOwner = new Dictionary<object, HashSet<Renderer>>();
    // что обведено сейчас: рендерер -> его оригинальные материалы
    private readonly Dictionary<Renderer, Material[]> outlined = new Dictionary<Renderer, Material[]>();

    public void SetOutlines(object owner, IEnumerable<GameObject> targets)
    {
        HashSet<Renderer> set = new HashSet<Renderer>();
        foreach (GameObject t in targets)
        {
            if (t == null) continue;
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>(false))
            {
                if (r.enabled)
                    set.Add(r);
            }
        }
        wantedByOwner[owner] = set;
        Refresh();
    }

    public void ClearOutlines(object owner)
    {
        if (wantedByOwner.Remove(owner)) Refresh();
    }

    private void Refresh()
    {
        // всё, что нужно хотя бы одному владельцу
        HashSet<Renderer> wanted = new HashSet<Renderer>();
        foreach (var set in wantedByOwner.Values) wanted.UnionWith(set);

        // снять лишние
        List<Renderer> toRemove = new List<Renderer>();
        foreach (Renderer r in outlined.Keys)
            if (!wanted.Contains(r)) toRemove.Add(r);
        foreach (Renderer r in toRemove)
        {
            if (r != null) r.sharedMaterials = outlined[r];
            outlined.Remove(r);
        }

        // добавить недостающие
        foreach (Renderer r in wanted)
        {
            if (r == null || outlined.ContainsKey(r)) continue;

            Material[] orig = r.sharedMaterials;
            Material[] withOutline = new Material[orig.Length + 1];
            orig.CopyTo(withOutline, 0);
            withOutline[orig.Length] = outlineMaterial;
            r.sharedMaterials = withOutline;

            outlined[r] = orig;
        }
    }
}