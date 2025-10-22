using System.Collections.Generic;
using UnityEngine;

public class ObjectPool : MonoBehaviour
{
    [Header("Setup")]
    public GameObject prefab;
    public int prewarm = 0;
    public bool dontDestroyOnLoad = false;

    private readonly Queue<PooledObject> _q = new Queue<PooledObject>();

    void Awake()
    {
        if (dontDestroyOnLoad) DontDestroyOnLoad(gameObject);
        if (prefab == null) return;

        for (int i = 0; i < prewarm; i++)
            _q.Enqueue(CreateOne());
    }

    PooledObject CreateOne()
    {
        var go = Instantiate(prefab, transform);
        go.SetActive(false);
        var p = go.GetComponent<PooledObject>();
        if (p == null) p = go.AddComponent<PooledObject>();
        p.pool = this;
        return p;
    }

    public GameObject Get()
    {
        if (prefab == null) return null;
        var p = _q.Count > 0 ? _q.Dequeue() : CreateOne();
        p.gameObject.SetActive(true);
        return p.gameObject;
    }

    public void Release(PooledObject p)
    {
        if (p == null) return;
        p.gameObject.SetActive(false);
        p.transform.SetParent(transform, false);
        _q.Enqueue(p);
    }
}
