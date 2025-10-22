using UnityEngine;
using System.Collections;

[RequireComponent(typeof(PooledObject2))]
public class PooledParticleAutoReturn : MonoBehaviour
{
    [Tooltip("Force-despawn if still alive after this many seconds.")]
    public float maxSeconds = 3f;

    ParticleSystem[] ps;
    Coroutine co;

    void Awake() { ps = GetComponentsInChildren<ParticleSystem>(true); }

    void OnEnable()
    {
        // restart clean
        for (int i = 0; i < ps.Length; i++)
        {
            var p = ps[i]; if (!p) continue;
            p.Clear(true);
            p.Play(true);
        }
        if (co != null) StopCoroutine(co);
        co = StartCoroutine(ReturnWhenFinished());
    }

    void OnDisable()
    {
        if (co != null) StopCoroutine(co);
        co = null;
    }

    IEnumerator ReturnWhenFinished()
    {
        float t = 0f;
        while (t < maxSeconds)
        {
            bool anyAlive = false;
            for (int i = 0; i < ps.Length; i++)
            {
                var p = ps[i];
                if (p != null && p.IsAlive(true)) { anyAlive = true; break; }
            }
            if (!anyAlive) break;
            t += Time.unscaledDeltaTime;
            yield return null;
        }

        // hard stop all (kills sub-emitters too)
        for (int i = 0; i < ps.Length; i++)
        {
            var p = ps[i]; if (!p) continue;
            p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        Pool.Despawn(gameObject);
    }
}
