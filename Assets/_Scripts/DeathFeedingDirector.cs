using UnityEngine;
using System.Collections.Generic;

public class DeathFeedingDirector : MonoBehaviour
{
    
    [Header("Feeding Reachability")]
    [Tooltip("If the corpse is higher than this above ground at a zombie's slot, that zombie will skip feeding.")]
    public float maxCorpseHeightToFeed = 0.7f;

    [Tooltip("Layers considered 'solid obstacles' that would block crawl-to-corpse.")]
    public LayerMask obstacleMask;
    [Header("Feeding Reachability")]

           // include cars, poles, etc.
    public float linecastHeight = 0.4f;        // small height above ground for LOS check
    public float planarY = 0f;
    [Tooltip("Ray height to check from slot to corpse when testing obstacles.")]

    [Header("Feeder Sources")]
    public bool reuseNearestZombies = true;
    public int reuseCount = 2;
    public float reuseRadius = 8f;

    [Header("Spawning")]
    public EnemyZombie feederPrefab; // same rig, configured with feeding anim    
    public float spawnBehindDistance = 6f;  // behind the player/camera
    public float spawnLateralJitter = 2f;
    public float spawnHeightSnap = 2f;      // raycast down to ground
    public LayerMask groundMask;
    public int minSpawn = 1;
    public int maxSpawn = 5;

    [Header("Feeding Ring")]
    public float ringRadius = 0.8f;
    public float ringRandom = 0.25f;

    private void OnEnable() => PlayerDeathEvents.OnPlayerDied += HandlePlayerDeath;
    private void OnDisable() => PlayerDeathEvents.OnPlayerDied -= HandlePlayerDeath;

    void HandlePlayerDeath(Transform player, Vector3 deathPoint)
    {
        float corpseGroundY = SnapToGround(deathPoint).y;
        if (Mathf.Abs(player.position.y - corpseGroundY) > maxCorpseHeightToFeed * 1.2f)
        {
            // too high: skip spawning/feeding entirely this time
            return;
        }
        // 1) decide how many feeders we want this time
        int desiredCount = Random.Range(minSpawn, maxSpawn + 1); // inclusive 1, exclusive 6  gives 1..5

        // 2) collect feeders
        List<EnemyZombie> feeders = new List<EnemyZombie>();

        if (reuseNearestZombies)
            feeders.AddRange(FindNearestAliveZombies(deathPoint, reuseRadius, reuseCount));

        int needToSpawn = Mathf.Max(0, desiredCount - feeders.Count);

        // 3) spawn offscreen behind camera/player
        for (int i = 0; i < needToSpawn; i++)
        {
            Vector3 spawn = ComputeBehindSpawn(player);
            spawn = SnapToGround(spawn);
            var z = Instantiate(feederPrefab, spawn, Quaternion.LookRotation(player.forward));
            feeders.Add(z);
        }

        // 4) assign ring slots and command feeding
        int assigned = 0;
        for (int i = 0; i < feeders.Count; i++)
        {
            float angle = (Mathf.PI * 2f) * (i / Mathf.Max(1f, feeders.Count));
            float jitter = Random.Range(-ringRandom, ringRandom);
            float r = Mathf.Max(0.2f, ringRadius + jitter);

            Vector3 localOffset = new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r);

            // Planar slot
            Vector3 slotWorld = player.position + localOffset;
            slotWorld.y = planarY;

            // Corpse vertical gap relative to ground
            float verticalGap = Mathf.Abs(player.position.y - planarY);
            if (verticalGap > maxCorpseHeightToFeed)
                continue;

            // Clear line of sight at a small height above ground (avoid wedged-between-cars)
            Vector3 a = slotWorld + Vector3.up * linecastHeight;
            Vector3 b = (player.position + Vector3.up * linecastHeight);
            if (Physics.Linecast(a, b, out var hit, obstacleMask, QueryTriggerInteraction.Ignore))
                continue;

            feeders[i].forcePlanar = true;               // ensure the zombie is planar too
            feeders[i].planarY = planarY;
            feeders[i].BeginFeeding(player, localOffset);
            assigned++;
        }

    }


    List<EnemyZombie> FindNearestAliveZombies(Vector3 point, float radius, int max)
    {
        List<EnemyZombie> list = new List<EnemyZombie>();
        float rSqr = radius * radius;
        foreach (var z in EnemyZombie.AllZombies) // you already maintain this list
        {
            if (!z || !z.isAlive) continue;
            if (z.currentState == EnemyZombie.ZombieState.Dead) continue;
            if ((z.transform.position - point).sqrMagnitude <= rSqr)
                list.Add(z);
        }
        list.Sort((a, b) =>
            Vector3.SqrMagnitude(a.transform.position - point)
          .CompareTo(Vector3.SqrMagnitude(b.transform.position - point)));
        if (list.Count > max) list.RemoveRange(max, list.Count - max);
        return list;
    }

    Vector3 ComputeBehindSpawn(Transform player)
    {
        // behind relative to camera if available, otherwise player forward
        Vector3 backDir = Camera.main ? -Camera.main.transform.forward : -player.forward;
        backDir.y = 0f; backDir.Normalize();

        Vector3 basePos = player.position + backDir * spawnBehindDistance;
        basePos += player.right * Random.Range(-spawnLateralJitter, spawnLateralJitter);
        return basePos;
    }

    Vector3 SnapToGround(Vector3 pos)
    {
        if (Physics.Raycast(pos + Vector3.up * spawnHeightSnap, Vector3.down, out var hit, spawnHeightSnap * 2f, groundMask))
            return new Vector3(pos.x, hit.point.y, pos.z);
        return pos;
    }
}
