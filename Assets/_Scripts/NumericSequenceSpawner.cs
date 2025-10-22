using System.Collections.Generic;
using System.Linq;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class NumericSequenceSpawner : MonoBehaviour
{
    [Header("Setup")]
    public ObjectiveManager objectiveManager;
    public Transform player;

    [Tooltip("Index 0..9. If a slot is null, genericPrefab is used.")]
    public GameObject[] digitPrefabs = new GameObject[10];
    public GameObject genericPrefab;

    [Header("Look-ahead")]
    public float preferredAhead = 18f;     // where we try to place pickups
    public float aheadVariance = 6f;      // +/- range around preferred
    public float pointCooldown = 2.5f;    // seconds before a point can spawn again
    public int pointsPerTick = 1;       // try to spawn this many per tick (still capped by maxSimultaneous)

    [Header("Logic")]
    public float spawnEvery = 1.25f;
    public int maxSimultaneous = 4;
    public float minAhead = 8f;
    public float maxAhead = 40f;
    [Range(0f, 1f)] public float biasNextDigit = 0.65f;

    static readonly HashSet<NumericPickupPoint> s_points = new();
    public static void Register(NumericPickupPoint p) { if (p) s_points.Add(p); }
    public static void Unregister(NumericPickupPoint p) { if (p) s_points.Remove(p); }

    readonly Dictionary<NumericPickupPoint, float> _pointReadyAt = new();

    readonly List<GameObject> _live = new();
    CodeSequenceObjective _seq;
    float _t;

    void Awake()
    {
        if (!objectiveManager) objectiveManager = FindFirstObjectByType<ObjectiveManager>();
        if (!player) player = GameObject.FindGameObjectWithTag("Player")?.transform;
    }

    void OnEnable()
    {
        TryBindSequence(); // don't self-disable; we will keep trying in Update
        if (objectiveManager)
            objectiveManager.OnObjectiveCompleted += OnAnyObjectiveCompleted;
    }

    void OnDisable()
    {
        if (objectiveManager)
            objectiveManager.OnObjectiveCompleted -= OnAnyObjectiveCompleted;

        CleanupAll();
    }

    void Update()
    {
        // Late-bind every frame until the objective runtime exists
        if (_seq == null)
        {
            TryBindSequence();
            return;
        }
        if (_seq.IsCompleted) return;

        _t += Time.deltaTime;
        if (_t >= spawnEvery)
        {
            _t = 0f;
            for (int i = 0; i < pointsPerTick && _live.Count < maxSimultaneous; i++)
                TrySpawnOne();
        }

        CullFarBehind();
    }

    void TryBindSequence()
    {
        if (!objectiveManager) return;
        _seq = objectiveManager.Active.OfType<CodeSequenceObjective>().FirstOrDefault();
        // IMPORTANT: do NOT disable here; we'll keep checking next frame
    }

    void TrySpawnOne()
    {
        // keep list clean (also remove inactive -> picked up)
        _live.RemoveAll(go => !go || !go.activeInHierarchy);
        if (_live.Count >= maxSimultaneous) return;
        if (!player || s_points.Count == 0) return;

        float now = Time.time;

        // pick a target ahead distance (so we can land on next/next+1 tiles)
        float dzTarget = preferredAhead + Random.Range(-aheadVariance, +aheadVariance);
        dzTarget = Mathf.Clamp(dzTarget, minAhead, maxAhead);

        NumericPickupPoint best = null;
        float bestScore = float.PositiveInfinity;

        foreach (var p in s_points)
        {
            if (!p || !p.isActiveAndEnabled) continue;

            // cooldown per point
            if (_pointReadyAt.TryGetValue(p, out float readyAt) && readyAt > now) continue;

            float dz = p.transform.position.z - player.position.z;
            if (dz < minAhead || dz > maxAhead) continue;

            // score by closeness to our desired ahead distance
            float score = Mathf.Abs(dz - dzTarget);

            // slight nudge to prefer farther points if tie
            score -= dz * 0.001f;

            if (score < bestScore)
            {
                bestScore = score;
                best = p;
            }
        }

        if (!best) return;

        // choose digit (bias towards next required)
        int digit = (_seq.Index < _seq.Sequence.Count && Random.value < biasNextDigit)
                    ? _seq.Sequence[_seq.Index]
                    : Random.Range(0, 10);

        var prefab = (digitPrefabs != null && digit >= 0 && digit < digitPrefabs.Length && digitPrefabs[digit] != null)
                    ? digitPrefabs[digit]
                    : genericPrefab;

        if (!prefab)
        {
            Debug.LogWarning($"[NumericSequenceSpawner] No prefab set for digit {digit} and no generic fallback.");
            return;
        }

        var go = SimplePool.Get(prefab, best.transform.position, Quaternion.identity);
        var np = go.GetComponent<NumericPickup>() ?? go.AddComponent<NumericPickup>();
        np.digit = digit;

        _live.Add(go);
        _pointReadyAt[best] = now + pointCooldown; // set cooldown so we don’t keep using same point
    }


    void CullFarBehind()
    {
        if (!player) return;
        for (int i = _live.Count - 1; i >= 0; i--)
        {
            var go = _live[i];
            if (!go || !go.activeInHierarchy) { _live.RemoveAt(i); continue; }
            if (go.transform.position.z < player.position.z - 6f)
            {
                SimplePool.Release(go);
                _live.RemoveAt(i);
            }
        }
    }

    void OnAnyObjectiveCompleted(ObjectiveRuntime o)
    {
        if (ReferenceEquals(o, _seq))
        {
            CleanupAll();
            // keep component enabled; if you restart a level in-scene, it can rebind next time
        }
    }

    void CleanupAll()
    {
        for (int i = 0; i < _live.Count; i++) if (_live[i]) SimplePool.Release(_live[i]);
        _live.Clear();
    }
}
