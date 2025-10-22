using System.Collections.Generic;
using UnityEngine;

public class ImpactFxPool : MonoBehaviour
{
    [System.Serializable]
    public struct Entry
    {
        public ImpactMaterial material;
        public GameObject prefab; // must have PooledImpactFx
        public int preload;
    }

    public static ImpactFxPool Instance { get; private set; }

    [Tooltip("Map impact material -> pooled prefab")]
    public List<Entry> entries = new();

    readonly Dictionary<ImpactMaterial, Queue<GameObject>> pools = new();
    readonly Dictionary<ImpactMaterial, GameObject> prefabs = new();

    void Awake()
    {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        foreach (var e in entries)
        {
            if (!e.prefab) continue;
            prefabs[e.material] = e.prefab;
            var q = new Queue<GameObject>(Mathf.Max(1, e.preload));
            pools[e.material] = q;

            for (int i = 0; i < e.preload; i++)
            {
                var go = Instantiate(e.prefab, transform);
                go.SetActive(false);
                q.Enqueue(go);
            }
        }
    }

    public GameObject Spawn(ImpactMaterial mat, Vector3 pos, Vector3 normal)
    {
        if (!prefabs.TryGetValue(mat, out var prefab))
            prefab = prefabs.TryGetValue(ImpactMaterial.Default, out var def) ? def : null;
        if (!prefab) return null;

        var q = pools[mat];
        GameObject go = q.Count > 0 ? q.Dequeue() : Instantiate(prefab, transform);
        go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(normal));
        var token = go.GetComponent<ImpactFxToken>() ?? go.AddComponent<ImpactFxToken>();
        token.material = mat;
        go.SetActive(true);
        return go;
    }

    public void Return(GameObject go)
    {
        if (!go) return;
        var token = go.GetComponent<ImpactFxToken>();
        var mat = token ? token.material : ImpactMaterial.Default;

        if (!pools.TryGetValue(mat, out var q))
        {
            // fallback to default pool if unknown
            if (!pools.TryGetValue(ImpactMaterial.Default, out q))
            {
                go.SetActive(false);
                go.transform.SetParent(transform, false);
                return;
            }
        }

        go.SetActive(false);
        go.transform.SetParent(transform, false);
        q.Enqueue(go);
    }
}
