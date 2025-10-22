using System;
using System.Linq;
using UnityEngine;

public class VariantComboActivator : MonoBehaviour
{
    [Header("Where to look (auto-filled if empty)")]
    public Transform buildingsLeft;    // tileRoot/Buildings/Left
    public Transform buildingsRight;   // tileRoot/Buildings/Right
    [Header("Debug")]
    public bool debugLog;
    [Header("What to activate (defaults to this GameObject)")]
    public GameObject[] targets;

    [Serializable]
    public class ComboRule
    {
        public Transform[] leftAllowedRefs;
        public string[] leftAllowedNames;

        public Transform[] rightAllowedRefs;
        public string[] rightAllowedNames;

        // Runtime-resolved sets (names only)
        [NonSerialized] public string[] _leftNames;
        [NonSerialized] public string[] _rightNames;
    }

    [Header("Rules (ANY rule that matches will activate)")]
    public ComboRule[] rules;

    [Header("Behavior")]
    [Tooltip("If no rule matches, targets are disabled.")]
    public bool disableWhenNoMatch = true;

    [Tooltip("Auto-evaluate on enable (after one frame).")]
    public bool autoEvaluateOnEnable = true;

    [Tooltip("Re-evaluate whenever a child is enabled/disabled under Buildings/Left/Right.")]
    public bool recheckOnChildrenChange = true;

    void Reset()
    {
        targets = new[] { gameObject };
    }

    void OnEnable()
    {
        if (targets == null || targets.Length == 0) targets = new[] { gameObject };
        if (autoEvaluateOnEnable) StartCoroutine(DeferredEvaluate());
    }

    System.Collections.IEnumerator DeferredEvaluate()
    {
        // Wait one frame so generator has applied variants on this tile instance
        yield return null;
        EvaluateNow();
    }

    void OnTransformChildrenChanged()
    {
        if (!recheckOnChildrenChange) return;
        // If the change happened under our Buildings folders, re-evaluate
        if (!buildingsLeft || !buildingsRight)
        {
            var root = transform.root;
            buildingsLeft = buildingsLeft ? buildingsLeft : root.Find("Buildings/Left");
            buildingsRight = buildingsRight ? buildingsRight : root.Find("Buildings/Right");
        }
        EvaluateNow();
    }

    /// <summary> Call manually if you spawn this prop AFTER variants were applied. </summary>
    public void EvaluateNow()
    {
        if (!buildingsLeft || !buildingsRight)
        {
            // auto-find from tile root
            var root = transform.root;
            buildingsLeft = buildingsLeft ? buildingsLeft : root.Find("Buildings/Left");
            buildingsRight = buildingsRight ? buildingsRight : root.Find("Buildings/Right");
        }

        var leftActive = GetActiveChild(buildingsLeft);
        var rightActive = GetActiveChild(buildingsRight);

        bool match = RulesMatch(leftActive, rightActive);
        if (debugLog)
        {
            System.Text.StringBuilder sb = new();
            sb.Append($"[VariantCombo] {name}\n  Left:\n");
            DumpVariantChildren(buildingsLeft, sb);
            sb.Append("  Right:\n");
            DumpVariantChildren(buildingsRight, sb);
            Debug.Log(sb.ToString());
        }


        if (disableWhenNoMatch)
            SetTargetsActive(match);
        else if (match)
            SetTargetsActive(true); // don't force-off if you prefer manual control elsewhere
    }
    static void DumpVariantChildren(Transform side, System.Text.StringBuilder sb)
    {
        if (!side) { sb.Append("    <none>\n"); return; }
        for (int i = 0; i < side.childCount; i++)
        {
            var c = side.GetChild(i);
            int r = CountEnabledRenderers(c);
            sb.AppendFormat("    {0}  active={1}  enabledRenderers={2}\n",
                c.name, c.gameObject.activeInHierarchy, r);
        }
    }
    static Transform GetActiveChild(Transform parent)
    {
        if (!parent) return null;

        // 1) Prefer an explicit tag on an ACTIVE object (descendants allowed)
        var tags = parent.GetComponentsInChildren<ActiveVariantTag>(true);
        for (int i = 0; i < tags.Length; i++)
        {
            var t = tags[i];
            if (t && t.gameObject.activeInHierarchy)
                return t.transform; // definitive
        }

        // 2) Heuristic fallback: most enabled renderers on ACTIVE child
        Transform best = null; int bestCount = -1;
        for (int i = 0; i < parent.childCount; i++)
        {
            var c = parent.GetChild(i);
            if (!c.gameObject.activeInHierarchy) continue;
            int count = CountEnabledRenderers(c);
            if (count > bestCount) { best = c; bestCount = count; }
        }
        if (best) return best;

        // 3) Final fallback: first ACTIVE child
        for (int i = 0; i < parent.childCount; i++)
        {
            var c = parent.GetChild(i);
            if (c.gameObject.activeInHierarchy) return c;
        }
        return null;
    }



