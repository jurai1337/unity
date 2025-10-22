using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum TileSequenceType
{
    Standalone,
    Sequence,
    Mixed
}
public enum TileRole
{
    None,           // normal road tiles (standalone/sequence/mixed) + crossroads
    RoadEnd,        // leads into narrow
    NarrowStandalone,
    NarrowSequence, // has Buildings/{Left,Right} with SequenceStart/Middle/End
    RoadStart       // comes after any narrow
}
public enum TileType
{
    Normal,
    Crossroad
}
public class TileMetadata : MonoBehaviour
{
    public TileSequenceType sequenceType = TileSequenceType.Standalone;
    public string theme;
    public TileType tileType;
    [Range(1, 100)]
    public int spawnWeight = 10;
    public bool allowMiddleLaneDivider = true;
    public TileRole role = TileRole.None;

}

