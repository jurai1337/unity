using UnityEngine;
#if UNITY_RENDER_PIPELINE_UNIVERSAL
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#endif
using System.Collections;

public class CameraFxPulse : MonoBehaviour
{
    public static CameraFxPulse Instance { get; private set; }
#if UNITY_RENDER_PIPELINE_UNIVERSAL
    public Volume volume;         // assign a global Volume in scene
    Vignette _vig; ChromaticAberration _ca;
#endif

    void Awake()
    {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
#if UNITY_RENDER_PIPELINE_UNIVERSAL
        if (volume && volume.profile)
        {
            volume.profile.TryGet(out _vig);
            volume.profile.TryGet(out _ca);
        }
#endif
    }

    public void Pulse(float strength = 0.6f, float time = 0.18f)
    {
#if UNITY_RENDER_PIPELINE_UNIVERSAL
        if (!_vig && !_ca) return;
        StopAllCoroutines();
        StartCoroutine(PulseCo(strength, time));
#endif
    }

#if UNITY_RENDER_PIPELINE_UNIVERSAL
    IEnumerator PulseCo(float s, float t)
    {
        float half = t * 0.5f;
        float e = 0f;
        while (e < half)
        {
            e += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, e / half);
            if (_vig) _vig.intensity.value = Mathf.Lerp(0f, s * 0.35f, k);
            if (_ca)  _ca.intensity.value = Mathf.Lerp(0f, s, k);
            yield return null;
        }
        e = 0f;
        while (e < half)
        {
            e += Time.unscaledDeltaTime;
            float k = 1f - Mathf.SmoothStep(0f, 1f, e / half);
            if (_vig) _vig.intensity.value = Mathf.Lerp(0f, s * 0.35f, k);
            if (_ca)  _ca.intensity.value = Mathf.Lerp(0f, s, k);
            yield return null;
        }
        if (_vig) _vig.intensity.value = 0f;
        if (_ca)  _ca.intensity.value  = 0f;
    }
#endif
}