    static int CountEnabledRenderers(Transform root)
    {
        int count = 0;
        // MeshRenderer
        var mr = root.GetComponentsInChildren<MeshRenderer>(true);
        for (int i = 0; i < mr.Length; i++)
            if (mr[i].enabled && mr[i].gameObject.activeInHierarchy) count++;
        // SkinnedMeshRenderer
        var smr = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        for (int i = 0; i < smr.Length; i++)
            if (smr[i].enabled && smr[i].gameObject.activeInHierarchy) count++;
        return count;
    }


    void ResolveRuleNames()
    {
        if (rules == null) return;
        for (int i = 0; i < rules.Length; i++)
        {
            var r = rules[i];

            // LEFT
            if ((r._leftNames == null || r._leftNames.Length == 0))
            {
                var fromRefs = (r.leftAllowedRefs ?? Array.Empty<Transform>())
                               .Where(t => t != null).Select(t => t.name);
                var fromNames = (r.leftAllowedNames ?? Array.Empty<string>())
                               .Where(s => !string.IsNullOrEmpty(s));
                r._leftNames = fromRefs.Concat(fromNames).Distinct().ToArray();
            }

            // RIGHT
            if ((r._rightNames == null || r._rightNames.Length == 0))
            {
                var fromRefs = (r.rightAllowedRefs ?? Array.Empty<Transform>())
                               .Where(t => t != null).Select(t => t.name);
                var fromNames = (r.rightAllowedNames ?? Array.Empty<string>())
                               .Where(s => !string.IsNullOrEmpty(s));
                r._rightNames = fromRefs.Concat(fromNames).Distinct().ToArray();
            }
        }
    }

    bool RulesMatch(Transform leftActive, Transform rightActive)
    {
        ResolveRuleNames();

        if (rules == null || rules.Length == 0) return false;
        string leftName = leftActive ? leftActive.name : null;
        string rightName = rightActive ? rightActive.name : null;

        foreach (var r in rules)
        {
            // Empty list means "no constraint" for that side
            bool leftOk = (r._leftNames == null || r._leftNames.Length == 0)
                           || (!string.IsNullOrEmpty(leftName) && Array.IndexOf(r._leftNames, leftName) >= 0);

            bool rightOk = (r._rightNames == null || r._rightNames.Length == 0)
                           || (!string.IsNullOrEmpty(rightName) && Array.IndexOf(r._rightNames, rightName) >= 0);

            if (leftOk && rightOk) return true;
        }
        return false;
    }

    void SetTargetsActive(bool on)
    {
        if (targets == null) return;
        foreach (var t in targets) if (t) t.SetActive(on);
    }

#if UNITY_EDITOR
    [ContextMenu("Test Now (Editor)")]
    void TestNowContextMenu()
    {
        EvaluateNow();
        Debug.Log($"[VariantComboActivator] {name} - {(targets != null && targets.Length > 0 ? targets[0].activeSelf : false)}");
    }
#endif
}
