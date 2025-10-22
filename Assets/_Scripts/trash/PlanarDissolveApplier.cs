using UnityEngine;
using System.Collections.Generic;

public class PlanarDissolveApplier : MonoBehaviour
{
    static readonly int BaseMapID = Shader.PropertyToID("_BaseMap");
    static readonly int MainTexID = Shader.PropertyToID("_MainTex");
    static readonly int BaseColorID = Shader.PropertyToID("_BaseColor");
    static readonly int ColorID = Shader.PropertyToID("_Color");

    Material template;
    LayerMask mask;
    List<(Renderer r, Material[] originals)> swapped = new();

    public void Init(Material templateMat, LayerMask layerMask)
    {
        template = templateMat;
        mask = layerMask;
    }
    Texture FindSourceTexture(Material[] originals)
    {
        foreach (var m in originals)
        {
            if (!m) continue;
            if (m.HasProperty(BaseMapID))
            {
                var t = m.GetTexture(BaseMapID);
                if (t) return t;
            }
            if (m.HasProperty(MainTexID))
            {
                var t = m.GetTexture(MainTexID);
                if (t) return t;
            }
        }
        return null;
    }
    Color FindSourceColor(Material[] originals)
    {
        foreach (var m in originals)
        {
            if (!m) continue;
            if (m.HasProperty(BaseColorID)) return m.GetColor(BaseColorID);
            if (m.HasProperty(ColorID)) return m.GetColor(ColorID);
        }
        return Color.white;
    }

    public void ApplyTo(GameObject root)
    {
        if (!template) return;

        foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            // filter by layer if desired
            if (((1 << r.gameObject.layer) & mask.value) == 0) continue;

            // remember originals in case you want to revert later
            swapped.Add((r, r.sharedMaterials));

            // we’ll replace all submaterials with the dissolve material
            var newArray = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < newArray.Length; i++) newArray[i] = template;
            r.sharedMaterials = newArray;


            var block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);

            var originals = swapped[^1].originals;
            var tex = FindSourceTexture(originals);
            if (tex) block.SetTexture(BaseMapID, tex);

            var tint = FindSourceColor(originals);
            block.SetColor(BaseColorID, tint);

            r.SetPropertyBlock(block);
        }
    }

    // call this later if you want to restore originals (not strictly needed)
    public void RevertAll()
    {
        foreach (var pair in swapped)
        {
            if (pair.r) pair.r.sharedMaterials = pair.originals;
        }
        swapped.Clear();
    }
}
