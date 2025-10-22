using System.Collections.Generic;
using UnityEngine;

public static class SimplePool
{
    class Pool
    {
        public readonly Stack<GameObject> stack = new();
        public readonly Transform root;
        public Pool(string name)
        {
            var go = new GameObject($"__Pool__{name}");
            Object.DontDestroyOnLoad(go);
            root = go.transform;
        }
    }

    static readonly Dictionary<GameObject, Pool> _poolsByPrefab = new();
    static readonly Dictionary<GameObject, GameObject> _prefabOfInstance = new(); // instance -> prefab

    static Pool GetPool(GameObject prefab)
    {
        if (!_poolsByPrefab.TryGetValue(prefab, out var pool))
        {
            pool = new Pool(prefab.name);
            _poolsByPrefab[prefab] = pool;
        }
        return pool;
    }

    public static GameObject Get(GameObject prefab, Vector3 pos, Quaternion rot)
    {
        var pool = GetPool(prefab);
        GameObject go = pool.stack.Count > 0 ? pool.stack.Pop() : Object.Instantiate(prefab);
        _prefabOfInstance[go] = prefab;
        var t = go.transform;
        t.SetPositionAndRotation(pos, rot);
        t.SetParent(null, false);
        go.SetActive(true);
        return go;
    }

    public static void Release(GameObject instance)
    {
        if (!instance) return;
        if (!_prefabOfInstance.TryGetValue(instance, out var prefab))
        {
            // Unknown instance; just disable & destroy to be safe.
            instance.SetActive(false);
            Object.Destroy(instance);
            return;
        }
        var pool = GetPool(prefab);
        instance.SetActive(false);
        var t = instance.transform;
        t.SetParent(pool.root, false);
        pool.stack.Push(instance);
    }
}
