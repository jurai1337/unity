using UnityEngine;

public class WeatherManager : MonoBehaviour
{
    [Header("References")]
    public RainController rain;
    public FogCurtainFollower fog;
    public Light sunLight;

    [Header("State (Live Controls)")]
    [Range(0, 1)] public float rainIntensity = 0f;   // 0..1
    public bool rainEnabled = false;
    public float fadeSeconds = 0.4f;

    // cache to avoid re-triggering fades every frame
    bool _lastEnabled;
    float _lastIntensity;

    void Reset()
    {
        rain = FindObjectOfType<RainController>();
        fog = FindObjectOfType<FogCurtainFollower>();
        sunLight = FindObjectOfType<Light>();
    }

    void OnValidate() { Apply(true); }  // also reacts in edit mode
    void Update() { Apply(false); }

    void Apply(bool editMode)
    {
        if (rain)
        {
            // enable/disable with crossfade only when state changes
            if (rainEnabled != _lastEnabled)
            {
                rain.SetEnabled(rainEnabled);     // 0 or 1 with fadeSeconds inside
                _lastEnabled = rainEnabled;
            }

            
        }

        // optional fog/sun coupling (left stubbed – hook your own setters if needed)
        if (fog) { /* fog.SetThickness(base + extra * rain.Current); */ }
        if (sunLight) { /* sunLight.intensity = Mathf.Lerp(1f, 0.8f, rain.Current); */ }
    }

    [ContextMenu("Start Rain")] public void StartRain() { rainEnabled = true; }
    [ContextMenu("Stop Rain")] public void StopRain() { rainEnabled = false; }
    [ContextMenu("Toggle Rain")] public void ToggleRain() { rainEnabled = !rainEnabled; }
}
