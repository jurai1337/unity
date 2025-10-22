using UnityEngine;
using System.Collections;

public class ImpactFeedback : MonoBehaviour
{
    public static ImpactFeedback Instance { get; private set; }

    [Header("Refs (optional)")]
    public Transform playerOverride;   // leave empty to auto-find tagged "Player"

    CameraShake _shake;

    void Awake()
    {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        // Robust find: any CameraShake in the scene (child or parent of camera rig)
        _shake = FindObjectOfType<CameraShake>(true);
        if (_shake == null)
            Debug.LogWarning("[ImpactFeedback] No CameraShake found in scene. Add it to a child under your camera rig.");

        if (playerOverride == null)
        {
            var pGo = GameObject.FindGameObjectWithTag("Player");
            if (pGo) playerOverride = pGo.transform;
            else Debug.LogWarning("[ImpactFeedback] No object tagged 'Player' found. Set playerOverride or tag your player.");
        }
    }

    public void ExplosionFeedback(Vector3 explosionPos, float radius, int multikillCount)
    {
        // Debug breadcrumb
        // Comment out later if noisy
        // Debug.Log($"[ImpactFeedback] Explosion @ {explosionPos} r={radius} kills={multikillCount}");
       // Debug.Log($"[ImpactFeedback] ExplosionFeedback fired; hasShake={_shake != null}");

       
        float d = Vector3.Distance(playerOverride.position, explosionPos);
        float t = Mathf.Clamp01(d / Mathf.Max(0.01f, radius * 2f)); // try *3f if you want it to reach further
        float trauma = Mathf.Lerp(1.0f, 0.25f, t); // stronger baseline
        _shake?.AddTrauma(trauma);

        // PostFX pulse (if present)
        CameraFxPulse.Instance?.Pulse(Mathf.Lerp(0.75f, 0.25f, t), 0.18f);

        // Tiny hitstop for bigger moments (optional)
        if (multikillCount >= 3) StartCoroutine(HitstopCo(0.9f, 0.12f));

        // Haptics (mobile)
#if UNITY_IOS || UNITY_ANDROID
        Handheld.Vibrate();
#endif
    }
    public void ShakeAt(Vector3 worldPos, float baseTrauma = 0.5f, float reach = 18f, bool pulse = false)
    {
        if (_shake == null || playerOverride == null)
        {
            Debug.LogWarning("[ImpactFeedback] ShakeAt skipped (shake or player missing).");
            return;
        }
        float d = Vector3.Distance(playerOverride.position, worldPos);
        float t = Mathf.Clamp01(d / Mathf.Max(0.01f, reach));
        float trauma = Mathf.Lerp(baseTrauma, baseTrauma * 0.15f, t);
        _shake.AddTrauma(trauma);
        //Debug.Log($"[ImpactFeedback] ShakeAt d={d:0.00} trauma={trauma:0.00}");

        if (pulse)
            CameraFxPulse.Instance?.Pulse(Mathf.Lerp(0.7f, 0.2f, t), 0.16f);
    }


    // small kick for hitscan or launcher firing (no distance falloff)
    public void GunKick(float amount = 0.15f)
    {
        if (_shake == null) return;
        _shake.AddTrauma(amount);
    }

    // single “ouch” when player slams an obstacle
    public void PlayerHitObstacle(float severity = 0.45f)
    {
        if (_shake == null) return;
        _shake.AddTrauma(severity);
        CameraFxPulse.Instance?.Pulse(0.35f, 0.12f); // subtle pulse
    }

    IEnumerator HitstopCo(float timeScale, float duration)
    {
        float old = Time.timeScale;
        Time.timeScale = timeScale;
        yield return new WaitForSecondsRealtime(duration);
        Time.timeScale = old;
    }
}
