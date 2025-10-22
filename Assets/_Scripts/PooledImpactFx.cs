using UnityEngine;

public class PooledImpactFx : MonoBehaviour
{
    public float fallbackLifetime = 1.5f;
    float deathTime;

    void OnEnable()
    {
        float t = fallbackLifetime;
        if (TryGetComponent(out ParticleSystem ps))
            t = Mathf.Max(t, ps.main.duration + ps.main.startLifetime.constantMax);

        deathTime = Time.time + t;
    }

    void Update()
    {
        if (Time.time >= deathTime)
            ImpactFxPool.Instance.Return(gameObject);
    }
}
