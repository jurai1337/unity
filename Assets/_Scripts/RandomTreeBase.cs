using System.Collections.Generic;
using UnityEngine;

public class RandomTreeBase : MonoBehaviour
{
    [Header("Use existing child objects as variants (leave empty to auto-collect)")]
    [SerializeField] List<GameObject> childVariants = new List<GameObject>();

    [Header("Deterministic picking (same result for same base)")]
    public bool deterministicByWorldPos = true;
    public int seedOffset = 0;

    void Awake()
    {
        if (childVariants.Count == 0)
        {
            foreach (Transform t in transform)
                childVariants.Add(t.gameObject);
        }

        if (childVariants.Count == 0) return;

        // turn all off
        foreach (var v in childVariants) if (v) v.SetActive(false);

        // pick one
        int idx = PickIndex(childVariants.Count);
        if (childVariants[idx]) childVariants[idx].SetActive(true);
    }

    int PickIndex(int count)
    {
        if (!deterministicByWorldPos)
            return Random.Range(0, count);

        unchecked
        {
            // tiny stable hash of world position + seed
            Vector3 p = transform.position;
            int h = 17;
            h = h * 31 + seedOffset;
            h = h * 31 + Mathf.RoundToInt(p.x * 100f);
            h = h * 31 + Mathf.RoundToInt(p.y * 100f);
            h = h * 31 + Mathf.RoundToInt(p.z * 100f);
            if (h < 0) h = -h;
            return h % count;
        }
    }
}
