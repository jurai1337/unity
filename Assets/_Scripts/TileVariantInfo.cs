using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TileVariantInfo : MonoBehaviour
{
    public string theme;
   // public SurroundingType type;

    [Tooltip("Names of object types that this variant is compatible with (e.g., 'Park', 'City', etc.)")]
    public string[] compatiblePreviousThemes;
}


