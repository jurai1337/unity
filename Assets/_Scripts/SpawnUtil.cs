using UnityEngine;

public static class SpawnUtil
{
    static EndlessLevelGenerator _elg;
    public static void Register(EndlessLevelGenerator elg) => _elg = elg;
    /// Returns a conservative half-extents box for collision checks using the prefab's renderers.
    public static Vector3 GetHalfExtents(GameObject prefab, float padding = 0.1f)
    {
        var rends = prefab.GetComponentsInChildren<Renderer>(true);
        if (rends.Length == 0) return Vector3.one * 0.5f;

        Bounds b = rends[0].bounds;
        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
        return b.extents + Vector3.one * padding;
    }
    public static GameObject InstantiateBudgeted(GameObject prefab, Vector3 pos, Quaternion rot, Transform parent)
    {
        var go = Object.Instantiate(prefab, pos, rot, parent);
        _elg?.SendMessage("CountInstantiate", SendMessageOptions.DontRequireReceiver);
        return go;
    }
    /// True if no collider overlaps this box (uses world pos + rotation).
    public static bool CanSpawnBox(Vector3 pos, Quaternion rot, Vector3 halfExtents, LayerMask mask)
    {
        return !Physics.CheckBox(pos, halfExtents, rot, mask, QueryTriggerInteraction.Ignore);
    }
}
