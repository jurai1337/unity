using UnityEngine;

public class TimeOfDayController : MonoBehaviour
{
    [Range(0f, 1f)] public float time01 = 0.25f; // 0=midnight, 0.25=6am, 0.5=noon, 0.75=6pm
    [Range(10f, 7200f)] public float dayLengthSeconds = 300f;
    public bool run = true;

    [Header("Sun")]
    public Light sun;
    public AnimationCurve sunIntensity = AnimationCurve.EaseInOut(0, 0f, 1, 1.2f);

    void Reset() { sun = RenderSettings.sun; }

    void Update()
    {
        if (run && dayLengthSeconds > 0f)
            time01 = (time01 + Time.deltaTime / dayLengthSeconds) % 1f;

        if (sun)
        {
            float angle = time01 * 360f - 90f; // below horizon at midnight
            sun.transform.rotation = Quaternion.Euler(angle, 170f, 0f);
            sun.intensity = sunIntensity.Evaluate(time01);
        }
        if (RenderSettings.skybox)
        {
            // Example: animate exposure & tint across the day
            RenderSettings.skybox.SetFloat("_Exposure", Mathf.Lerp(0.2f, 1.0f, Mathf.Sin(time01 * Mathf.PI)));
            RenderSettings.skybox.SetColor("_SkyTint", Color.Lerp(new Color(0.05f, 0.07f, 0.08f), new Color(0.45f, 0.55f, 0.65f), Mathf.SmoothStep(0, 1, Mathf.Sin(time01 * Mathf.PI))));
        }
    }
}
