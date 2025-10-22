using UnityEngine;

public class PooledObject2 : MonoBehaviour
{
    [Tooltip("The prefab asset this instance belongs to. Leave empty; Pool sets it.")]
    public GameObject prefabSource;

    [Header("Auto Return")]
    public bool autoReturn;
    public float autoReturnAfter = 1.5f;

    [Header("Reset Options")]
    public bool resetRigidbody = true;
    public bool resetParticles = true;
    public bool resetTrails = true;
    public bool resetAnimator = true;

    Rigidbody[] _rb;
    ParticleSystem[] _ps;
    TrailRenderer[] _tr;
    Animator[] _anims;

    void Awake()
    {
        _rb = GetComponentsInChildren<Rigidbody>(true);
        _ps = GetComponentsInChildren<ParticleSystem>(true);
        _tr = GetComponentsInChildren<TrailRenderer>(true);
        _anims = GetComponentsInChildren<Animator>(true);
    }

    public void OnSpawned()
    {
        // reset physics
        if (resetRigidbody)
        {
            for (int i = 0; i < _rb.Length; i++)
            {
                var rb = _rb[i];
                if (!rb) continue;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }

        // clear trails to avoid streaks from previous life
        if (resetTrails)
        {
            for (int i = 0; i < _tr.Length; i++)
                if (_tr[i]) _tr[i].Clear();
        }

        // rewind animators
        if (resetAnimator)
        {
            for (int i = 0; i < _anims.Length; i++)
            {
                var a = _anims[i];
                if (!a) continue;
                a.Rebind();
                a.Update(0f);
            }
        }

        // restart particles
        if (resetParticles)
        {
            for (int i = 0; i < _ps.Length; i++)
            {
                var p = _ps[i];
                if (!p) continue;
                p.Clear(true);
                p.Play(true);
            }
        }

        if (autoReturn) Pool.Return(this, autoReturnAfter);
    }

    public void OnDespawned()
    {
        // stop particles to avoid running in pool
        if (resetParticles)
        {
            var ps = GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < ps.Length; i++)
                if (ps[i]) ps[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var tr = GetComponentsInChildren<TrailRenderer>(true);
            for (int i = 0; i < tr.Length; i++)
                if (tr[i]) tr[i].Clear();
        }
    }
}
