using UnityEngine;
using UnityEngine.Rendering;
using System;

public class PhaseBlender : MonoBehaviour
{
    public TimeOfDayController timeOfDay;

    [Header("Volumes (Global)")]
    public Volume volNight;
    public Volume volDawn;
    public Volume volDay;
    public Volume volDusk;

    [Header("Fog (RenderSettings)")]
    public bool controlFog = true;
    public Gradient fogColor;                // assign 4 keys at 0/0.25/0.5/0.75 (night/dawn/day/dusk)
    public AnimationCurve fogDensity;        // same keys
    public float fogDensityScale = 1f;       // tweak for platform

    [Header("Moon Light")]
    public Light moon;
    public AnimationCurve moonIntensity = AnimationCurve.EaseInOut(0, 0.12f, 1, 0.12f);
    public bool oppositeOfSun = true;

    [Header("Reflection Probe")]
    public ReflectionProbe globalProbe;
    public bool useCustomCubemaps = false;
    public Cubemap nightCube;
    public Cubemap dawnCube;
    public Cubemap dayCube;
    public Cubemap duskCube;
    public float probeRefreshCooldown = 2f;

    float _probeTimer = 0f;
    int _lastPhase = -1;

    enum Phase { Night, Dawn, Day, Dusk }

    void Reset() { timeOfDay = FindObjectOfType<TimeOfDayController>(); }

    void Update()
    {
        if (!timeOfDay) return;
        float t = Mathf.Repeat(timeOfDay.time01, 1f);

        // 1) Blend weights
        float wn, wdawn, wday, wdusk;
        ComputePhaseWeights(t, out wn, out wdawn, out wday, out wdusk);

        if (volNight) volNight.weight = wn;
        if (volDawn) volDawn.weight = wdawn;
        if (volDay) volDay.weight = wday;
        if (volDusk) volDusk.weight = wdusk;

        // 2) Fog
        if (controlFog)
        {
            RenderSettings.fog = true;
            if (fogColor != null) RenderSettings.fogColor = fogColor.Evaluate(t);
            if (fogDensity != null) RenderSettings.fogDensity = fogDensity.Evaluate(t) * fogDensityScale;
            RenderSettings.fogMode = FogMode.Exponential;
        }

        // 3) Moon
        if (moon)
        {
            moon.intensity = moonIntensity.Evaluate(t);
            if (oppositeOfSun && timeOfDay.sun)
            {
                var sunRot = timeOfDay.sun.transform.rotation * Quaternion.Euler(180f, 0f, 0f);
                moon.transform.rotation = sunRot;
            }
            // Optional: disable if near zero
            moon.enabled = moon.intensity > 0.02f;
        }

        // 4) Reflection probe on phase change (no per-frame updates)
        if (globalProbe)
        {
            Phase p = GetDominantPhase(wn, wdawn, wday, wdusk);
            int pi = (int)p;
            if (pi != _lastPhase)
            {
                _lastPhase = pi;
                _probeTimer = probeRefreshCooldown;

                if (useCustomCubemaps)
                {
                    globalProbe.mode = UnityEngine.Rendering.ReflectionProbeMode.Custom;
                    globalProbe.customBakedTexture = PhaseCube(p);
                }
                else
                {
                    // schedule a one-shot render (desktop/console ok)
                    globalProbe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
                    // small delay to let sky/volumes settle
                }
            }

            if (!useCustomCubemaps && _probeTimer > 0f)
            {
                _probeTimer -= Time.deltaTime;
                if (_probeTimer <= 0f)
                {
                    globalProbe.RenderProbe();
                }
            }
        }
    }

    // Smooth 4-way blend around the circle with short crossfades
    void ComputePhaseWeights(float t, out float wn, out float wdawn, out float wday, out float wdusk)
    {
        // Define centers (0=midnight, .25=6am, .5=noon, .75=6pm)
        float cN = 0f, cDawn = 0.25f, cDay = 0.5f, cDusk = 0.75f;
        float width = 0.18f; // total blend width around each center (tweak)
        wn = SmoothBump(t, cN, width);
        wdawn = SmoothBump(t, cDawn, width);
        wday = SmoothBump(t, cDay, width);
        wdusk = SmoothBump(t, cDusk, width);

        // Normalize so they sum to ~1 (optional)
        float sum = wn + wdawn + wday + wdusk;
        if (sum > 0f)
        {
            wn /= sum;
            wdawn /= sum;
            wday /= sum;
            wdusk /= sum;
        }
    }

    // Cosine bump around a center on a circular 0..1 domain
    float SmoothBump(float t, float center, float width)
    {
        // handle wrap-around distance on a circle
        float d = Mathf.Abs(Mathf.DeltaAngle(t * 360f, center * 360f)) / 180f; // 0..1
        if (d > width * 0.5f) return 0f;
        float x = 1f - (d / (width * 0.5f)); // 0..1
        return 0.5f - 0.5f * Mathf.Cos(x * Mathf.PI); // smooth in/out
    }

    Phase GetDominantPhase(float wn, float wdawn, float wday, float wdusk)
    {
        if (wn >= wdawn && wn >= wday && wn >= wdusk) return Phase.Night;
        if (wdawn >= wday && wdawn >= wdusk) return Phase.Dawn;
        if (wday >= wdusk) return Phase.Day;
        return Phase.Dusk;
    }

    Texture PhaseCube(Phase p)
    {
        switch (p)
        {
            case Phase.Night: return nightCube;
            case Phase.Dawn: return dawnCube;
            case Phase.Day: return dayCube;
            case Phase.Dusk: return duskCube;
        }
        return null;
    }
}
