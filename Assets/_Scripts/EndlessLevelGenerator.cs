

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public class EndlessLevelGenerator : MonoBehaviour
{
    public Transform player;
    // public GameObject[] tilePrefabs;
    [SerializeField] private bool enableTileDebug = true;
    public float tileLength = 10f;
    public int tilesOnScreen = 7;
    private int tileCounter = 0;
    private float spawnZ = 0f;
    [SerializeField] private GameObject[] tilePrefabs; // Your full pool of tile prefabs
    [SerializeField]
    private List<string> availableThemes = new List<string> { "park", "urban", "industrial" };
    private int currentThemeIndex = 0;
    public string CurrentTheme => availableThemes[currentThemeIndex];
    [SerializeField] private Transform geometryLeftRoot; // Or use Find like before
    [SerializeField] private Transform geometryRightRoot;
    bool _isSpawningTile = false;
    [SerializeField] int spawnLookaheadTiles = 2; // spawn when player is within 2 tiles of spawnZ
    bool _initialWidthApplied = false;
    public float CurrentLaneWidth => _currentLaneWidth;
    [SerializeField] private string leftPath = "Buildings/Left";
    [SerializeField] private string rightPath = "Buildings/Right";
    [SerializeField] private int minMiddleCount = 1;
    [SerializeField] private int maxMiddleCount = 4;
    private TileType lastSpawnedTileType = TileType.Normal; // Default to Normal
    private int normalTileStreak = 0;
    private Dictionary<GameObject, int> tileSpawnCounts = new();
    private Dictionary<string, int> variantSpawnCounts = new(); // Key = theme|type
    Coroutine _laneWidthTween;


    Queue<GameObject> tileQueue = new();
    // ===== Theme banks (built from tilePrefabs) =====
    Dictionary<string, List<GameObject>> bankNormal = new();
    Dictionary<string, List<GameObject>> bankRoadEnd = new();
    Dictionary<string, List<GameObject>> bankNarrowStandalone = new();
    Dictionary<string, List<GameObject>> bankNarrowSequence = new();
    Dictionary<string, List<GameObject>> bankRoadStart = new();

    // ===== Narrow behaviour knobs =====
    [SerializeField, Range(0f, 1f)] float narrowSequenceChance = 0.6f;
    [SerializeField] int narrowSeqMiddleMin = 1;
    [SerializeField] int narrowSeqMiddleMax = 3;

    // ===== Lane width control =====
    [SerializeField] float normalLaneWidth = 2.5f;
    [SerializeField] float narrowLaneWidth = 1.9f;
    float _currentLaneWidth;

    // Public broadcast so Movement/PlayerLaneTracker can resync
    public static System.Action<float> OnLaneWidthChanged;

    // tiny scheduler: "after N spawned tiles, switch width to W"

    TileSequenceType currentSequenceType = TileSequenceType.Standalone;
    private GameObject lastSequencePrefab = null;
    const int MAX_INSTANTIATES_PER_FRAME = 10;   // tune: 8–14 is a good range
    int _instantiatesThisFrame = 0;
    bool _canSpawnRuntimeTiles = false;          // block Update-driven spawns until warmup finishes
    [SerializeField] int warmupTiles = 4;
    TileRole _lastEnqueuedRole = TileRole.None;

    [SerializeField] private GameObject fogCurtainPrefab;
    [SerializeField] private float fogCurtainWidth = 14f;   // cover 3 lanes  sidewalks
    [SerializeField] private float fogCurtainHeight = 7f;   // tall enough to fill screen
    [SerializeField] private float fogInset = 2.0f;         // push slightly inside last tile to avoid z-fighting
    private Transform fogCurtainInstance;

    class TileInfo
    {
        public GameObject tile;
        public float zPosition;
        public TileRole role;
    }
    private List<TileInfo> activeTiles = new List<TileInfo>();

    // --- Sequence State ---
    #region Strict Sequence Plan (Left/Right)
    [System.Serializable]
    private class SidePlan
    {
        // step 0 = Start, steps [1..K] = Middles, step K+1 = End
        public string[] variantNamesPerStep;
    }

    [System.Serializable]
    private class SequencePlan
    {
        public int length;   // K + 2
        public SidePlan left;
        public SidePlan right;
        public GameObject plannedPrefab;

    }

    private SequencePlan _activePlan = null;
    private int _activePlanStep = 0;
    #endregion

    class SurroundingSequenceState
    {
        public string currentTheme = null;
        public int remainingSequenceLength = 0;
        //public int remainingTiles = 0; // How many tiles are left in this sequence
        public enum Phase { Idle, Start, Middle, End }
        public Phase phase = Phase.Idle;
        public string lastUsedTheme = null;
        public VariantType currentExpectedType = VariantType.Standalone;

        public void BeginSequence()
        {
            phase = Phase.Start;
            remainingSequenceLength = Random.Range(1, 4); // 1-3 middles
            currentExpectedType = VariantType.SequenceStart;
            // Debug.Log($"[Sequence] BEGIN sequence. Length = {remainingSequenceLength} middles + 1 end.");
        }

        public void AdvanceSequence()
        {
            if (phase == Phase.Start)
            {
                phase = Phase.Middle;
                currentExpectedType = VariantType.SequenceMiddle;
            }
            else if (phase == Phase.Middle)
            {
                remainingSequenceLength--;
                if (remainingSequenceLength <= 0)
                {
                    phase = Phase.End;
                    currentExpectedType = VariantType.SequenceEnd;
                }
            }
            else if (phase == Phase.End)
            {
                phase = Phase.Idle;
                currentExpectedType = VariantType.Standalone;
            }
        }

    }

    private SurroundingSequenceState leftSequence = new SurroundingSequenceState();
    private SurroundingSequenceState rightSequence = new SurroundingSequenceState();
    public bool IsReady() => _canSpawnRuntimeTiles;

    void Start()
    {
        SpawnUtil.Register(this);
        spawnZ = player.position.z - tileLength;

        // Prewarm fog curtain right away (cheap)
        if (fogCurtainPrefab != null)
        {
            fogCurtainInstance = Instantiate(fogCurtainPrefab).transform; CountInstantiate();
            fogCurtainInstance.gameObject.name = "FogCurtain (Runtime)";
            fogCurtainInstance.localScale = new Vector3(fogCurtainWidth, fogCurtainHeight, 1f);
            PositionFogCurtain();
        }
        BuildBanksFromPrefabs();
        _currentLaneWidth = normalLaneWidth;
        OnLaneWidthChanged?.Invoke(_currentLaneWidth);
        // Warm up N tiles before gameplay starts (spreads work across a few frames)
        StartCoroutine(WarmupTilesThenGo());
    }

    System.Collections.IEnumerator WarmupTilesThenGo()
    {
        int want = Mathf.Max(tilesOnScreen + 1, warmupTiles);
        for (int i = 0; i < want; i++)
        {
            yield return StartCoroutine(SpawnTileAsync()); // budgeted, spreads over frames
        }
        EnsureInitialLaneWidth();

        // Now allow runtime spawning
        _canSpawnRuntimeTiles = true;
    }


    void LateUpdate()
    {
        _instantiatesThisFrame = 0; // reset budget each frame
        if (!_canSpawnRuntimeTiles) return;

        // Spawn ahead when we’re close to the end
        if (!_isSpawningTile)
        {
            float lookaheadZ = player.position.z + Mathf.Max(1, spawnLookaheadTiles) * tileLength;
            if (lookaheadZ > spawnZ)
                StartCoroutine(SpawnTileAsync());
        }
        // Cleanup tail
        if (activeTiles.Count > 0 && player.position.z > activeTiles[0].zPosition + tileLength)
        {
            StartCoroutine(DestroyTileWithDelay(activeTiles[0].tile, 0.25f));
            activeTiles.RemoveAt(0);
            PositionFogCurtain();
        }
    }
    void AddTo(Dictionary<string, List<GameObject>> map, string theme, GameObject go)
    {
        if (!map.TryGetValue(theme, out var list)) { list = new List<GameObject>(); map[theme] = list; }
        list.Add(go);
    }
    void BuildBanksFromPrefabs()
    {
        bankNormal.Clear(); bankRoadEnd.Clear(); bankNarrowStandalone.Clear();
        bankNarrowSequence.Clear(); bankRoadStart.Clear();

        foreach (var t in tilePrefabs)
        {
            if (!t) continue;
            var m = t.GetComponent<TileMetadata>();
            if (!m) continue;
            string th = string.IsNullOrEmpty(m.theme) ? "default" : m.theme;

            switch (m.role)
            {
                case TileRole.RoadEnd: AddTo(bankRoadEnd, th, t); break;
                case TileRole.NarrowStandalone: AddTo(bankNarrowStandalone, th, t); break;
                case TileRole.NarrowSequence: AddTo(bankNarrowSequence, th, t); break;
                case TileRole.RoadStart: AddTo(bankRoadStart, th, t); break;
                default:
                    // Normal pool = everything else (including Crossroad and ordinary Sequence tiles)
                    AddTo(bankNormal, th, t);
                    break;
            }
        }
    }

    void PositionFogCurtain()
    {
        if (!fogCurtainInstance) return;

        // The far edge of the last tile is at 'spawnZ' (next tile will spawn here).
        float curtainZ = spawnZ - fogInset;

        // Keep it centered on lanes; raise it a bit so it fills the frame from the chase cam
        Vector3 pos = new Vector3(0f, fogCurtainHeight * 0.5f - 0.5f, curtainZ);
        fogCurtainInstance.position = pos;

        // Make the quad face the player/camera (assuming player looks +Z)
        fogCurtainInstance.forward = -(player ? player.forward : Vector3.forward);
    }

    IEnumerator DestroyTileWithDelay(GameObject tile, float delay)
    {
        yield return new WaitForSeconds(delay);
        Destroy(tile);
    }
    System.Collections.IEnumerator YieldIfOverBudget()
    {
        if (_instantiatesThisFrame >= MAX_INSTANTIATES_PER_FRAME)
        {
            _instantiatesThisFrame = 0; // reset counter next frame
            yield return null;          // give a frame back to the main loop
        }
    }
    GameObject PickWeightedVariant(List<(GameObject obj, VariantMetadata meta)> variants, VariantType desiredType, string theme)
    {
        var candidates = variants.Where(v => v.meta.type == desiredType && v.meta.theme == theme).ToList();
        if (candidates.Count == 0) return null;

        int maxCount = candidates.Max(v =>
        {
            string key = $"{theme}|{desiredType}";
            return variantSpawnCounts.ContainsKey(key) ? variantSpawnCounts[key] : 0;
        });

        var weighted = candidates.Select(v =>
        {
            string key = $"{theme}|{desiredType}";
            if (!variantSpawnCounts.ContainsKey(key))
                variantSpawnCounts[key] = 0;

            int count = variantSpawnCounts[key];
            float weight = Mathf.Clamp01((maxCount - count + 1) / (float)(maxCount + 1));
            return (v.obj, weight);
        }).ToList();

        float totalWeight = weighted.Sum(w => w.weight);
        float rand = Random.value * totalWeight;

        float cumulative = 0f;
        foreach (var w in weighted)
        {
            cumulative += w.weight;
            if (rand <= cumulative)
            {
                string key = $"{theme}|{desiredType}";
                variantSpawnCounts[key]++;
                return w.obj;
            }
        }

        return weighted[Random.Range(0, weighted.Count)].obj;
    }
    void CountInstantiate() { _instantiatesThisFrame++; }

    System.Collections.IEnumerator SpawnTileAsync()
    {
        if (_isSpawningTile) yield break;   // guard
        _isSpawningTile = true;

        GameObject prefabToSpawn = DequeueOrSelectTile();
        if (prefabToSpawn == null)
        {
            Debug.LogError("[LevelGen] DequeueOrSelectTile() returned null; aborting spawn this frame.");
            _isSpawningTile = false;
            yield break;
        }

        var metaForSpawn = prefabToSpawn ? prefabToSpawn.GetComponent<TileMetadata>() : null;
        if (metaForSpawn && metaForSpawn.role == TileRole.NarrowSequence && _activePlan == null)
        {
            Debug.LogWarning("[NARROW] NarrowSequence dequeued with no active plan; starting plan on-the-fly.");

            // Build a fresh plan using THIS prefab; treat the current tile as step 0 (Start).
            int K = Mathf.Clamp(Random.Range(narrowSeqMiddleMin, narrowSeqMiddleMax + 1), 0, 32);
            var leftPool = CollectVariants(prefabToSpawn, "Left");
            var rightPool = CollectVariants(prefabToSpawn, "Right");

            _activePlan = new SequencePlan
            {
                length = K + 2,
                left = BuildSidePlan(leftPool, K),
                right = BuildSidePlan(rightPool, K),
                plannedPrefab = prefabToSpawn
            };
            _activePlanStep = 0;

            // Enqueue remaining sequence tiles (M...E), because this one is the Start.
            for (int i = 1; i < _activePlan.length; i++)
                EnqueueTile(prefabToSpawn);

            // Append RoadStart of the same theme if available.
            if (bankRoadStart.TryGetValue(metaForSpawn.theme, out var starts) && starts != null && starts.Count > 0)
                EnqueueTile(PickWeightedTile(starts));

            // Enter narrow width immediately and schedule restore after the remaining sequence steps.
        }

        Vector3 spawnPos = new Vector3(0, 0, spawnZ);

        // 1) Tile root first (ground/colliders are now present in this same frame)
        GameObject tile = Instantiate(prefabToSpawn, spawnPos, Quaternion.identity); CountInstantiate();
        yield return YieldIfOverBudget();

        // 2) NO per-tile fader here. You said you’re keeping your LevelManager fader. 
        //    (This was making the road render semi-transparent and looked like falling.)

        // 3) Metadata / lanes
        SetupTileMetadata(tile, prefabToSpawn);
        AttachLaneWidthTrigger(tile, metaForSpawn ? metaForSpawn.role : TileRole.None);
        yield return null;

        // 4) Variants (Buildings only)
        SetupVariants(tile, prefabToSpawn);
        yield return null;

        // 4.5) Middle-lane obstacles (now that variants/points exist)
        if (!(DebugManager.DebugOn && DebugManager.NoMiddleLaneObstacles))
        {
            var mid = tile.GetComponentInChildren<MiddleLaneObstacleSpawner>(true);
            if (mid != null)
                mid.SpawnObstacles();
            yield return YieldIfOverBudget();
        }
        // 5) Props
        var propSpawner = tile.GetComponent<PropSpawner>();
        if (propSpawner != null) { propSpawner.SpawnProps(); yield return YieldIfOverBudget(); }

        // 6) Pickups
        if (!(DebugManager.DebugOn && DebugManager.NoPickupSpawning))
        {
            var pickup = tile.GetComponent<PickupSpawner>();
            if (pickup != null) { pickup.SpawnPickups(); yield return YieldIfOverBudget(); }
        }

        // 7) Zombies
        if (!(DebugManager.DebugOn && DebugManager.NoZombieSpawning))
        {
            var z = tile.GetComponent<ZombieSpawner>();
            if (z != null) { z.SpawnZombies(); yield return YieldIfOverBudget(); }
        }

        // 8) Obstacles
        var spawner = tile.GetComponent<ObstacleSpawner>();
        if (spawner != null)
        {
            bool allow = (tileCounter > 1) && !(DebugManager.DebugOn && DebugManager.NoObstacleSpawning);
            spawner.allowSpawning = allow;
            if (allow) { spawner.SpawnAccordingToDirector(); yield return YieldIfOverBudget(); }
        }

        // 9) (Optional) Static batching can be heavy; disable for now while we flatten spikes
        // StaticBatchingUtility.Combine(tile);

        // 10) Debug info
        AddTileDebug(tile, prefabToSpawn);

        // 11) Book-keeping
        activeTiles.Add(new TileInfo
        {
            tile = tile,
            zPosition = spawnZ,
            role = metaForSpawn ? metaForSpawn.role : TileRole.None   // NEW
        });
        spawnZ += tileLength;
        PositionFogCurtain();
        tileCounter++;
        _isSpawningTile = false;
    }
    void StartNarrowSegmentPlanForTheme(string theme)
    {
        bankNarrowSequence.TryGetValue(theme, out var seqList);
        bankNarrowStandalone.TryGetValue(theme, out var soloList);
        bankRoadStart.TryGetValue(theme, out var startListForRoadTheme);

        // ---- NEW: if current theme has no narrow tiles, fall back to ANY theme
        bool hasThemeNarrow = (seqList != null && seqList.Count > 0) || (soloList != null && soloList.Count > 0);
        if (!hasThemeNarrow)
        {
            var allSeq = bankNarrowSequence.Values.SelectMany(v => v).ToList();
            var allSolo = bankNarrowStandalone.Values.SelectMany(v => v).ToList();
            if (allSeq.Count == 0 && allSolo.Count == 0)
            {
                Debug.LogWarning($"[NarrowPlan] No narrow tiles available in ANY theme.");
                return;
            }
            seqList = allSeq.Count > 0 ? allSeq : null;
            soloList = allSolo.Count > 0 ? allSolo : null;
            Debug.Log($"[NarrowPlan] Using narrow tiles from ANY theme because '{theme}' has none.");
        }

        if (startListForRoadTheme == null || startListForRoadTheme.Count == 0)
        {
            Debug.LogWarning($"[NarrowPlan] No RoadStart tiles for road theme '{theme}'.");
            return;
        }

        // Flip to narrow AFTER the just-spawned RoadEnd

        bool canSeq = (seqList != null && seqList.Count > 0);
        bool useSeq = canSeq && (Random.value < narrowSequenceChance);

        if (useSeq)
        {
            GameObject seqPrefab = PickWeightedTile(seqList);
            int K = Mathf.Clamp(Random.Range(narrowSeqMiddleMin, narrowSeqMiddleMax + 1), 0, 32);
            GameObject roadStart = PickWeightedTile(startListForRoadTheme);

            StartSequenceRunWithPost(seqPrefab, K, roadStart);

            // Switch back to normal RIGHT after the narrow End tile (before RoadStart)
        }
        else
        {
            // Single narrow tile
            if (soloList == null || soloList.Count == 0)
            {
                // degrade to RoadStart only
                EnqueueTile(PickWeightedTile(startListForRoadTheme));
                return;
            }

            EnqueueTile(PickWeightedTile(soloList));
            EnqueueTile(PickWeightedTile(startListForRoadTheme));
        }
    }

    void StartSequenceRunWithPost(GameObject sequenceTilePrefab, int K, GameObject postTile)
    {
        var leftPool = CollectVariants(sequenceTilePrefab, "Left");
        var rightPool = CollectVariants(sequenceTilePrefab, "Right");

        _activePlan = new SequencePlan
        {
            length = K + 2,
            left = BuildSidePlan(leftPool, K),
            right = BuildSidePlan(rightPool, K),
            plannedPrefab = sequenceTilePrefab

        };
        _activePlanStep = 0;

        for (int i = 0; i < _activePlan.length; i++)
            EnqueueTile(sequenceTilePrefab);

        if (postTile) EnqueueTile(postTile);
    }
    void DisableAllVariantLeaves(Transform sideRoot)
    {
        var leaves = sideRoot.GetComponentsInChildren<VariantMetadata>(true);
        foreach (var vm in leaves)
            vm.gameObject.SetActive(false);
    }
    // Recursively find a child by name (supports nesting)
    Transform FindDeep(Transform root, string childName)
    {
        if (!root) return null;
        foreach (Transform c in root)
        {
            if (c.name == childName) return c;
            var d = FindDeep(c, childName);
            if (d) return d;
        }
        return null;
    }
    void EnqueueTile(GameObject go)
    {
        var m = go ? go.GetComponent<TileMetadata>() : null;
        var role = m ? m.role : TileRole.None;

        // Skip duplicate RoadStart enqueues in a row.
        if (role == TileRole.RoadStart && _lastEnqueuedRole == TileRole.RoadStart)
            return;

        tileQueue.Enqueue(go);
        _lastEnqueuedRole = role;
    }

    // Activate by VariantMetadata.Type (first that matches)
    GameObject ActivateFirstByType(Transform sideRoot, VariantType wantType)
    {
        if (!sideRoot) return null;

        DisableAllVariantLeaves(sideRoot);

        foreach (var vm in sideRoot.GetComponentsInChildren<VariantMetadata>(true))
        {
            if (vm.type != wantType) continue;

            // ensure parent chain is active
            for (var p = vm.transform.parent; p && p != sideRoot; p = p.parent)
                if (!p.gameObject.activeSelf) p.gameObject.SetActive(true);

            vm.gameObject.SetActive(true);
            return vm.gameObject;
        }
        return null;
    }
    VariantType StepIndexToType(int stepIndex, int totalLength /*K+2*/)
    {
        // 0 -> Start, 1..K -> Middle, K+1 -> End
        if (stepIndex <= 0) return VariantType.SequenceStart;
        if (stepIndex >= totalLength - 1) return VariantType.SequenceEnd;
        return VariantType.SequenceMiddle;
    }


    GameObject DequeueOrSelectTile()
    {
        // 1) Use queued tiles first (Narrow plans, RoadStart, Sequence runs, etc.)
        if (tileQueue.Count > 0)
        {
            var queued = tileQueue.Dequeue();
            var qm = queued.GetComponent<TileMetadata>();
            currentSequenceType = qm ? qm.sequenceType : TileSequenceType.Standalone; // <-- fix debug
            return queued;
        }

        // 2) Build selection pool = Normal ∪ RoadEnd (current theme)
        var selectable = new List<GameObject>();
        if (bankNormal.TryGetValue(CurrentTheme, out var normals) && normals != null) selectable.AddRange(normals);
        if (bankRoadEnd.TryGetValue(CurrentTheme, out var ends) && ends != null) selectable.AddRange(ends);

        // If that union is empty, try ANY RoadEnd across all themes (so your narrow arcs can still happen)
        if (selectable.Count == 0)
        {
            var anyEnds = bankRoadEnd.Values.SelectMany(x => x).ToList();
            if (anyEnds.Count > 0) selectable.AddRange(anyEnds);
            else
            {
                // Absolute fallback: at least try any "normal" tile
                var anyNormals = bankNormal.Values.SelectMany(x => x).ToList();
                if (anyNormals.Count > 0) selectable.AddRange(anyNormals);
            }
        }

        // 3) Filter with IsValidTile (now blocks Narrow/Start roles; see patch below)
        var validTiles = selectable.Where(IsValidTile).ToList();
        if (validTiles.Count == 0) validTiles = selectable; // relax (still only Normal ∪ RoadEnd)

        // 4) Pick weighted
        var selected = PickWeightedTile(validTiles);
        if (!selected) return null;

        var meta = selected.GetComponent<TileMetadata>();
        currentSequenceType = meta ? meta.sequenceType : TileSequenceType.Standalone; // correct debug for random picks

        // 5) SPECIAL: RoadEnd → plan a Narrow arc for this theme
        if (meta && meta.role == TileRole.RoadEnd)
        {
            StartNarrowSegmentPlanForTheme(meta.theme);   // use tile’s theme to be precise
            lastSequencePrefab = null;
            return selected;                               // RoadEnd spawns now; rest is queued
        }

        // 6) Regular road sequences still work for "None" tiles of sequence type
        if (meta && meta.role == TileRole.None && meta.sequenceType == TileSequenceType.Sequence)
        {
            lastSequencePrefab = selected;
            StartSequenceRun(selected);                    // strict Start→Middle×K→End
            return tileQueue.Dequeue();                    // dequeue first step
        }

        lastSequencePrefab = null;
        return selected;
    }
    void ApplyLaneWidth(float w)
    {
        _currentLaneWidth = w;
        OnLaneWidthChanged?.Invoke(w);
    }

    // Add somewhere inside EndlessLevelGenerator
    bool AnyCrossroadAvailable()
    {
        if (tilePrefabs == null || tilePrefabs.Length == 0) return false;
        foreach (var t in tilePrefabs)
        {
            var m = t ? t.GetComponent<TileMetadata>() : null;
            if (m != null && m.tileType == TileType.Crossroad) return true;
        }
        return false;
    }

    bool IsValidTile(GameObject t)
    {
        var meta = t.GetComponent<TileMetadata>();
        if (meta == null) return true;

        // 0) Disallow narrow/roadstart in random selection
        if (meta.role == TileRole.NarrowStandalone ||
            meta.role == TileRole.NarrowSequence ||
            meta.role == TileRole.RoadStart)
            return false;

        // Existing rules…
        if (lastSpawnedTileType == TileType.Crossroad && meta.tileType == TileType.Crossroad)
            return false;

        if (normalTileStreak >= 3 && AnyCrossroadAvailable())
            return meta.tileType == TileType.Crossroad;

        if (meta.sequenceType == TileSequenceType.Sequence && t == lastSequencePrefab)
            return false;

        if (WillTileOverlapWithLongDivider() && !meta.allowMiddleLaneDivider)
            return false;

        return true;
    }


    void SetupTileMetadata(GameObject tile, GameObject prefab)
    {
        var meta = prefab.GetComponent<TileMetadata>();
        lastSpawnedTileType = meta != null ? meta.tileType : TileType.Normal;
        normalTileStreak = (lastSpawnedTileType == TileType.Crossroad) ? 0 : normalTileStreak + 1;

        Tile tileScript = tile.GetComponent<Tile>();
        tileScript.position = activeTiles.Count == 0 ? SegmentPosition.Start : SegmentPosition.Middle;

        bool isNarrow = meta && (meta.role == TileRole.NarrowStandalone || meta.role == TileRole.NarrowSequence);
        tileScript.laneSpacing = isNarrow ? narrowLaneWidth : normalLaneWidth;

        tileScript.GenerateLanes();
    }


    // Small bucket struct for names found under Buildings/Left or Buildings/Right on the PREFAB
    private struct VariantBuckets
    {
        public List<string> Starts;
        public List<string> Middles;
        public List<string> Ends;
    }

    // Roll the shared K for both sides. Uses your existing min/max fields.
    int RollMiddleCount()
    {
        return Random.Range(minMiddleCount, maxMiddleCount + 1);
    }

    // Collect child names grouped by VariantType from the PREFAB for a given side
    VariantBuckets CollectVariants(GameObject prefab, string side)
    {
        var b = new VariantBuckets
        {
            Starts = new List<string>(),
            Middles = new List<string>(),
            Ends = new List<string>()
        };

        var sideRoot = prefab.transform.Find($"Buildings/{side}");
        if (!sideRoot) return b;

        foreach (var vm in sideRoot.GetComponentsInChildren<VariantMetadata>(true))
        {
            switch (vm.type)
            {
                case VariantType.SequenceStart: b.Starts.Add(vm.gameObject.name); break;
                case VariantType.SequenceMiddle: b.Middles.Add(vm.gameObject.name); break;
                case VariantType.SequenceEnd: b.Ends.Add(vm.gameObject.name); break;
            }
        }
        return b;
    }


    // Weighted pick using your existing usage counters by key "{name}"
    string PickOne(List<string> names)
    {
        if (names == null || names.Count == 0) return null;
        // optional: bias toward less-used names; otherwise pure random
        int idx = Random.Range(0, names.Count);
        return names[idx];
    }

    // Optional helper to avoid immediate repeat middles
    string PickOneAvoidRepeat(List<string> names, string avoid)
    {
        if (names == null || names.Count == 0) return null;
        if (names.Count == 1) return names[0];
        string choice;
        int guard = 8;
        do
        {
            choice = names[Random.Range(0, names.Count)];
            guard--;
        } while (choice == avoid && guard > 0);
        return choice;
    }

    SidePlan BuildSidePlan(VariantBuckets pool, int K)
    {
        var steps = new List<string>(K + 2);

        var s = PickOne(pool.Starts);
        if (string.IsNullOrEmpty(s)) Debug.LogWarning("[Sequence] No START variants on this side.");
        steps.Add(s);

        string last = s;
        for (int i = 0; i < K; i++)
        {
            var m = PickOneAvoidRepeat(pool.Middles, last);
            if (string.IsNullOrEmpty(m)) Debug.LogWarning("[Sequence] No MIDDLE variants on this side.");
            steps.Add(m);
            last = m ?? last;
        }

        var e = PickOne(pool.Ends);
        if (string.IsNullOrEmpty(e)) Debug.LogWarning("[Sequence] No END variants on this side.");
        steps.Add(e);

        return new SidePlan { variantNamesPerStep = steps.ToArray() };
    }

    void StartSequenceRun(GameObject sequenceTilePrefab)
    {
        int K = RollMiddleCount();

        var leftPool = CollectVariants(sequenceTilePrefab, "Left");
        var rightPool = CollectVariants(sequenceTilePrefab, "Right");

        _activePlan = new SequencePlan
        {
            length = K + 2,
            left = BuildSidePlan(leftPool, K),
            right = BuildSidePlan(rightPool, K),
            plannedPrefab = sequenceTilePrefab

        };
        _activePlanStep = 0;

        // enqueue this same prefab for each step of the plan
        for (int i = 0; i < _activePlan.length; i++)
            EnqueueTile(sequenceTilePrefab);
    }

    // Activate exactly the one variant by name on the INSTANCE
    void ApplyVariantByName(GameObject tileInstance, string side, string variantName, VariantType fallbackType)
    {
        var sideRoot = tileInstance.transform.Find($"Buildings/{side}");
        if (!sideRoot)
        {
            Debug.LogError($"[Variant Selection] Missing Buildings/{side} on {tileInstance.name}");
            return;
        }

        DisableAllVariantLeaves(sideRoot);

        GameObject picked = null;

        if (!string.IsNullOrEmpty(variantName))
        {
            var t = FindDeep(sideRoot, variantName);
            if (t)
            {
                // ensure parent chain active
                for (var p = t.parent; p && p != sideRoot; p = p.parent)
                    if (!p.gameObject.activeSelf) p.gameObject.SetActive(true);

                t.gameObject.SetActive(true);
                picked = t.gameObject;
            }
        }

        if (!picked)
            picked = ActivateFirstByType(sideRoot, fallbackType);

        if (!picked)
        {
            // Last resort: keep something visible
            var anyVm = sideRoot.GetComponentsInChildren<VariantMetadata>(true).FirstOrDefault();
            if (anyVm) anyVm.gameObject.SetActive(true);

            Debug.LogError(
                $"[Variant Selection] STILL no variant on '{sideRoot.name}'. Wanted type: {fallbackType}, " +
                $"planName: '{(variantName ?? "<null>")}'. Check VariantMetadata on Start/Middle/End.");
        }
    }
    void SetupVariantsForSequenceIfActive(GameObject tile, GameObject prefabForThisSpawn)
    {
        if (_activePlan == null) return;

        // >>> KEY: Only consume the plan if this tile uses the planned prefab <<<
        if (_activePlan.plannedPrefab != null && prefabForThisSpawn != _activePlan.plannedPrefab)
        {
            // Not a step of this plan (e.g., RoadStart). Do nothing; DO NOT advance step.
            return;
        }

        int i = _activePlanStep; // 0..(K+1)
        var expectedType = StepIndexToType(i, _activePlan.length);
        currentSequenceType = TileSequenceType.Sequence;

        var leftName = _activePlan.left.variantNamesPerStep[i];
        var rightName = _activePlan.right.variantNamesPerStep[i];

        ApplyVariantByName(tile, "Left", leftName, expectedType);
        ApplyVariantByName(tile, "Right", rightName, expectedType);

        _activePlanStep++;
        if (_activePlanStep >= _activePlan.length)
        {
            _activePlan = null;
            _activePlanStep = 0;
        }
    }
    void EnsureInitialLaneWidth()
    {
        if (_initialWidthApplied || activeTiles.Count == 0 || player == null) return;

        float z = player.position.z;
        TileInfo current = null;

        // find the tile we're standing on
        for (int i = 0; i < activeTiles.Count; i++)
        {
            var t = activeTiles[i];
            if (z >= t.zPosition && z < t.zPosition + tileLength)
            {
                current = t;
                break;
            }
        }
        if (current == null) current = activeTiles[0]; // safe fallback

        bool isNarrow = current.role == TileRole.NarrowStandalone || current.role == TileRole.NarrowSequence;
        float want = isNarrow ? narrowLaneWidth : normalLaneWidth;

        // immediate apply + broadcast (Movement, PlayerLaneTracker, CameraWidthResponder)
        ForceLaneWidth(want);

        _initialWidthApplied = true;
    }
    void SetupVariants(GameObject tile, GameObject prefabForThisSpawn)
    {
        // If a plan exists:
        if (_activePlan != null)
        {
            // If this tile is a step of the plan  apply Start/Middle/End
            if (_activePlan.plannedPrefab != null && prefabForThisSpawn == _activePlan.plannedPrefab)
            {
                SetupVariantsForSequenceIfActive(tile, prefabForThisSpawn);
                ApplySpecialPropsRules(tile);

                return;
            }

            // Not a planned step (e.g., RoadStart after the narrow sequence).
            // IMPORTANT: still give this tile proper variants — pick Standalone (deep).
            ForceStandaloneDeep(tile.transform.Find("Buildings/Left"));
            ForceStandaloneDeep(tile.transform.Find("Buildings/Right"));
            ApplySpecialPropsRules(tile);

            return;
        }

        // No plan → if this is a special role, always pick Standalone (deep)
        var meta = prefabForThisSpawn ? prefabForThisSpawn.GetComponent<TileMetadata>() : null;
        if (meta && (meta.role == TileRole.RoadEnd || meta.role == TileRole.RoadStart || meta.role == TileRole.NarrowStandalone))
        {
            ForceStandaloneDeep(tile.transform.Find("Buildings/Left"));
            ForceStandaloneDeep(tile.transform.Find("Buildings/Right"));
            ApplySpecialPropsRules(tile);

            return;
        }

        // Legacy path (kept for ordinary “None” tiles if you add them later)
        Transform left = tile.transform.Find("Buildings/Left");
        Transform right = tile.transform.Find("Buildings/Right");
        if (left != null) SelectGeometryVariant(left.gameObject, leftSequence);
        if (right != null) SelectGeometryVariant(right.gameObject, rightSequence);
    }
    void EnableWithParents(Transform t, Transform stopAt)
    {
        for (var p = t; p && p != stopAt; p = p.parent)
            if (!p.gameObject.activeSelf) p.gameObject.SetActive(true);
    }
    void ApplySpecialPropsRules(GameObject tile)
    {
        var controllers = tile.GetComponentsInChildren<SpecialPropsController>(true);
        foreach (var c in controllers) c.EvaluateNow();
    }
    void ForceStandaloneDeep(Transform sideRoot)
    {
        if (!sideRoot) return;

        // disable only variant leaves
        foreach (var vm in sideRoot.GetComponentsInChildren<VariantMetadata>(true))
            vm.gameObject.SetActive(false);

        // try true Standalone first
        var leaves = sideRoot.GetComponentsInChildren<VariantMetadata>(true);
        var standalone = leaves.Where(vm => vm.type == VariantType.Standalone).ToList();

        GameObject pick = null;
        if (standalone.Count > 0)
            pick = standalone[Random.Range(0, standalone.Count)].gameObject;
        else if (leaves.Length > 0)
            pick = leaves[Random.Range(0, leaves.Length)].gameObject; // last-resort: any leaf

        if (pick)
        {
            EnableWithParents(pick.transform, sideRoot);
            pick.SetActive(true);
        }
        else
        {
            Debug.LogError($"[Variant Selection] No VariantMetadata found under {sideRoot.name}. Check hierarchy.");
        }
    }



    void AddTileDebug(GameObject tile, GameObject prefab)
    {
        if (!enableTileDebug) return;

        TileDebugDisplay dbg = tile.AddComponent<TileDebugDisplay>();
        dbg.show = true;
        dbg.tileName = prefab.name;
        dbg.tileReason = $"SeqType: {currentSequenceType} | Queue: {tileQueue.Count}";
        dbg.leftVariantInfo = GetActiveVariantName(tile.transform.Find("Buildings/Left"));
        dbg.rightVariantInfo = GetActiveVariantName(tile.transform.Find("Buildings/Right"));
        dbg.nextTileHint = tileQueue.Count > 0 ? tileQueue.Peek().name : "Next: (random)";
        dbg.leftSeqPhase = leftSequence.phase.ToString();
        dbg.rightSeqPhase = rightSequence.phase.ToString();
        dbg.tileReason = $"SeqType: {currentSequenceType} | Queue: {tileQueue.Count}" +
                 (_activePlan != null ? $" | Plan { _activePlanStep}/{_activePlan.length}" : "");

    }

    string GetActiveVariantName(Transform side)
    {
        if (!side) return "None";
        foreach (var vm in side.GetComponentsInChildren<VariantMetadata>(true))
            if (vm.gameObject.activeInHierarchy)
                return $"{vm.theme} - {vm.type}";
        return "None active (idle)";
    }


    GameObject PickWeightedTile(List<GameObject> tiles)
    {
        //if (tiles.Count == 0) return null;
        if (tiles == null || tiles.Count == 0)
        {
            Debug.LogWarning("[LevelGen] PickWeightedTile received empty list; falling back to any prefab.");
            if (tilePrefabs != null && tilePrefabs.Length > 0)
                return tilePrefabs[Random.Range(0, tilePrefabs.Length)];
            return null; // caller now guards against this
        }
        // Count how often each tile has been used
        foreach (var tile in tiles)
        {
            if (!tileSpawnCounts.ContainsKey(tile))
                tileSpawnCounts[tile] = 0;
        }

        // Find the max count (to inverse weight logic)
        int maxCount = tileSpawnCounts.Values.Max();

        List<(GameObject, float)> weighted = tiles.Select(tile =>
        {
            int count = tileSpawnCounts[tile];
            float weight = Mathf.Clamp01((maxCount - count + 1) / (float)(maxCount + 1));
            return (tile, weight);
        }).ToList();

        // Normalize total weight
        float totalWeight = weighted.Sum(w => w.Item2);
        float rand = Random.value * totalWeight;

        float cumulative = 0f;
        foreach (var item in weighted)
        {
            cumulative += item.Item2;
            if (rand <= cumulative)
            {
                tileSpawnCounts[item.Item1]++; // Record usage
                return item.Item1;
            }
        }

        // Fallback
        GameObject fallback = tiles[Random.Range(0, tiles.Count)];
        tileSpawnCounts[fallback]++;
        return fallback;
    }

    public void AdvanceTheme()
    {
        currentThemeIndex = (currentThemeIndex + 1) % availableThemes.Count;
        Debug.Log($"[Theme] Switched to: {CurrentTheme}");
    }


    void SelectGeometryVariant(GameObject sideParent, SurroundingSequenceState state)
    {
        var tileMeta = sideParent.transform.root.GetComponentInChildren<TileMetadata>();
        if (tileMeta && (tileMeta.role == TileRole.RoadEnd || tileMeta.role == TileRole.RoadStart || tileMeta.role == TileRole.NarrowStandalone))
        {
            ForceStandaloneDeep(sideParent.transform);
            return;
        }
        List<(GameObject obj, VariantMetadata meta)> variants = new();

        foreach (Transform child in sideParent.transform)
        {
            var meta = child.GetComponent<VariantMetadata>();
            if (meta != null)
                variants.Add((child.gameObject, meta));
            child.gameObject.SetActive(false);
        }

        GameObject selected = null;

        switch (state.phase)
        {
            case SurroundingSequenceState.Phase.Idle:
                if (Random.value < 0.25f)
                {
                    state.currentTheme = CurrentTheme;
                    state.remainingSequenceLength = Random.Range(2, 4);

                    //  Weighted selection for sequence start
                    selected = PickWeightedVariant(variants, VariantType.SequenceStart, state.currentTheme);

                    if (selected != null)
                    {
                        state.remainingSequenceLength--;
                        state.phase = (state.remainingSequenceLength > 1)
                            ? SurroundingSequenceState.Phase.Middle
                            : SurroundingSequenceState.Phase.End;
                    }
                    else
                    {
                        ResetStateToIdle(state, variants, out selected);
                    }
                }
                else
                {
                    SelectStandaloneVariant(variants, out selected);
                }
                break;

            case SurroundingSequenceState.Phase.Middle:
                //  Weighted selection for middle
                selected = PickWeightedVariant(variants, VariantType.SequenceMiddle, state.currentTheme);

                if (selected != null)
                {
                    state.remainingSequenceLength--;
                    if (state.remainingSequenceLength <= 1)
                        state.phase = SurroundingSequenceState.Phase.End;
                }
                else
                {
                    state.phase = SurroundingSequenceState.Phase.End;
                }
                break;

            case SurroundingSequenceState.Phase.End:
                //  Weighted selection for end
                selected = PickWeightedVariant(variants, VariantType.SequenceEnd, state.currentTheme);

                // Always reset after end
                state.phase = SurroundingSequenceState.Phase.Idle;
                state.currentTheme = null;
                state.remainingSequenceLength = 0;
                break;
        }

        if (selected == null)
        {
            Debug.LogWarning($"[Variant Selection] No valid variant found for phase {state.phase} with theme '{state.currentTheme}' in {sideParent.name}. Falling back to Standalone.");
            SelectStandaloneVariant(variants, out selected);
        }

        if (selected != null)
            selected.SetActive(true);
        else
            Debug.LogError($"[Variant Selection] STILL no variant could be activated on side: {sideParent.name}");
    }

    private bool WillTileOverlapWithLongDivider()
    {
        float futureZ = spawnZ;

        foreach (var blocker in FindObjectsOfType<MiddleLaneBlocker>())
        {
            Bounds bounds = blocker.GetWorldBounds();
            if (bounds.max.z > futureZ && bounds.min.z < futureZ + tileLength)
            {
                return true;
            }
        }
        return false;
    }
    public void BeginLaneWidthTransition(float target, float duration)
    {
        if (_laneWidthTween != null) StopCoroutine(_laneWidthTween);
        _laneWidthTween = StartCoroutine(LerpLaneWidth(target, duration));
    }

    IEnumerator LerpLaneWidth(float target, float duration)
    {
        float start = _currentLaneWidth;
        if (Mathf.Approximately(start, target) || duration <= 0f)
        {
            ForceLaneWidth(target);
            _laneWidthTween = null;
            yield break;
        }

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            // ease-out a bit
            float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 2f);
            float w = Mathf.Lerp(start, target, k);
            _currentLaneWidth = w;
            OnLaneWidthChanged?.Invoke(w);   // movement + camera get continuous updates
            yield return null;
        }

        ForceLaneWidth(target); // snap to exact end + broadcast final
        _laneWidthTween = null;
    }
    public void ForceLaneWidth(float w)
    {
        _currentLaneWidth = w;
        OnLaneWidthChanged?.Invoke(w);   // Movement + PlayerLaneTracker already listen
    }
    void AttachLaneWidthTrigger(GameObject tile, TileRole role)
    {
        // Where to place seam triggers (local Z):
        // - RoadEnd: at the very END of the tile (we’re about to enter narrow)
        // - RoadStart: at the very START of the tile (we just left narrow
        float zLocal = (role == TileRole.RoadEnd) ? 20f : -10f;

        // Only add on roles that actually mark width transitions
        if (role != TileRole.RoadEnd && role != TileRole.RoadStart) return;

        var go = new GameObject(role == TileRole.RoadEnd ? "Trigger_NarrowEnter" : "Trigger_NarrowExit");
        go.transform.SetParent(tile.transform, false);
        go.transform.localPosition = new Vector3(0f, 1.2f, zLocal);

        // Thin slab across the road
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(10f, 10f, 0.3f);

        var trig = go.AddComponent<LaneWidthTrigger>();
        trig.targetWidth = (role == TileRole.RoadEnd) ? narrowLaneWidth : normalLaneWidth;   // uses your fields
        trig.cameraNarrow = (role == TileRole.RoadEnd);
    }
    void ResetStateToIdle(SurroundingSequenceState state, List<(GameObject obj, VariantMetadata meta)> variants, out GameObject selected)
    {
        state.phase = SurroundingSequenceState.Phase.Idle;
        state.currentTheme = null;
        state.remainingSequenceLength = 0;
        SelectStandaloneVariant(variants, out selected);
    }


    void SelectStandaloneVariant(List<(GameObject obj, VariantMetadata meta)> variants, out GameObject selected)
    {
        var standaloneOptions = variants.FindAll(v => v.meta.type == VariantType.Standalone);
        selected = (standaloneOptions.Count > 0) ? standaloneOptions[Random.Range(0, standaloneOptions.Count)].obj : null;
    }



}