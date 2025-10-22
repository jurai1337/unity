using System.Collections;
using UnityEngine;

public class TrafficLightHitResponder : MonoBehaviour
{
    [Header("Setup")]
    public bool isLight = true;
    public Transform poleTransform; // assign in inspector; falls back to own transform
    public GameObject dustImpactFX;
    public GameObject sparkImpactFX;

    [Header("Shake")]
    [Tooltip("How long the shake lasts (seconds).")]
    public float shakeDuration = 0.3f;
    [Tooltip("Peak shake angle in degrees (around Z).")]
    public float shakeIntensity = 10f;
    [Tooltip("Oscillation frequency. 20–40 feels snappy.")]
    public float shakeFrequency = 35f;
    [Tooltip("Damping factor; higher = dies out faster.")]
    public float damping = 8f;

    [Header("Collision spam guard")]
    [Tooltip("Ignore re-triggers within this time window after a hit.")]
    public float retriggerCooldown = 0.15f;

    private Quaternion _originalLocalRot;
    private Coroutine _shakeRoutine;
    private float _lastHitTime = -999f;

    void Awake()
    {
        if (!poleTransform) poleTransform = transform;
    }

    void Start()
    {
        _originalLocalRot = poleTransform.localRotation;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        // anti-spam: ignore rapid-fire re-triggers
        if (Time.time - _lastHitTime < retriggerCooldown) return;
        _lastHitTime = Time.time;

        // apply damage once per hit
        other.GetComponent<PlayerHealth>()?.TakeDamage(100);

        // effects
        Vector3 hitPoint = other.ClosestPoint(transform.position);
        SpawnEffect(isLight ? sparkImpactFX : dustImpactFX, hitPoint);

        // (re)start the shake cleanly
        if (_shakeRoutine != null) StopCoroutine(_shakeRoutine);
        _shakeRoutine = StartCoroutine(DoShake());
    }

    IEnumerator DoShake()
    {
        float t = 0f;
        // Make sure we start from the known original
        poleTransform.localRotation = _originalLocalRot;

        while (t < shakeDuration)
        {
            
            float envelope = Mathf.Exp(-damping * t);
            float angle = Mathf.Sin(shakeFrequency * t) * shakeIntensity * envelope;

            // Rotate around local Z (like a pole swaying left-right). Adjust axis if you need X/Y.
            Quaternion offset = Quaternion.Euler(0f, 0f, angle);
            poleTransform.localRotation = _originalLocalRot * offset;

            t += Time.deltaTime;
            yield return null;
        }

        // Snap back perfectly
        poleTransform.localRotation = _originalLocalRot;
        _shakeRoutine = null;
    }

    void SpawnEffect(GameObject fxPrefab, Vector3 pos)
    {
        if (!fxPrefab) return;
        var fx = Instantiate(fxPrefab, pos, Quaternion.identity);
        Destroy(fx, 2f);
    }

    // If this object gets pooled, ensure it resets when re-enabled.
    void OnEnable()
    {
        if (poleTransform)
            poleTransform.localRotation = _originalLocalRot;
        _shakeRoutine = null;
        _lastHitTime = -999f;
    }
}
