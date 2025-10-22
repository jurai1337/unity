#if UNITY_EDITOR
using UnityEditor;
#endif

using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ObstacleSpawner : MonoBehaviour
{
    [Header("Prefab Banks")]
    public GameObject[] carFacingPlayerPrefabs;
    public GameObject[] carFacingAwayPrefabs;

    [Header("Safety (optional)")]
    public bool preventOverlaps = true;
    public LayerMask overlapMask;          // Obstacles | Buildings | Zombies
    public float boundsPadding = 0.08f;

    [Header("Runtime")]
    public bool allowSpawning = true;
    [Header("Debug")]
    public bool drawLaneDebug = true;
    Dictionary<int, bool[]> lastSlotTakenPerLane = new();

    [System.Serializable]
    public class CarPattern
    {
        public string name = "Sedan-Van-Bus";
        [Tooltip("The required vehicle categories in order.")]
        public VehicleCategory[] sequence = new VehicleCategory[] { VehicleCategory.Sedan, VehicleCategory.Van, VehicleCategory.Bus };

        [Range(0f, 1f)] public float probability = 0.35f; // how often we try to start this pattern
        [Tooltip("Only attempt starting at indices within this lane range (optional).")]
        public int minStartIndex = 0;
        public int maxStartIndex = 999;

        [Tooltip("If true, require all points in the pattern to exist in the same lane (always true here).")]
        public bool sameLane = true;
    }
    public List<CarPattern> patterns = new List<CarPattern>();
       



    // cache spawn points grouped by lane + facing
    Dictionary<int, List<CarSpawnPoint>> laneFacingPlayer = new();
    Dictionary<int, List<CarSpawnPoint>> laneFacingAway = new();
    readonly List<(int lane, float zMin, float zMax)> myReservations = new();

    void Awake()
    {
        CollectAndSortPoints();
    }

    void Start()
    {
        if (!allowSpawning) return;
        SpawnAccordingToDirector();
    }


    void OnDestroy()
    {
        var mgr = TrafficReservationManager.I;
        if (mgr != null) mgr.ReleaseByOwner(this);
    }

    void CollectAndSortPoints()
    {
        var points = GetComponentsInChildren<CarSpawnPoint>(true);
        foreach (var p in points)
        {
            var dict = (p.facingGroup == CarFacingGroup.FacingPlayer) ? laneFacingPlayer : laneFacingAway;
            if (!dict.TryGetValue(p.laneIndex, out var list)) { list = new List<CarSpawnPoint>(); dict[p.laneIndex] = list; }
            list.Add(p);
        }
        foreach (var kv in laneFacingPlayer) kv.Value.Sort((a, b) => a.orderInLane.CompareTo(b.orderInLane));
        foreach (var kv in laneFacingAway) kv.Value.Sort((a, b) => a.orderInLane.CompareTo(b.orderInLane));
    }
#if UNITY_EDITOR
    private struct DebugPatternPlacement
    {
        public Vector3 position;
        public string name;
        public Color color;
    }
    private List<DebugPatternPlacement> debugPatterns = new();
#endif

    bool TryPlacePatternAtIndex(
    int lane, List<CarSpawnPoint> lanePoints, int startIndex,
    CarPattern pattern, bool[] slotTaken)
    {
        // Simulate & pick concrete indices
        var picks = new List<(int idx, CarSpawnPoint p, GameObject prefab, VehicleFootprint fp, float zMin, float zMax)>();
        float desiredZ = lanePoints[startIndex].transform.position.z; // first car starts here or later

        for (int step = 0; step < pattern.sequence.Length; step++)
        {
            // find the earliest index with centerZ >= desiredZ that can fit this step
            int chosen = -1;
            GameObject chosenPrefab = null;
            VehicleFootprint chosenFp = null;
            float cZMin = 0, cZMax = 0;

            for (int i = startIndex; i < lanePoints.Count; i++)
            {
                var p = lanePoints[i];
                float cZ = p.transform.position.z;
                if (cZ + 0.001f < desiredZ) continue; // keep moving forward

                var bank = (p.facingGroup == CarFacingGroup.FacingPlayer) ? carFacingPlayerPrefabs : carFacingAwayPrefabs;
                var prefab = PickByCategory(bank, pattern.sequence[step]);
                if (!prefab) return false;
                var fpCheck = prefab.GetComponent<VehicleFootprint>();
                if (fpCheck != null && fpCheck.category == VehicleCategory.Bus)
                {
                    if (lane == 1 || lane == 3)
                        continue; // skip this spawn point for bus
                }
                var fp = prefab.GetComponent<VehicleFootprint>();
                int slots = Mathf.Max(1, fp ? fp.slots : 1);
                var anc = fp ? fp.slotAnchor : SlotAnchor.Center;

                int start = ComputeSlotStart(i, slots, anc);
                if (!HasFreeSlots(slotTaken, start, slots)) continue;

                float halfLen = fp ? (fp.length * 0.5f + fp.extraFront + fp.extraBack) : 1.75f;
                float zMin = cZ - halfLen, zMax = cZ + halfLen;

                var mgr = TrafficReservationManager.I;
                if (mgr != null && !mgr.IsFree(lane, zMin, zMax)) continue;

                // optional: quick Physics.CheckBox world overlap test could be placed here

                // we found our candidate
                chosen = i;
                chosenPrefab = prefab;
                chosenFp = fp;
                cZMin = zMin;
                cZMax = zMax;
                break;
            }

            if (chosen < 0) return false; // couldn’t place this step  abort

            picks.Add((chosen, lanePoints[chosen], chosenPrefab, chosenFp, cZMin, cZMax));
#if UNITY_EDITOR
            // Only register once per pattern
            if (picks.Count == 1)
            {
                debugPatterns.Add(new DebugPatternPlacement
                {
                    position = picks[0].p.transform.position,
                    name = pattern.name,
                    color = Color.Lerp(Color.cyan, Color.magenta, Random.value)
                });
            }
#endif
            // next car’s desiredZ = rear of this car + tiny gap
            float thisHalf = chosenFp ? (chosenFp.length * 0.5f + chosenFp.extraFront + chosenFp.extraBack) : 1.75f;
            float thisC = lanePoints[chosen].transform.position.z;
            desiredZ = thisC + thisHalf + 0.2f; // 0.2m tiny visual gap
            startIndex = chosen + 1;              // start search ahead
        }

        // All steps fit  actually spawn & mark
        foreach (var it in picks)
        {
            var fp = it.fp;
            int slots = Mathf.Max(1, fp ? fp.slots : 1);
            var anc = fp ? fp.slotAnchor : SlotAnchor.Center;
            int start = ComputeSlotStart(it.idx, slots, anc);

            // final overlap check (optional)
            if (preventOverlaps)
            {
                Vector3 he = GetHalfExtents(it.prefab, boundsPadding);
                if (Physics.CheckBox(it.p.transform.position, he, it.prefab.transform.rotation, overlapMask, QueryTriggerInteraction.Ignore))
                    return false;
            }

            SpawnUtil.InstantiateBudgeted(it.prefab, it.p.transform.position, it.prefab.transform.rotation, transform);
            MarkSlots(slotTaken, start, slots);
            TrafficReservationManager.I?.Reserve(lane, it.zMin, it.zMax, this);
        }
        return true;
    }


    public void SpawnAccordingToDirector()
    {
#if UNITY_EDITOR
        debugPatterns.Clear();
#endif
        var dir = LaneTrafficDirector.Instance;
        if (!dir) { Debug.LogWarning("LaneTrafficDirector missing."); return; }

        int corridor = dir.GetCorridorLaneForNextTile();
        float seed = transform.position.z * 0.077f + Random.value * 0.013f;

        for (int lane = 0; lane < dir.laneCount; lane++)
        {
            if (lane == 1) continue;
            bool isCorridor = (lane == corridor);
            float fill = dir.GetLaneFill(lane, seed);

            // merge both facing groups for this lane (unchanged)
            List<CarSpawnPoint> lanePoints = new();
            if (laneFacingPlayer.TryGetValue(lane, out var lp)) lanePoints.AddRange(lp);
            if (laneFacingAway.TryGetValue(lane, out var la)) lanePoints.AddRange(la);
            lanePoints.Sort((a, b) => a.orderInLane.CompareTo(b.orderInLane));
            
            // occupancy per index in this lane (for multi-slot vehicles)
            bool[] slotTaken = new bool[lanePoints.Count];
            // --- PATTERN PASS: try to place sequences first ---
            for (int i = 0; i < lanePoints.Count; i++)
            {
                if (slotTaken[i]) continue;

                // Evaluate patterns in random order so one doesn’t always dominate
                var shuffled = patterns.OrderBy(_ => Random.value);
                bool placedAny = false;

                foreach (var pat in shuffled)
                {
                    if (Random.value > pat.probability) continue;
                    if (TryPlacePatternAtIndex(lane, lanePoints, i, pat, slotTaken))
                    {
                        placedAny = true;
                        // advance i to the next free slot
                        while (i < lanePoints.Count && slotTaken[i]) i++;
                        i--; // because for-loop will i++
                        break;
                    }
                }
                if (placedAny) continue;
            }

            // decide which indices we want (same corridor/jam logic as before),
            // but now we’ll honor multi-slot footprints when actually placing.
             bool[] want = BuildOccupancyMask(lanePoints.Count, isCorridor, fill, dir);

            for (int i = 0; i < lanePoints.Count; i++)
            {
                if (!want[i]) continue;
                if (slotTaken[i]) continue;

                var point = lanePoints[i];
                var bank = (point.facingGroup == CarFacingGroup.FacingPlayer) ? carFacingPlayerPrefabs : carFacingAwayPrefabs;
                if (bank == null || bank.Length == 0) continue;

                var prefab = bank[Random.Range(0, bank.Length)];
                var fp = prefab.GetComponent<VehicleFootprint>();
                int slots = Mathf.Max(1, fp ? fp.slots : 1);
                var anc = fp ? fp.slotAnchor : SlotAnchor.Center;
                int start = ComputeSlotStart(i, slots, anc);
                // ensure we have enough free slots ahead in this lane
                if (!HasFreeSlots(slotTaken, start, slots)) continue;

                // compute world Z interval for seam-safe reservation
                // Assumption: road forward = +Z. If your road turns, swap to a per-lane forward.
                float halfLen = fp ? (fp.length * 0.5f + fp.extraFront + fp.extraBack) : 1.75f;
                float z = point.transform.position.z;
                float zMin = z - halfLen;
                float zMax = z + halfLen;

                var mgr = TrafficReservationManager.I;
                if (mgr != null && !mgr.IsFree(lane, zMin, zMax))
                    continue; // would collide with neighbor tile

                // optional physics overlap with environment/other cars that already exist
                if (preventOverlaps)
                {
                    Vector3 halfExtents = GetHalfExtents(prefab, boundsPadding);
                    if (Physics.CheckBox(point.transform.position, halfExtents, prefab.transform.rotation, overlapMask, QueryTriggerInteraction.Ignore))
                        continue;
                }

                // place it (keep authored rotation!)
                var inst = Instantiate(prefab, point.transform.position, prefab.transform.rotation, transform);
                MarkSlots(slotTaken, start, slots);
                // mark slots consumed in this lane
                for (int s = 0; s < slots && i + s < slotTaken.Length; s++) slotTaken[i + s] = true;
                lastSlotTakenPerLane[lane] = (bool[])slotTaken.Clone();

                // register seam reservation
                if (mgr != null)
                {
                    mgr.Reserve(lane, zMin, zMax, this);
                    myReservations.Add((lane, zMin, zMax));
                }
            }
        }
    }
    GameObject PickByCategory(GameObject[] bank, VehicleCategory cat)
    {
        if (bank == null || bank.Length == 0) return null;
        // filter by VehicleFootprint.category
        var candidates = bank.Where(go => {
            var fp = go.GetComponent<VehicleFootprint>();
            return fp != null && fp.category == cat;
        }).ToList();

        if (candidates.Count == 0) return null;
        return candidates[Random.Range(0, candidates.Count)];
    }
    bool[] BuildOccupancyMask(int count, bool isCorridor, float fill, LaneTrafficDirector dir)
    {
        bool[] occupy = new bool[count];
        if (isCorridor)
        {
            for (int i = 0; i < Mathf.Min(dir.corridorFrontGap, count); i++) occupy[i] = false;
            for (int g = 0; g < dir.corridorExtraRandomGaps; g++)
            {
                int idx = Random.Range(dir.corridorFrontGap, Mathf.Max(dir.corridorFrontGap + 1, count));
                if (idx >= 0 && idx < count) occupy[idx] = false;
            }
            for (int i = dir.corridorFrontGap; i < count; i++) if (Random.value < fill) occupy[i] = true;
        }
        else
        {
            int gaps = Mathf.Min(dir.guaranteedGapsPerJamLane, count);
            HashSet<int> forcedGaps = new();
            for (int g = 0; g < gaps; g++) forcedGaps.Add(Random.Range(0, count));
            for (int i = 0; i < count; i++) occupy[i] = !forcedGaps.Contains(i) && (Random.value < fill);
        }
        return occupy;
    }
    int ComputeSlotStart(int chosenIndex, int slots, SlotAnchor anchor)
    {
        if (slots <= 1) return chosenIndex;
        switch (anchor)
        {
            case SlotAnchor.Center:
                // e.g., slots=3 -> start = i-1 ; slots=2 -> start = i-1
                return chosenIndex - Mathf.FloorToInt((slots - 1) * 0.5f);
            case SlotAnchor.BackAligned: return chosenIndex - (slots - 1);
            case SlotAnchor.FrontAligned: return chosenIndex;
            default: return chosenIndex;
        }
    }

    bool HasFreeSlots(bool[] taken, int start, int slots)
    {
        for (int s = 0; s < slots; s++)
        {
            int idx = start + s;
            if (idx < 0 || idx >= taken.Length || taken[idx]) return false;
        }
        return true;
    }

    void MarkSlots(bool[] taken, int start, int slots)
    {
        for (int s = 0; s < slots; s++)
        {
            int idx = start + s;
            if (idx >= 0 && idx < taken.Length) taken[idx] = true;
        }
    }

 
    static Vector3 GetHalfExtents(GameObject prefab, float padding)
    {
        var rends = prefab.GetComponentsInChildren<Renderer>(true);
        if (rends.Length == 0) return Vector3.one * 0.5f;
        Bounds b = rends[0].bounds; for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
        return b.extents + Vector3.one * padding;
    }
#if UNITY_EDITOR

    void OnDrawGizmosSelected()
    {
        if (!drawLaneDebug) return;

        // collect again (scene-time only)
        var points = GetComponentsInChildren<CarSpawnPoint>(true);
        var byLane = new Dictionary<int, List<CarSpawnPoint>>();
        foreach (var p in points)
        {
            if (!byLane.TryGetValue(p.laneIndex, out var list)) { list = new List<CarSpawnPoint>(); byLane[p.laneIndex] = list; }
            list.Add(p);
        }
        foreach (var kv in byLane) kv.Value.Sort((a, b) => a.orderInLane.CompareTo(b.orderInLane));

        foreach (var kv in byLane)
        {
            int lane = kv.Key;
            if (!lastSlotTakenPerLane.TryGetValue(lane, out var mask)) continue;

            var list = kv.Value;
            for (int i = 0; i < list.Count; i++)
            {
                Vector3 p = list[i].transform.position + Vector3.up * 0.05f;
                Gizmos.color = mask[i] ? new Color(1f, 0.4f, 0.2f, 0.9f) : new Color(0.2f, 0.9f, 0.3f, 0.4f);
                Gizmos.DrawCube(p, new Vector3(0.6f, 0.02f, 0.6f));
#if UNITY_EDITOR
                UnityEditor.Handles.color = Color.white;
                UnityEditor.Handles.Label(p + Vector3.up * 0.05f, $"lane {lane}\nidx {i}");
#endif
            }
        }
        foreach (var pat in debugPatterns)
        {
            Gizmos.color = pat.color;
            Gizmos.DrawSphere(pat.position + Vector3.up * 0.3f, 0.2f);

            Handles.color = Color.white;
            Handles.Label(pat.position + Vector3.up * 0.4f, pat.name);
        }
    }
#endif

}