using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public enum VariantType
{
    Standalone,
    SequenceStart,
    SequenceMiddle,
    SequenceEnd
}

public class VariantMetadata : MonoBehaviour
{
    public VariantType type = VariantType.SequenceStart;
    public string theme; // Optional if you want to group sequences
}

