using UnityEngine;

[DefaultExecutionOrder(-100)]
public class LaneTrafficDirector : MonoBehaviour
{
    public static LaneTrafficDirector Instance { get; private set; }

    [Header("Lanes")]
    public int laneCount = 3;
    public int startCorridorLane = 0;        // center by default

    [Header("Corridor motion")]
    [Range(0f, 1f)] public float driftChancePerTile = 0.25f;  // chance to move corridor by ±1
    public int maxCorridorZigzag = 1;        // only step by 1 lane each move
    public int minTilesBeforeDrift = 2;      // keep it stable for at least N tiles

    [Header("Densities")]
    [Range(0f, 1f)] public float corridorFill = 0.25f; // how often to place a car in the corridor
    [Range(0f, 1f)] public float jamFill = 0.85f; // how often to place a car in jam lanes
    public float noiseAmplitude = 0.15f;              // to break repetition

    [Header("Corridor gap")]
    public int corridorFrontGap = 3;      // leave first N points empty in the corridor (big breath)
    public int corridorExtraRandomGaps = 1; // extra empty spots deeper into the lane

    [Header("Crossing safety")]
    public int guaranteedGapsPerJamLane = 1;   // ensure at least these many holes per lane

    int currentCorridorLane;
    int tilesSinceLastDrift = 999;

    void Awake()
    {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        currentCorridorLane = Mathf.Clamp(startCorridorLane, 0, laneCount - 1);
    }

    public int GetCorridorLaneForNextTile()
    {
        do
        {
            if (tilesSinceLastDrift >= minTilesBeforeDrift && Random.value < driftChancePerTile)
            {
                int step = Random.value < 0.5f ? -1 : +1;
                currentCorridorLane = Mathf.Clamp(currentCorridorLane + step, 0, laneCount - 1);
                tilesSinceLastDrift = 0;
            }
            else
            {
                tilesSinceLastDrift++;
            }
        } while (currentCorridorLane == 1); // skip middle lane

        return currentCorridorLane;
    }

    public float GetLaneFill(int laneIndex, float seed)
    {
        // corridor vs jam baseline
        float baseFill = (laneIndex == currentCorridorLane) ? corridorFill : jamFill;

        // add a little 1D noise (seed can be tileZ or tile index)
        float noise = (Mathf.PerlinNoise(seed, laneIndex * 0.173f) - 0.5f) * 2f * noiseAmplitude;
        return Mathf.Clamp01(baseFill + noise);
    }
    // Call this once per tile before ObstacleSpawner runs (e.g., in your generator)
    public void AutoTune(LaneTrafficDirector d, float playerSpeed, int pointsPerLane)
    {
        // More speed -> bigger breath
        d.corridorFrontGap = Mathf.Clamp(
            Mathf.RoundToInt(Mathf.Lerp(2f, 5f, Mathf.InverseLerp(6f, 12f, playerSpeed))),
            1, Mathf.Max(2, pointsPerLane - 1)
        );

        // Keep corridor density sensible relative to point density
        float baseFill = Mathf.Lerp(0.22f, 0.32f, Mathf.InverseLerp(3, 7, pointsPerLane));
        d.corridorFill = baseFill;

        // Slightly increase drift as speed rises
        d.driftChancePerTile = Mathf.Lerp(0.2f, 0.35f, Mathf.InverseLerp(6f, 12f, playerSpeed));
    }

}
