using UnityEngine;

public enum CarFacingGroup { FacingPlayer, FacingAway }

public class CarSpawnPoint : MonoBehaviour
{
    [Tooltip("0..laneCount-1. Match your Movement/Tile lanes.")]
    public int laneIndex = 0;

    [Tooltip("Which prefab bank this point should use.")]
    public CarFacingGroup facingGroup = CarFacingGroup.FacingAway;

    // Optional: relative Z order along the tile, for nicer clustering rules.
    public int orderInLane = 0;
}

