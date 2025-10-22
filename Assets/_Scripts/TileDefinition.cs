using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewTileDefinition", menuName = "Level/Tile Definition")]
public class TileDefinition : ScriptableObject
{
    public string name;
    public GameObject standalonePrefab;

    public GameObject startVariant;
    public GameObject[] middleVariants;
    public GameObject endVariant;

    public bool SupportsSequence => startVariant != null && endVariant != null;
}


