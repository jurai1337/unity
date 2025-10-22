using System.Collections;
using UnityEngine;

public class SpecialPropsController : MonoBehaviour
{
    [SerializeField] string leftPath = "Buildings/Left";
    [SerializeField] string rightPath = "Buildings/Right";

    VariantGate[] _gates;

    void Awake()
    {
        _gates = GetComponentsInChildren<VariantGate>(true);
        foreach (var g in _gates) g.CacheSets();
    }

    // Safe default in case nobody calls us explicitly (wait a frame so variants are applied)
    IEnumerator Start() { yield return null; EvaluateNow(); }

    public void EvaluateNow()
    {
        var root = transform.root;
        var left = root.Find(leftPath);
        var right = root.Find(rightPath);

        string leftActive = GetActiveVariantLeafName(left);
        string rightActive = GetActiveVariantLeafName(right);

        foreach (var g in _gates)
        {
            // If list is empty, we don't constrain that side.
            bool leftOk = g.leftSet == null || g.leftSet.Count == 0 || (leftActive != null && g.leftSet.Contains(leftActive));
            bool rightOk = g.rightSet == null || g.rightSet.Count == 0 || (rightActive != null && g.rightSet.Contains(rightActive));
            bool match = leftOk && rightOk;

            g.gameObject.SetActive(g.activateWhenMatched ? match : !match);
        }
    }

    static string GetActiveVariantLeafName(Transform sideRoot)
    {
        if (!sideRoot) return null;
        // Find the first active VariantMetadata leaf (your generator activates exactly one)
        var leaves = sideRoot.GetComponentsInChildren<VariantMetadata>(true);
        foreach (var vm in leaves)
            if (vm.gameObject.activeInHierarchy)
                return vm.gameObject.name; // e.g., "VariantA"
        return null;
    }
}