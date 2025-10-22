using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class VariantGate : MonoBehaviour
{
    [Tooltip("Names of allowed variants under Buildings/Left (e.g., VariantA, VariantB). Leave empty to ignore left.")]
    public List<string> leftAnyOf = new List<string>();

    [Tooltip("Names of allowed variants under Buildings/Right (e.g., VariantA, VariantB). Leave empty to ignore right.")]
    public List<string> rightAnyOf = new List<string>();

    [Tooltip("If true, object will be active only when conditions match. If false, object will be inactive when conditions match.")]
    public bool activateWhenMatched = true;

    [NonSerialized] public HashSet<string> leftSet;
    [NonSerialized] public HashSet<string> rightSet;

    public void CacheSets()
    {
        if (leftSet == null) leftSet = new HashSet<string>(leftAnyOf ?? Enumerable.Empty<string>());
        if (rightSet == null) rightSet = new HashSet<string>(rightAnyOf ?? Enumerable.Empty<string>());
    }
}
