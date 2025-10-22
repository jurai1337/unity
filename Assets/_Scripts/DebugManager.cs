using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-1000)]
public class DebugManager : MonoBehaviour
{
    // --- Singleton-ish access (optional, safe even if multiple in scene) ---
    public static DebugManager I { get; private set; }
    void Awake()
    {
        if (!I) I = this;
    }

    [Header("Master Switch")]
    [Tooltip("Turn OFF to completely disable debug features (no keys, no overlay).")]
    public bool debugEnabled = true;

    [Tooltip("Draw the small OnGUI overlay while Debug is enabled.")]
    public bool showOverlay = true;

    [Tooltip("Listen to debug keybinds while Debug is enabled.")]
    public bool allowKeybinds = true;

    [Header("Player & Teleport")]
    public Transform player;
    public Transform checkpoint;

    [Header("Keybinds (only when Debug Enabled + Allow Keybinds)")]
    public KeyCode restartKey = KeyCode.R;
    public KeyCode slowMoKey = KeyCode.T;
    public KeyCode godModeKey = KeyCode.G;
    public KeyCode teleportKey = KeyCode.Y;

    [Header("Runtime Flags")]
    [SerializeField] private bool isGodMode = false;
    [SerializeField] private bool isSlowMo = false;

    [Header("Spawn Controls")]
    [Tooltip("Disable *middle-lane* obstacle spawns (your MiddleLaneObstacleSpawner previews).")]
    public bool disableMiddleLaneObstacles = false;

    [Tooltip("Disable *car* obstacles spawns (ObstacleSpawner).")]
    public bool disableObstacleSpawning = false;

    [Tooltip("Disable zombie spawns (ZombieSpawner).")]
    public bool disableZombieSpawning = false;

    [Tooltip("Disable pickups / weapons (PickupSpawner).")]
    public bool disablePickupSpawning = false;

    // Public accessors other scripts can safely call
    public static bool DebugOn => I && I.debugEnabled;
    public static bool NoMiddleLaneObstacles => I && I.debugEnabled && I.disableMiddleLaneObstacles;
    public static bool NoObstacleSpawning => I && I.debugEnabled && I.disableObstacleSpawning;
    public static bool NoZombieSpawning => I && I.debugEnabled && I.disableZombieSpawning;
    public static bool NoPickupSpawning => I && I.debugEnabled && I.disablePickupSpawning;

    // FPS/labels
    private GUIStyle labelStyle;

    void Start()
    {
        labelStyle = new GUIStyle { fontSize = 16, normal = { textColor = Color.white } };
    }

    void Update()
    {
        if (!debugEnabled || !allowKeybinds) return;

        if (Input.GetKeyDown(restartKey))
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

        if (Input.GetKeyDown(slowMoKey))
        {
            isSlowMo = !isSlowMo;
            Time.timeScale = isSlowMo ? 0.3f : 1f;
            Time.fixedDeltaTime = 0.02f * Time.timeScale;
        }

        if (Input.GetKeyDown(godModeKey))
            isGodMode = !isGodMode;

        if (Input.GetKeyDown(teleportKey) && player && checkpoint)
            player.position = checkpoint.position;
    }

    public bool IsGodMode() => isGodMode;

    void OnGUI()
    {
        if (!debugEnabled || !showOverlay) return;

        GUI.Label(new Rect(10, 10, 180, 20), "FPS: " + (1.0f / Time.unscaledDeltaTime).ToString("F1"), labelStyle);

        labelStyle.normal.textColor = isGodMode ? Color.green : Color.white;
        GUI.Label(new Rect(10, 30, 220, 20), $"God Mode: {(isGodMode ? "ON" : "OFF")}", labelStyle);

        labelStyle.normal.textColor = isSlowMo ? Color.cyan : Color.white;
        GUI.Label(new Rect(10, 50, 220, 20), $"SlowMo: {(isSlowMo ? "ON" : "OFF")}", labelStyle);

        labelStyle.normal.textColor = Color.white;
        GUI.Label(new Rect(10, 70, 420, 20), "R: Restart | G: God | T: Slowmo | Y: Teleport", labelStyle);

        // Spawner toggles readout
        int y = 90;
        GUI.Label(new Rect(10, y += 18, 300, 20), $"No MiddleLane Obstacles: {disableMiddleLaneObstacles}", labelStyle);
        GUI.Label(new Rect(10, y += 18, 300, 20), $"No Car Obstacles: {disableObstacleSpawning}", labelStyle);
        GUI.Label(new Rect(10, y += 18, 300, 20), $"No Zombies: {disableZombieSpawning}", labelStyle);
        GUI.Label(new Rect(10, y += 18, 300, 20), $"No Pickups/Weapons: {disablePickupSpawning}", labelStyle);
    }
}
