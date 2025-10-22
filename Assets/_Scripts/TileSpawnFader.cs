using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fades a freshly spawned tile from transparent to opaque, then restores
/// materials to Opaque so you don't get transparency sorting issues.
/// Attach to the tile root or add dynamically on spawn.
/// </summary>
public class TileSpawnFader : MonoBehaviour
{
    [Tooltip("How long the fade from 0 to 1 alpha should take.")]
    public float fadeDuration = 0.6f;

    [Tooltip("Optional curve for the fade. Leave empty for linear.")]
    public AnimationCurve curve = AnimationCurve.Linear(0, 0, 1, 1);

    [Tooltip("Skip materials that already look transparent (e.g., glass, particles).")]
    public bool skipAlreadyTransparent = true;

    // Cache of original per-material state so we can restore at the end
    private class MatState
    {
        public Material mat;
        public bool hadBaseColor;
        public bool hadColor;
        public Color baseColor;
        public Color color;

        // URP Lit controls
        public bool hadSurfaceProp;
        public float surfaceBefore; // 0 = Opaque, 1 = Transparent
        public int renderQueueBefore;
        public bool hadZWrite;
        public float zwriteBefore;

        // Built-in-ish keywords/blend fallback
        public bool kwAlphaPremulBefore;
        public bool kwAlphaTestBefore;
        public int srcBlendBefore, dstBlendBefore;
    }

    private readonly List<MatState> _states = new();
    private readonly List<Renderer> _renderers = new();

    void Awake()
    {
        // Gather all MeshRenderers and SkinnedMeshRenderers
        GetComponentsInChildren(true, _renderers);
    }

    public void BeginFade()
    {
        StartCoroutine(FadeInCoroutine());
    }

    IEnumerator FadeInCoroutine()
    {
        if (_renderers.Count == 0) yield break;

        // Clone per-instance materials and set them to Transparent with alpha 0
        PrepareMaterialsForFade();

        float t = 0f;
        while (t < fadeDuration)
        {
            float k = (fadeDuration > 0f) ? t / fadeDuration : 1f;
            float a = curve != null ? curve.Evaluate(k) : k;
            SetAlphaOnAll(Mathf.Clamp01(a));
            t += Time.deltaTime;
            yield return null;
        }

        // Snap to fully opaque
        SetAlphaOnAll(1f);

        // Restore to Opaque pipeline settings so depth sorting is normal
        RestoreMaterialsAfterFade();
    }

    void PrepareMaterialsForFade()
    {
        _states.Clear();

        foreach (var r in _renderers)
        {
            if (!r || !r.enabled) continue;

            // Clone material instances (never touch sharedMaterial)
            var mats = r.materials;
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                if (!m) continue;

                // Optionally skip things that are already transparent / alpha-tested
                bool looksTransparent =
                    (m.HasProperty("_Surface") && m.GetFloat("_Surface") > 0.5f) ||   // URP Transparent
                    m.IsKeywordEnabled("_ALPHAPREMULTIPLY_ON") ||
                    m.IsKeywordEnabled("_ALPHATEST_ON") ||
                    m.renderQueue > 2500; // usually > Geometry = transparent/cutout

                if (skipAlreadyTransparent && looksTransparent)
                    continue;

                var s = new MatState { mat = m };

                // Cache colors
                if (m.HasProperty("_BaseColor"))
                {
                    s.hadBaseColor = true;
                    s.baseColor = m.GetColor("_BaseColor");
                }
                if (m.HasProperty("_Color"))
                {
                    s.hadColor = true;
                    s.color = m.GetColor("_Color");
                }

                // Cache URP  fallback props
                if (m.HasProperty("_Surface"))
                {
                    s.hadSurfaceProp = true;
                    s.surfaceBefore = m.GetFloat("_Surface");
                }
                s.renderQueueBefore = m.renderQueue;

                if (m.HasProperty("_ZWrite"))
                {
                    s.hadZWrite = true;
                    s.zwriteBefore = m.GetFloat("_ZWrite");
                }

                s.kwAlphaPremulBefore = m.IsKeywordEnabled("_ALPHAPREMULTIPLY_ON");
                s.kwAlphaTestBefore = m.IsKeywordEnabled("_ALPHATEST_ON");

                // F O R C E   T R A N S P A R E N T
                if (s.hadSurfaceProp) m.SetFloat("_Surface", 1f); // 1 = Transparent (URP Lit)
                m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                m.DisableKeyword("_ALPHATEST_ON");

                // Blend fallback for non-URP or custom shaders
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);

                // Depth write off for classic transparency
                if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);

                // Transparent queue
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

                // Set initial alpha = 0
                if (s.hadBaseColor)
                {
                    var c = s.baseColor; c.a = 0f; m.SetColor("_BaseColor", c);
                }
                if (s.hadColor)
                {
                    var c = s.color; c.a = 0f; m.SetColor("_Color", c);
                }

                _states.Add(s);
            }

            // Reassign (not strictly necessary after r.materials access, but explicit is nice)
            r.materials = mats;
        }
    }

    void SetAlphaOnAll(float a)
    {
        for (int i = 0; i < _states.Count; i++)
        {
            var s = _states[i];
            var m = s.mat;
            if (!m) continue;

            if (s.hadBaseColor)
            {
                var c = m.GetColor("_BaseColor");
                c.a = a;
                m.SetColor("_BaseColor", c);
            }
            if (s.hadColor)
            {
                var c = m.GetColor("_Color");
                c.a = a;
                m.SetColor("_Color", c);
            }
        }
    }

    void RestoreMaterialsAfterFade()
    {
        for (int i = 0; i < _states.Count; i++)
        {
            var s = _states[i];
            var m = s.mat;
            if (!m) continue;

            // Restore colors (ensure a = 1)
            if (s.hadBaseColor)
            {
                var c = s.baseColor; c.a = 1f; m.SetColor("_BaseColor", c);
            }
            if (s.hadColor)
            {
                var c = s.color; c.a = 1f; m.SetColor("_Color", c);
            }

            // Back to Opaque
            if (s.hadSurfaceProp) m.SetFloat("_Surface", 0f); // 0 = Opaque
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            if (s.kwAlphaTestBefore) m.EnableKeyword("_ALPHATEST_ON"); else m.DisableKeyword("_ALPHATEST_ON");

            // Restore ZWrite if we had it
            if (s.hadZWrite) m.SetFloat("_ZWrite", s.zwriteBefore);

            // Restore render queue
            m.renderQueue = s.renderQueueBefore >= 0 ? s.renderQueueBefore : -1;

            // Reasonable default opaque blend fallback (One, Zero)
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
        }

        _states.Clear();
    }
}
