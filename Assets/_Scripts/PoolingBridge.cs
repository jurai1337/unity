using UnityEngine;

public static class PoolingBridge
{
    public static GameObject Spawn(GameObject prefab, ObjectPool legacyPool = null,
                               Vector3? pos = null, Quaternion? rot = null, Transform parent = null)
    {
        Vector3 p = pos ?? Vector3.zero;
        Quaternion r = rot ?? Quaternion.identity;

        // Recover from scene instance
        if (prefab && prefab.scene.IsValid())
        {
            var po2 = prefab.GetComponent<PooledObject2>();
            if (po2 && po2.prefabSource) prefab = po2.prefabSource;
            else Debug.LogError($"PoolingBridge.Spawn: '{prefab.name}' is a scene object. Use a prefab asset.");
        }
        // Prefer the new global Pool
        if (Pool.I != null) return Pool.Spawn(prefab, p, r, parent);

        // Fallback to legacy per-prefab ObjectPool if present
        if (legacyPool != null)
        {
            var go = legacyPool.Get();
            var t = go.transform;
            t.SetParent(parent, false);
            t.SetPositionAndRotation(p, r);
            return go;
        }

        // Last resort
        return Object.Instantiate(prefab, p, r, parent);
    }

    public static void Despawn(GameObject go)
    {
        if (!go) return;

        // New pool
        var po2 = go.GetComponent<PooledObject2>();
        if (po2) { Pool.Despawn(go); return; }

        // Legacy pool
        var po = go.GetComponent<PooledObject>();
        if (po) { po.Release(); return; }

        // Not pooled
        Object.Destroy(go);
    }
}
