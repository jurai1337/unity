using UnityEngine;
using System.Collections;

[ExecuteAlways]
public class RainController : MonoBehaviour
{
    [Header("Follow")]
    public bool follow = true;
    public Transform followTarget;
    public bool autoFindTarget = true;
    public string playerTag = "Player";
    public Vector3 worldOffset = new(0, 0, 2f);
    public float followSmooth = 12f;
    public bool alignYawToTarget = false;

    [Header("Rain Volume (ParticleSystem)")]
    public ParticleSystem rainPS;           // assign your FX_RainDrops instance here
    public float boxWidth = 12f;
    public float boxDepth = 16f;
    public float boxHeight = 15f;
    public float groundY = 0f;

    [Header("On/Off (no intensity ramp needed)")]
    public bool rainEnabled = false;        // toggle in inspector at runtime
    public float baseRate = 350f;           // constant emission when enabled
    public float fadeSeconds = 0.3f;        // crossfade when toggling

    [Header("Splashes (optional)")]
    public bool enableSplashes = false;     // start OFF to avoid clones
    public GameObject splashPrefab;         // MUST be a small ground impact, NOT FX_RainDrops
    public float splashesPerSecond = 16f;
    public LayerMask splashMask = ~0;

    [Header("Audio (optional)")]
    public AudioSource rainLoop;

    float _intensity = 0f;                  // 0 when off, 1 when on
    float _targetIntensity = 0f;

    [Header("Splashes Pooling")]
    public bool usePoolForSplashes = true;
    public int maxSplashesPerFrame = 6;     // hard cap to prevent spikes

    static readonly int SplashLayerMaskDefault = ~0;

    void OnEnable()
    {
        if (autoFindTarget && !followTarget)
        {
            var go = GameObject.FindGameObjectWithTag(playerTag);
            if (go) followTarget = go.transform;
            else Debug.LogWarning("[RainController] No followTarget; set Player tag or assign manually.");
        }

        EnsureParticleSetup();
        ApplyShape();
        ForceEmissionInstant(rainEnabled ? 1f : 0f);
    }

    void OnDisable()
    {
        // stop & clear to ensure no lingering particles
        if (rainPS) rainPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        _intensity = 0f;
        _targetIntensity = 0f;
    }    

    void Update()
    {
        // respond to inspector toggle live
        _targetIntensity = rainEnabled ? 1f : 0f;

        if (!Application.isPlaying)
        {
            EnsureParticleSetup();
            ApplyShape();
            ForceEmissionInstant(_targetIntensity);
        }
    }
    public void SetEnabled(bool enabled)
    {
        OnEnable();
    }
    void LateUpdate()
    {
        if (follow && followTarget)
        {
            Vector3 targetPos = followTarget.position + worldOffset;
            targetPos.y = groundY + boxHeight * 0.5f; // center the box above ground
            transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * followSmooth);

            if (alignYawToTarget)
            {
                Vector3 f = followTarget.forward; f.y = 0f;
                if (f.sqrMagnitude < 0.001f) f = Vector3.forward;
                transform.rotation = Quaternion.LookRotation(f, Vector3.up);
            }
            else transform.rotation = Quaternion.identity;
        }

        ApplyShape();
        CrossfadeEmission(Time.deltaTime);

        if (rainLoop)
        {
            if (_intensity > 0.01f && !rainLoop.isPlaying) rainLoop.Play();
            rainLoop.volume = Mathf.SmoothStep(0f, 1f, _intensity);
            if (_intensity <= 0f && rainLoop.isPlaying) rainLoop.Stop();
        }

        if (enableSplashes && _intensity > 0.01f)
            TrySpawnSplashes(Time.deltaTime);
    }

    void ApplyShape()
    {
        if (!rainPS) return;
        var sh = rainPS.shape;
        sh.shapeType = ParticleSystemShapeType.Box;
        sh.scale = new Vector3(boxWidth, boxHeight, boxDepth);
    }

    void ForceEmissionInstant(float intensity01)
    {
        _intensity = Mathf.Clamp01(intensity01);
        if (!rainPS) return;

        var em = rainPS.emission;
        var rate = em.rateOverTime;
        rate.mode = ParticleSystemCurveMode.Constant;
        rate.constant = baseRate * _intensity;
        em.rateOverTime = rate;

        if (_intensity <= 0f) rainPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        else rainPS.Play(true);
    }

    void CrossfadeEmission(float dt)
    {
        if (!rainPS) return;

        float speed = fadeSeconds <= 0f ? 1e6f : 1f / fadeSeconds;
        _intensity = Mathf.MoveTowards(_intensity, _targetIntensity, dt * speed);

        var em = rainPS.emission;
        var rate = em.rateOverTime;
        rate.mode = ParticleSystemCurveMode.Constant;
        rate.constant = baseRate * _intensity;
        em.rateOverTime = rate;

        if (_intensity <= 0f)
            rainPS.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        else if (!rainPS.isPlaying)
            rainPS.Play(false);
    }

    void TrySpawnSplashes(float dt)
    {
        if (!enableSplashes || !splashPrefab) return;

        int want = Mathf.FloorToInt(splashesPerSecond * _intensity * dt);
        if (Random.value < (splashesPerSecond * _intensity * dt - want)) want++;

        // clamp to avoid spikes
        int count = Mathf.Min(want, maxSplashesPerFrame);

        float halfW = boxWidth * 0.5f, halfD = boxDepth * 0.5f;
        int mask = splashMask.value == 0 ? SplashLayerMaskDefault : splashMask;

        for (int i = 0; i < count; i++)
        {
            float x = Random.Range(-halfW, halfW);
            float z = Random.Range(-halfD, halfD);
            Vector3 top = new Vector3(transform.position.x + x, transform.position.y, transform.position.z + z);

            // quick "behind camera" cull
            var cam = Camera.main;
            if (cam && Vector3.Dot(cam.transform.forward, (top - cam.transform.position)) < 0f)
                continue;

            if (Physics.Raycast(top, Vector3.down, out var hit, boxHeight + 4f, mask, QueryTriggerInteraction.Ignore))
                SpawnFlatSplash(hit.point);
        }
    }

    void EnsureParticleSetup()
    {
        if (!rainPS) return;

        //  zero any prefab offset that would put the emitter under ground
        if (rainPS.transform.localPosition != Vector3.zero)
            rainPS.transform.localPosition = Vector3.zero;
        if (rainPS.transform.localRotation != Quaternion.identity)
            rainPS.transform.localRotation = Quaternion.identity;
        if (rainPS.transform.localScale != Vector3.one)
            rainPS.transform.localScale = Vector3.one;

        var main = rainPS.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.playOnAwake = false;

        var sh = rainPS.shape;
        sh.shapeType = ParticleSystemShapeType.Box;
    }

    void SpawnFlatSplash(Vector3 pos)
    {
        if (!splashPrefab) return;

        if (usePoolForSplashes && Pool.I != null)
        {
            var go = Pool.Spawn(splashPrefab, pos, Quaternion.identity, null);
            // rely on PooledParticleAutoReturn attached to splash prefab
        }
        else
        {
            var go = Instantiate(splashPrefab, pos, Quaternion.identity);
            var ps = go.GetComponent<ParticleSystem>();
            Destroy(go, ps ? ps.main.duration + ps.main.startLifetime.constantMax : 1.2f);
        }
    }
}
