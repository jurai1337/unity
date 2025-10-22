using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class CarMaterialRandomizer : MonoBehaviour
{
    public Material[] choices;
    public int materialIndex = 0;
    public bool deterministic = true;
    public int seedOffset = 0;

    int picked = -1;

    void Awake() { Apply(); }
    void OnEnable() { Apply(); }

    void Apply()
    {
        if (choices == null || choices.Length == 0) return;

        if (picked < 0)
            picked = deterministic ? StablePick(choices.Length) : Random.Range(0, choices.Length);

        var r = GetComponent<Renderer>();
        if (!r) return;

        var shared = r.sharedMaterials; // no per-instance clones
        if (materialIndex < 0 || materialIndex >= shared.Length) return;
        if (!choices[picked]) return;

        shared[materialIndex] = choices[picked];
        r.sharedMaterials = shared; // applies without breaking batching as badly as .materials
    }

    int StablePick(int n)
    {
        unchecked
        {
            int h = seedOffset;
            var t = transform;
            h = h * 486187739 + t.GetInstanceID();
            h = h * 16777619 + t.GetSiblingIndex();
            if (h < 0) h = -h;
            return h % n;
        }
    }
}
