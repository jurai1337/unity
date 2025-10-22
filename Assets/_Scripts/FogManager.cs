using UnityEngine;

public class FogManager : MonoBehaviour
{
    public Color fogColor = new Color(0.02f, 0.03f, 0.035f, 1f); // cold, zombie vibe
    public float start = 30f; // distance from camera where fog begins
    public float end = 55f; // distance from camera where it’s fully opaque

    void OnEnable()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        Apply();
    }
    void LateUpdate() { Apply(); }
    void Apply()
    {
        if (RenderSettings.fogColor != fogColor) RenderSettings.fogColor = fogColor;
        if (!Mathf.Approximately(RenderSettings.fogStartDistance, start)) RenderSettings.fogStartDistance = start;
        if (!Mathf.Approximately(RenderSettings.fogEndDistance, end)) RenderSettings.fogEndDistance = end;
    }
}
