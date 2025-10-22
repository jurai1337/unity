using UnityEngine;

[RequireComponent(typeof(Renderer))]
public class CarColorRandomizer : MonoBehaviour
{
    [ColorUsage(true, true)] public Color[] palette; // put your car colors here
    public int materialIndex = 0;                   // submesh index to tint
    public bool deterministic = true;
    public int seedOffset = 0;

    // URP Lit uses _BaseColor; Built-in Standard uses _Color.
    [SerializeField] string colorProperty = "_BaseColor";

    static MaterialPropertyBlock _mpb; // reuse to avoid allocs
    int _picked = -1;

    void Awake() { Apply(); }
    void OnEnable() { Apply(); }

    void Apply()
    {
        if (palette == null || palette.Length == 0) return;
        if (_mpb == null) _mpb = new MaterialPropertyBlock();

        if (_picked < 0)
        {
            _picked = deterministic ? StablePick(palette.Length) : Random.Range(0, palette.Length);
        }

        var r = GetComponent<Renderer>();
        if (!r) return;

        // read, set, write property block for just this submesh
        r.GetPropertyBlock(_mpb, materialIndex);
        _mpb.SetColor(colorProperty, palette[_picked]);
        r.SetPropertyBlock(_mpb, materialIndex);
    }

    int StablePick(int count)
    {
        unchecked
        {
            int h = seedOffset;
            var t = transform;
            h = h * 486187739 + t.GetInstanceID();
            h = h * 16777619 + t.GetSiblingIndex();
            h ^= Mathf.RoundToInt(t.position.sqrMagnitude * 1000f);
            if (h < 0) h = -h;
            return h % count;
        }
    }
}
