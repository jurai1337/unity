using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class MiddleLaneObstacleData
{
    public enum MiddleObstacleType
    {
        Static,      // Non-blocking: trash bins, cones
        Blocker,     // Blocking: dividers, concrete blocks
        Hazard,      // Dangerous: manholes, electric plates
        Animated     // Dynamic: moving bins or signs
    }
    public GameObject prefab;
    public MiddleObstacleType type;
    public float weight = 1f;
    public bool allowCluster = false; // can appear next to another?
    public bool spanMultipleTiles = true;
}
