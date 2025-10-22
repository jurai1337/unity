using UnityEngine;

public class GrenadeProjectile : MonoBehaviour
{
    // runtime
    Vector3 _vel;
    float _gravity;
    float _fuseEnd;
    LayerMask _mask;
    bool _armed;

    // damage
    float _radius, _maxDmg, _minDmg;
    AnimationCurve _falloff;

    // vfx/sfx
    GameObject _explosionPrefab;
    ObjectPool _vfxPool;

    public void Init(
        Vector3 origin, Vector3 velocity, float gravity, float fuseSeconds, LayerMask hitMask,
        float blastRadius, float maxDamage, float minDamage, AnimationCurve falloff,
        GameObject explosionPrefab, ObjectPool vfxPool)
    {
        transform.position = origin;
        transform.rotation = Quaternion.LookRotation(velocity.normalized);

        _vel = velocity;
        _gravity = gravity;
        _fuseEnd = Time.time + fuseSeconds;
        _mask = hitMask;

        _radius = blastRadius;
        _maxDmg = maxDamage;
        _minDmg = minDamage;
        _falloff = falloff;

        _explosionPrefab = explosionPrefab;
        _vfxPool = vfxPool;

        _armed = true;
        gameObject.SetActive(true);
    }

    void Update()
    {
        if (!_armed) return;

        float dt = Time.deltaTime;
        _vel += Vector3.down * _gravity * dt;

        Vector3 next = transform.position + _vel * dt;
        Vector3 delta = next - transform.position;
        float dist = delta.magnitude;

        if (dist > 0f && Physics.Raycast(transform.position, delta.normalized, out var hit, dist, _mask, QueryTriggerInteraction.Collide))
        {
            Explode(hit.point, hit.normal);
            return;
        }

        transform.position = next;
        transform.rotation = Quaternion.LookRotation(_vel.normalized);

        if (Time.time >= _fuseEnd)
            Explode(transform.position, Vector3.up);
    }
    System.Collections.IEnumerator ReturnFx(GameObject go, float t)
    {
        yield return new WaitForSeconds(t);
        PoolingBridge.Despawn(go);
    }
    void Explode(Vector3 pos, Vector3 normal)
    {
        _armed = false;

        // VFX
        // VFX via bridge (prefers new Pool, falls back to legacy pool or Instantiate)
        var fx = PoolingBridge.Spawn(_explosionPrefab, _vfxPool, pos, Quaternion.LookRotation(normal));
        // If not using PooledParticleAutoReturn on the prefab:
        if (!_explosionPrefab.TryGetComponent<PooledParticleAutoReturn>(out _))
        {
            // compute duration if needed
            float t = 1.5f;
            var ps = fx.GetComponentInChildren<ParticleSystem>();
            if (ps) t = ps.main.duration + ps.main.startLifetime.constantMax;
            // schedule return
            StartCoroutine(ReturnFx(fx, t));
        }


        // --- Damage sweep + kill counting ---
        int killedThisBlast = 0;
        int hitZombies = 0;

        var cols = Physics.OverlapSphere(pos, _radius, _mask, QueryTriggerInteraction.Collide);
        foreach (var c in cols)
        {
            // Try to find a zombie for this collider
            var zombie = c.GetComponentInParent<EnemyZombie>();
            if (!zombie) continue;

            // Closest point on that collider to the explosion
            Vector3 closest = c.ClosestPoint(pos);
            float dist = Vector3.Distance(pos, closest);
            float t = Mathf.Clamp01(dist / _radius); // 0 at center, 1 at edge

            // Radial damage falloff
            float tFalloff = (_falloff != null) ? _falloff.Evaluate(t) : t;
            float baseDmg = Mathf.Lerp(_maxDmg, _minDmg, tFalloff);

            // Simple LOS: don’t damage through blocking geometry (but allow hitting the same collider)
            if (Physics.Linecast(pos, closest, out var block, _mask, QueryTriggerInteraction.Collide))
                if (block.collider != c) continue;

            // Knockback = from center outwards, scaled by proximity
            Vector3 dir = (closest - pos).normalized;
            float force = Mathf.Lerp(12f, 4f, t); // tweak numbers to taste

            bool wasAlive = zombie.isAlive;
            // Apply damage
            zombie.TakeDamage(baseDmg, dir, force);
            hitZombies++;

            // If it died from this blast, bump counter + small per-corpse popup if you like
            if (wasAlive && !zombie.isAlive)
            {
                killedThisBlast++;
                //Debug.Log($"[GrenadeProjectile] Explode at {pos} radius={_radius} kills={killedThisBlast}");

                ImpactFeedback.Instance?.ExplosionFeedback(pos, _radius, killedThisBlast);
                // Tiny “boom” on the corpse position (optional flair)
                ScorePopup.Create(zombie.transform.position + Vector3.up * 1f, 50, "BOOM");
                ScoreManager.Instance.AddScore(50, "Grenade Kill");
            }
        }

        // --- Multikill banner at the explosion center ---
        if (killedThisBlast > 0)
        {
            string banner =
                (killedThisBlast >= 4) ? "MULTI KILL!" :
                (killedThisBlast == 3) ? "TRIPLE KILL!" :
                (killedThisBlast == 2) ? "DOUBLE KILL!" : "BOOM!";

            int bonus = (killedThisBlast >= 4) ? 200 :
                        (killedThisBlast == 3) ? 120 :
                        (killedThisBlast == 2) ? 70 : 30;

            ScorePopup.Create(pos + Vector3.up * 1.5f, bonus, banner);
            ScoreManager.Instance.AddScore(bonus, "Grenade Multikill");
        }
        else
        {
            // Hit nothing? You can still do a small flair if desired.
            // ScorePopup.Create(pos + Vector3.up * 1.2f, 10, "BOOM");
        }


        // Return projectile to pool/destroy
        
        PoolingBridge.Despawn(gameObject);

    }


}
