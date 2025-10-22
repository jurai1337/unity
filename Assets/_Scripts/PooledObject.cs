using UnityEngine;

public class PooledObject : MonoBehaviour
{
    [HideInInspector] public ObjectPool pool;

    public void Release()
    {
        if (pool) pool.Release(this);
        else Destroy(gameObject);
    }
}
