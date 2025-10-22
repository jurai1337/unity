using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// Mobile-oriented fader: uses cached shared transparent variants to avoid per-spawn allocations.
public class TileSpawnFaderLite : MonoBehaviour
{
    [Tooltip("Fade time (seconds).")]
    public float fadeDuration = 0.5f;

    [Tooltip("Skip fading if spawned within this distance of the player (prevents start-of-game fading).")]
    public float minDistanceFromPlayer = 18f;

    [Tooltip("Treat materials that already render as Transparent/Cutout as 'skip'.")]
    public bool skipAlreadyTransparent = true;

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    static readonly int ColorProp = Shader.PropertyToID("_Color");
    static readonly int Surface = Shader.PropertyToID("_Surface"); // URP Lit: 0 Opaque, 1 Transparent

    // Global cache: original opaque -> transparent variant (shared)
    static readonly Dictionary<Material, Material> TransparentCache = new();

    Renderer[] renderers;
    // For restoring
    struct RendState { public Renderer r; public Material[] original; public int[] fadedSlots; }
    List<RendState> states = new();

    Transform player;

    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        // (Optional) find player once
        var m = FindObjectOfType<EndlessLevelGenerator>();
        if (m) player = m.player; // you have this reference in the generator already
    }

    public void BeginFade()
    {
        // Distance gate (prevents initial near-player fade)
        if (player && transform.position.z < player.position.z + minDistanceFromPlayer)
            return;

        StartCoroutine(FadeRoutine());
    }

    IEnumerator FadeRoutine()
    {
        Prepare();

        if (states.Count == 0)
            yield break;

        float t = 0f;
        while (t < fadeDuration)
        {
            float a = (fadeDuration <= 0f) ? 1f : t / fadeDuration;
            SetAlpha(a);
            t += Time.deltaTime;
            yield return null;
        }
        SetAlpha(1f);

        Restore();
    }

    void Prepare()
    {
        states.Clear();

        foreach (var r in renderers)
        {
            if (!r || !r.enabled) continue;

            var shared = r.sharedMaterials;
            if (shared == null || shared.Length == 0) continue;

            var swapped = (Material[])shared.Clone();
            List<int> fadedSlots = null;

            for (int i = 0; i < swapped.Length; i++)
            {
                var src = swapped[i];
                if (!src) continue;

                // Skip obviously transparent/cutout
                bool alreadyTransparent =
                    (src.HasProperty(Surface) && src.GetFloat(Surface) > 0.5f) ||
                    src.IsKeywordEnabled("_ALPHATEST_ON") ||
                    src.renderQueue > (int)RenderQueue.Geometry;

                if (skipAlreadyTransparent && alreadyTransparent)
                    continue;

                // Get cached transparent variant
                Material transVar;
                if (!TransparentCache.TryGetValue(src, out transVar) || !transVar)
                {
                    transVar = CreateTransparentVariant(src);
                    TransparentCache[src] = transVar;
                }

                swapped[i] = transVar;
                (fadedSlots ??= new List<int>()).Add(i);

                // set initial alpha = 0
                if (transVar.HasProperty(BaseColor))
                {
                    var c = transVar.GetColor(BaseColor); c.a = 0f; transVar.SetColor(BaseColor, c);
                }
                else if (transVar.HasProperty(ColorProp))
                {
                    var c = transVar.GetColor(ColorProp); c.a = 0f; transVar.SetColor(ColorProp, c);
                }
            }

            // Only assign if anything changed
            if (fadedSlots != null && fadedSlots.Count > 0)
            {
                r.sharedMaterials = swapped; // no instantiation; uses shared references
                states.Add(new RendState { r = r, original = shared, fadedSlots = fadedSlots.ToArray() });
            }
        }
    }

    static Material CreateTransparentVariant(Material src)
    {
        // Make a shared clone (not instance) so many tiles can reuse it
        var m = new Material(src);
        m.name = src.name + " (Fader_Transparent)";

        // URP Lit path
        if (m.HasProperty(Surface)) m.SetFloat(Surface, 1f); // Transparent
        m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        m.DisableKeyword("_ALPHATEST_ON");

        m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);

        if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
        m.renderQueue = (int)RenderQueue.Transparent;
        return m;
    }

    void SetAlpha(float a)
    {
        foreach (var s in states)
        {
            var mats = s.r.sharedMaterials;
            foreach (int slot in s.fadedSlots)
            {
                var m = mats[slot];
                if (!m) continue;

                if (m.HasProperty(BaseColor))
                {
                    var c = m.GetColor(BaseColor); c.a = a; m.SetColor(BaseColor, c);
                }
                else if (m.HasProperty(ColorProp))
                {
                    var c = m.GetColor(ColorProp); c.a = a; m.SetColor(ColorProp, c);
                }
            }
        }
    }

    void Restore()
    {
        // Put original opaque materials back (depth writes, queues, etc. restored in one go)
        foreach (var s in states)
        {
            if (s.r) s.r.sharedMaterials = s.original;
        }
        states.Clear();
    }
}
