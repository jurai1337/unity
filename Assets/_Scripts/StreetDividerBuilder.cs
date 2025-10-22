using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class PeriodicRule
{
    public List<GameObject> prefabs;
    public float interval = 1f; // Can be < 1 (e.g. 0.2)
    public float offset = 0f;
}

public class StreetDividerBuilder : MonoBehaviour
{
    public GameObject startEdgePrefab;
    public GameObject endEdgePrefab;
    public GameObject loopPrefab;

    [Header("Decorations")]
    public List<GameObject> startEndDecor;

    [Header("Periodic Props")]
    public List<PeriodicRule> periodicRules = new();

    [Header("Random Props")]
    public List<GameObject> randomProps;

    [Header("Layout")]
    [Range(1, 10)]
    public int lengthInTiles = 3;

    public float segmentLength = 5f;

    [ContextMenu("Build Divider")]
    public void BuildDivider()
    {
        ClearChildren();

        float z = 0f;

        // Start
        var start = Instantiate(startEdgePrefab, transform);
        start.transform.localPosition = new Vector3(0, 0, z + 5f);
        AddStartEndDecor(start.transform, true);
        z += segmentLength;

        // Loop segments
        for (int i = 0; i < lengthInTiles; i++)
        {
            var loop = Instantiate(loopPrefab, transform);
            loop.transform.localPosition = new Vector3(0, 0, z);

            TrySpawnPeriodicProps(loop.transform, z);
            TrySpawnRandomProp(loop.transform);

            z += segmentLength;
        }

        // End
        var end = Instantiate(endEdgePrefab, transform);
        end.transform.localPosition = new Vector3(0, 0, z);
        AddStartEndDecor(end.transform, false);
        AddMiddleLaneBlocker();
    }
    void AddMiddleLaneBlocker()
    {
        var blocker = gameObject.GetComponent<MiddleLaneBlocker>();
        if (blocker == null)
            blocker = gameObject.AddComponent<MiddleLaneBlocker>();

        float totalLength = segmentLength * (lengthInTiles + 2); // +2 for start & end
        blocker.forwardLength = totalLength;
        blocker.zOriginOffset = transform.localPosition.z; // usually zero unless prefab offset
    }
    void TrySpawnPeriodicProps(Transform parent, float baseZ)
    {
        foreach (var rule in periodicRules)
        {
            if (rule.prefabs == null || rule.prefabs.Count == 0 || rule.interval <= 0f)
                continue;

            int count = Mathf.FloorToInt(segmentLength / rule.interval);
            for (int i = 0; i <= count; i++)
            {
                float zOffset = rule.offset + i * rule.interval;
                float localZ = Mathf.Clamp(zOffset, 0f, segmentLength);

                GameObject prefab = rule.prefabs[Random.Range(0, rule.prefabs.Count)];
                var obj = Instantiate(prefab, parent);
                obj.transform.localPosition = new Vector3(0, 0, localZ);
                obj.transform.localRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
            }
        }
    }

    void TrySpawnRandomProp(Transform parent)
    {
        if (randomProps.Count == 0 || Random.value > 0.4f) return;

        var prefab = randomProps[Random.Range(0, randomProps.Count)];
        var obj = Instantiate(prefab, parent);
        obj.transform.localPosition = Vector3.up * 0f + Vector3.forward * Random.Range(-2f, 2f);
        obj.transform.localRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
    }

    void AddStartEndDecor(Transform parent, bool isStart)
    {
        if (startEndDecor.Count == 0) return;

        var decor = startEndDecor[Random.Range(0, startEndDecor.Count)];
        var obj = Instantiate(decor, parent);
        obj.transform.localPosition = Vector3.up * 0f + Vector3.forward * -2.2f;
        obj.transform.localRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
    }

    void ClearChildren()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
            DestroyImmediate(transform.GetChild(i).gameObject);
    }
}
