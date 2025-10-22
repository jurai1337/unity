using UnityEngine;
using System.Linq;

[RequireComponent(typeof(LineRenderer))]
public class LaneFutureGuide : MonoBehaviour
{
    [Header("Refs")]
    public Transform player;                      // Player root
    public Movement movement;                     // Player movement (to read lane index)
    public EndlessLevelGenerator generator;       // Has CurrentLaneWidth  broadcasts
    public float preCurve = 1.2f;     // meters before seam to begin curving
    public LayerMask groundMask;
    [Header("Display")]
    public float showWindow = 5f;                 // show when within 5m of trigger
    public float postLength = 2.5f;               // draw a bit after the switch
    public int segments = 32;                   // curve resolution
    public float groundY = 0f;                   // set to your ground plane Y
    public float widthFadeStart = 5f;             // fade alpha from this distance to 0
    public float lineWidth = 0.05f;

    LineRenderer lr;
    float currentWidth;
    LaneWidthTrigger[] cachedTriggers;

    void Awake()
    {
        lr = GetComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.positionCount = 0;
        lr.widthMultiplier = lineWidth;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.alignment = LineAlignment.View;
    }

    void OnEnable()
    {
        EndlessLevelGenerator.OnLaneWidthChanged += OnWidth;
        OnWidth(generator ? generator.CurrentLaneWidth : 2.5f);
        CacheTriggers();
        InvokeRepeating(nameof(CacheTriggers), 0f, 0.5f); // refresh occasionally as tiles spawn
    }

    void OnDisable()
    {
        EndlessLevelGenerator.OnLaneWidthChanged -= OnWidth;
        CancelInvoke(nameof(CacheTriggers));
    }

    void OnWidth(float w) => currentWidth = w;

    void CacheTriggers()
    {
        cachedTriggers = FindObjectsOfType<LaneWidthTrigger>();
    }

    void LateUpdate()
    {
        if (!player || !movement || !generator) { Hide(); return; }
        if (cachedTriggers == null || cachedTriggers.Length == 0) { Hide(); return; }

        // Find nearest upcoming trigger ahead along +Z (skip destroyed/null)
        var p = player.position;
        LaneWidthTrigger next = null;
        float bestDz = float.PositiveInfinity;

        for (int i = 0; i < cachedTriggers.Length; i++)
        {
            var t = cachedTriggers[i];
            if (!t) continue;                    // destroyed? skip
            var tr = t.transform;
            if (!tr) { cachedTriggers[i] = null; continue; }

            float dz = tr.position.z - p.z;
            if (dz <= 0f) continue;
            if (dz < bestDz) { bestDz = dz; next = t; }
        }

        if (!next) { Hide(); return; }
        if (bestDz > showWindow) { Hide(); return; }  // only within window

        // Lane math — match Movement.InitializeLanes()
        int lane = movement.CurrentLaneIndex;                   // expose this in Movement
        int lanes = movement.numberOfLanes;
        int half = lanes / 2;                                  // same as Movement
        float startX = player.position.x;                       // EXACT world X
        float endX = (lane - half) * next.targetWidth;        // future lane center under target width

        // Distances along Z in world space
        float zNow = p.z;
        float zSwitch = next.transform.position.z;
        float straightLen = Mathf.Max(0f, (zSwitch - zNow) - preCurve);
        float curveLen = preCurve + postLength;

        int straightSegs = Mathf.Max(1, Mathf.RoundToInt(segments * (straightLen / Mathf.Max(0.001f, straightLen + curveLen))));
        int curveSegs = Mathf.Max(2, segments - straightSegs);

        lr.positionCount = straightSegs + curveSegs + 1;

        // 1) straight portion (fixed X = startX)
        for (int i = 0; i <= straightSegs; i++)
        {
            float z = Mathf.Lerp(zNow, zNow + straightLen, (float)i / straightSegs);
            Vector3 world = new Vector3(startX, groundY, z);
            if (groundMask.value != 0) world.y = GroundY(world);
            lr.SetPosition(i, world);
        }

        // 2) curve portion (quadratic bezier) from (startX, zNow+straightLen) to (endX, zNow+straightLen+curveLen)
        Vector2 a = new Vector2(startX, zNow + straightLen);
        Vector2 b = new Vector2(startX, zNow + straightLen + curveLen * 0.2f);  // keep near startX most of the way
        Vector2 c = new Vector2(endX, zNow + straightLen + curveLen);

        for (int i = 1; i <= curveSegs; i++)
        {
            float t = (float)i / curveSegs;
            Vector2 q = QuadBezier(a, b, c, t);
            Vector3 world = new Vector3(q.x, groundY, q.y);
            if (groundMask.value != 0) world.y = GroundY(world);
            lr.SetPosition(straightSegs + i, world);
        }

        // fade with proximity
        float alpha = 1f - Mathf.Clamp01(bestDz / Mathf.Max(0.01f, widthFadeStart));
        SetAlpha(Mathf.SmoothStep(0f, 1f, alpha));
    }

    static Vector2 QuadBezier(Vector2 a, Vector2 b, Vector2 c, float t)
    {
        float u = 1f - t;
        return (u * u) * a + 2f * u * t * b + (t * t) * c;
    }

    float GroundY(Vector3 world)
    {
        return Physics.Raycast(new Vector3(world.x, world.y + 5f, world.z), Vector3.down, out var hit, 20f, groundMask, QueryTriggerInteraction.Ignore)
            ? hit.point.y
            : groundY;
    }

    Vector3 ToWorld(Vector3 local)
    {
        // “Local” here means: X across lanes, Z forward from player
        var basis = player;
        return basis.position + basis.right * local.x + basis.forward * local.z;
    }

    

    void SetAlpha(float alpha)
    {
        if (!lr.material) return;
        var col = lr.material.color;
        col.a = alpha;
        lr.material.color = col;
    }

    void Hide()
    {
        if (lr.positionCount != 0) lr.positionCount = 0;
    }
}
