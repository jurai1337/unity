using UnityEngine;
using System.Linq;
using System.Collections.Generic;

public class MiddleLaneObstacleSpawner : MonoBehaviour
{
    [Tooltip("Spawn points for middle lane obstacles")]
    public List<Transform> middleLaneSpawnPoints;

    [Tooltip("Chance to spawn something at each point (0 = never, 1 = always)")]
    [Range(0f, 1f)] public float spawnChance = 0.5f;

    public List<MiddleLaneObstacleData> obstacleData = new();

    // --- New knobs ---
    [Header("Startup Safety")]
    [Tooltip("Disable obstacle spawning on the very first tile after game start.")]
    public bool skipFirstTile = true;

    [Tooltip("Additionally skip if the player is too close to any spawn point (helps avoid instant obstacles on spawn).")]
    public bool skipWhenPlayerNear = true;

    [Tooltip("Distance (world units) under which we skip spawning near the player.")]
    public float nearPlayerDistance = 10f;

    [Tooltip("Player transform; if not set, will try to find by tag 'Player' at runtime.")]
    public Transform player;

    // Static flag so we only skip once per play session
    private static bool s_skippedFirstTileOnce = false;

    void Awake()
    {
        if (!player)
        {
            var go = GameObject.FindGameObjectWithTag("Player");
            if (go) player = go.transform;
        }
    }

    public void SpawnObstacles()
    {
        ClearPreviews();

        // 1) Skip the very first tile once
        if (skipFirstTile && !s_skippedFirstTileOnce)
        {
            s_skippedFirstTileOnce = true;
            // Debug.Log("[MiddleLaneObstacleSpawner] Skipping spawn on first tile after game start.");
            return;
        }

        // 2) Optional: also skip if the player is very near any spawn point
        if (skipWhenPlayerNear && player && IsNearPlayer())
        {
            // Debug.Log("[MiddleLaneObstacleSpawner] Skipping spawn: player is near.");
            return;
        }

        // 3) Respect middle-lane blockers (your original logic)
        if (IsAnySpawnPointBlocked())
        {
            Debug.Log("[MiddleLaneObstacleSpawner] Skipping spawn due to divider blocking.");
            return;
        }

        // 4) Do the actual spawns (unchanged)
        foreach (var point in middleLaneSpawnPoints)
        {
            if (Random.value > spawnChance)
                continue;

            MiddleLaneObstacleData selected = PickWeightedObstacle();
            if (selected == null)
                continue;

            GameObject instance = SpawnUtil.InstantiateBudgeted(selected.prefab, point.position, point.rotation, point);
            instance.name = "Preview_" + selected.prefab.name;
        }
    }

    // Checks minimum distance from player to any spawn point
    bool IsNearPlayer()
    {
        if (middleLaneSpawnPoints == null || middleLaneSpawnPoints.Count == 0) return false;
        float minDist = float.MaxValue;

        Vector3 p = player.position;
        foreach (var sp in middleLaneSpawnPoints)
        {
            if (!sp) continue;
            float d = Vector3.Distance(p, sp.position);
            if (d < minDist) minDist = d;
            if (minDist <= nearPlayerDistance) return true;
        }
        return false;
    }

    void ClearPreviews()
    {
        if (middleLaneSpawnPoints == null || obstacleData == null) return;

        foreach (Transform point in middleLaneSpawnPoints)
        {
            foreach (Transform child in point)
            {
#if UNITY_EDITOR
                if (!Application.isPlaying) { DestroyImmediate(child.gameObject); }
                else { Destroy(child.gameObject); }
#else
    Destroy(child.gameObject);
#endif
            }
        }
    }

    MiddleLaneObstacleData PickWeightedObstacle()
    {
        float total = obstacleData.Sum(o => o.weight);
        float r = Random.Range(0f, total);
        float current = 0f;

        foreach (var item in obstacleData)
        {
            current += item.weight;
            if (r <= current)
                return item;
        }
        return null;
    }

    bool IsAnySpawnPointBlocked()
    {
        bool blocked = false;

        foreach (var blocker in FindObjectsOfType<MiddleLaneBlocker>())
        {
            foreach (var point in middleLaneSpawnPoints)
            {
                if (blocker.IsBlockingPoint(point.position))
                {
                    Debug.Log($"Blocked by divider '{blocker.gameObject.name}' at point {point.name}");
                    blocked = true;
                    break;
                }
            }
            if (blocked) break;
        }

        return blocked;
    }
}
