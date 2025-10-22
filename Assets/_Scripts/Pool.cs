using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class Pool : MonoBehaviour
{
    public static Pool I;

    [System.Serializable]
    public class PrewarmEntry
    {
        public GameObject prefab;
        public int count = 4;
    }

    [Header("Prewarm")]
    public List<PrewarmEntry> prewarm = new List<PrewarmEntry>();

    Transform _root;
    readonly Dictionary<int, Queue<GameObject>> _queues = new Dictionary<int, Queue<GameObject>>();
    readonly Dictionary<GameObject, int> _prefabId = new Dictionary<GameObject, int>();

    void Awake()
    {
        if (I != null && I != this) { Destroy(gameObject); return; }
        I = this;
        _root = new GameObject("[POOL_ROOT]").transform;
        _root.SetParent(transform, false);

        // create queues
        for (int i = 0; i < prewarm.Count; i++)
        {
            var e = prewarm[i];
            if (!e.prefab) continue;
            var id = GetId(e.prefab);
            var q = GetQueue(id);
            for (int n = 0; n < e.count; n++)
            {
                var go = CreateNew(e.prefab, id);
                go.SetActive(false);
                go.transform.SetParent(_root, false);
                q.Enqueue(go);
            }
        }
    }

    int GetId(GameObject prefab)
    {
        if (!_prefabId.TryGetValue(prefab, out int id))
        {
            id = prefab.GetInstanceID();
            _prefabId[prefab] = id;
        }
        return id;
    }

    Queue<GameObject> GetQueue(int id)
    {
        if (!_queues.TryGetValue(id, out var q))
        {
            q = new Queue<GameObject>(8);
            _queues[id] = q;
        }
        return q;
    }

    GameObject CreateNew(GameObject prefab, int id)
    {
        var go = Instantiate(prefab);
        var po = go.GetComponent<PooledObject2>();
        if (!po) po = go.AddComponent<PooledObject2>();
        po.prefabSource = prefab;
        return go;
    }

    // API

    public static GameObject Spawn(GameObject prefab, Vector3 pos, Quaternion rot, Transform parent = null)
    {
        if (I == null) { Debug.LogWarning("Pool missing in scene"); return Object.Instantiate(prefab, pos, rot, parent); }
        if (prefab == null) { Debug.LogError("Pool.Spawn: null prefab"); return null; }

        // if someone passed a destroyed/scene instance, try to recover its source
        if (!prefab || prefab.scene.IsValid())
        {
            var po2 = prefab ? prefab.GetComponent<PooledObject2>() : null;
            if (po2 && po2.prefabSource) prefab = po2.prefabSource;
            else { Debug.LogError("Pool.Spawn received a scene or destroyed instance. Assign a prefab asset."); return null; }
        }

        int id = I.GetId(prefab);
        var q = I.GetQueue(id);

        GameObject go;
        if (q.Count > 0)
        {
            go = q.Dequeue();
        }
        else
        {
            go = I.CreateNew(prefab, id);
        }

        var tr = go.transform;
        tr.SetParent(parent, false);
        tr.SetPositionAndRotation(pos, rot);
        go.SetActive(true);

        var po = go.GetComponent<PooledObject2>();
        if (po) po.OnSpawned();

        return go;
    }

    public static void Despawn(GameObject go)
    {
        if (I == null || go == null) return;
        var po = go.GetComponent<PooledObject2>();
        if (!po || !po.prefabSource)
        {
            // not pooled or prefab unknown, just disable
            go.SetActive(false);
            go.transform.SetParent(I._root, false);
            return;
        }

        int id = I.GetId(po.prefabSource);
        var q = I.GetQueue(id);

        po.OnDespawned();
        go.SetActive(false);
        go.transform.SetParent(I._root, false);
        q.Enqueue(go);
    }

    public static void Return(MonoBehaviour owner, float delay)
    {
        if (!owner || !owner.gameObject.activeInHierarchy) return;
        owner.StartCoroutine(I.ReturnCo(owner.gameObject, delay));
    }

    public static void Return(PooledObject2 po, float delay)
    {
        if (!po || !po.gameObject.activeInHierarchy) return;
        po.StartCoroutine(I.ReturnCo(po.gameObject, delay));
    }

    IEnumerator ReturnCo(GameObject go, float t)
    {
        yield return new WaitForSeconds(t);
        Despawn(go);
    }
}
