using UnityEngine;
using System.Collections.Generic;

public class ZombieSpawner : MonoBehaviour
{
    [Header("Spawn Points & Prefabs")]
    public Transform[] zombieSpawnPoints;
    public EnemyZombie[] zombiePrefabs;

    [Header("Counts")]
    public int minZombies = 0;
    public int maxZombies = 3;

    [Header("Patrol")]
    public Transform[] patrolPoints;  // drop your A/B/C points here

    [Header("Safety")]
    public LayerMask overlapMask;     // Obstacles | Buildings | Zombies
    public float boundsPadding = 0.05f;

    public void SpawnZombies()
    {
        if (zombieSpawnPoints == null || zombiePrefabs == null) return;
        int desired = Random.Range(minZombies, maxZombies + 1);

        // simple permutation of points
        List<Transform> points = new List<Transform>(zombieSpawnPoints);
        for (int i = 0; i < points.Count; i++)
        {
            int j = Random.Range(i, points.Count);
            (points[i], points[j]) = (points[j], points[i]);
        }

        int spawned = 0;
        foreach (var p in points)
        {
            if (spawned >= desired) break;

            var prefab = zombiePrefabs[Random.Range(0, zombiePrefabs.Length)];
            Vector3 halfExtents = SpawnUtil.GetHalfExtents(prefab.gameObject, boundsPadding);
            if (!SpawnUtil.CanSpawnBox(p.position, Quaternion.identity, halfExtents, overlapMask))
                continue;

            var z = SpawnUtil.InstantiateBudgeted(prefab.gameObject, p.position, Quaternion.identity, transform).GetComponent<EnemyZombie>();

            // wire nearest two patrol points (so it starts roaming)
            if (patrolPoints != null && patrolPoints.Length >= 2)
            {
                Transform a = null, b = null;
                float best = float.MaxValue, second = float.MaxValue;
                foreach (var pt in patrolPoints)
                {
                    float d = (pt.position - p.position).sqrMagnitude;
                    if (d < best) { second = best; b = a; best = d; a = pt; }
                    else if (d < second) { second = d; b = pt; }
                }
                z.patrolPointA = a;
                z.patrolPointB = b;
            }

            spawned++;
        }
    }
}
