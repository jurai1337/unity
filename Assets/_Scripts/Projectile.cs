using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public class Projectile : MonoBehaviour
{
    public float speed = 30f;
    public float lifetime = 5f;

    private string weaponName;
    private float multiplier;
    private float force;
    private EnemyZombie.ZombieHitPoint targetHitPoint;
    private EnemyZombie targetZombie;
    private Vector3 direction;

    public GameObject bloodEffectPrefab;

    private Rigidbody rb;
    private bool hasHit = false;
    private Coroutine lifeCo;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (rb) rb.useGravity = false; // hitscan bullet should not fall
    }

    void OnEnable()
    {
        hasHit = false;                 // reset for pooled reuse
        if (rb) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
        if (lifeCo != null) StopCoroutine(lifeCo);
        lifeCo = StartCoroutine(LifeTimer());  // timed auto-despawn
    }

    void OnDisable()
    {
        if (lifeCo != null) StopCoroutine(lifeCo);
        lifeCo = null;
    }

    IEnumerator LifeTimer()
    {
        yield return new WaitForSeconds(lifetime);
        if (!hasHit) PoolingBridge.Despawn(gameObject);
    }

    // NOTE: do NOT Destroy in Start() anymore
    // void Start() { Destroy(gameObject, lifetime); }  <-- DELETE

    public void SetTarget(Transform point, EnemyZombie target, EnemyZombie.ZombieHitPoint hitPoint,
                          float multiplier, float damage, float force, string name)
    {
        this.weaponName = name;
        this.multiplier = multiplier;
        this.force = force;
        this.targetZombie = target;
        this.targetHitPoint = hitPoint;

        this.direction = (point.position - transform.position).normalized;

        // drive motion
        if (rb) rb.linearVelocity = direction * speed;
        transform.rotation = Quaternion.LookRotation(direction);

        // store damage for your TakeDamage call
        // you already pass damage in Update via baseDamage*multiplier, so either keep a field or pass here
        // I'll keep damage in a local since you already use baseDamage elsewhere:
        baseDamage = damage;
    }

    void Update()
    {
        if (hasHit) return;

        if (!rb) return; // safety

        Ray ray = new Ray(transform.position, rb.linearVelocity.sqrMagnitude > 0.0001f ? rb.linearVelocity.normalized : transform.forward);
        int layerMask = ~LayerMask.GetMask("Player");
        if (Physics.Raycast(ray, out RaycastHit hit, speed * Time.deltaTime, layerMask))
        {
            if (hit.distance < 0.01f) return;
            if (hit.collider.CompareTag("Player") || hit.collider.CompareTag("Zone")) return;

            hasHit = true;

            if (targetZombie && targetZombie.isAlive && targetHitPoint != null)
            {
                float finalDamage = baseDamage * targetHitPoint.damageMultiplier;
                targetZombie.TakeDamage(finalDamage, direction, force);

                // score UI (your existing calls)
                ScorePopup.Create(targetZombie.transform.position + Vector3.up * 1f, 25);
                ScoreManager.Instance.AddScore(25, "Zombie Kill");

                if (targetHitPoint.name == "Head" && weaponName == "magnum")
                    StartCoroutine(HeadshotPopup(targetZombie));
            }

            // blood FX (pooled)
            if (bloodEffectPrefab)
            {
                var effect = PoolingBridge.Spawn(bloodEffectPrefab, null, hit.point, Quaternion.LookRotation(hit.normal), parent: null);
                var ps = effect.GetComponentInChildren<ParticleSystem>();
                float t = ps ? ps.main.duration + ps.main.startLifetime.constantMax : 1.5f;
                StartCoroutine(ReturnFx(effect, t));
            }

            // return bullet to pool now
            PoolingBridge.Despawn(gameObject);
        }
    }

    IEnumerator HeadshotPopup(EnemyZombie z)
    {
        yield return new WaitForSeconds(0.1f);
        if (z)
        {
            ScorePopup.Create(z.transform.position + Vector3.up * 1f, 100, "HEADSHOT!");
            ScoreManager.Instance.AddScore(100, "Headshot");
        }
    }

    IEnumerator ReturnFx(GameObject go, float t)
    {
        yield return new WaitForSeconds(t);
        PoolingBridge.Despawn(go);
    }

    // keep your baseDamage field (you already had it)
    private float baseDamage = 1f;
}
