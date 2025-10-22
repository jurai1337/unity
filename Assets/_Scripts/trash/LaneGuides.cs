using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class LaneGuides : MonoBehaviour
{
    public Transform player;
    public int laneCount = 3;
    public float segmentLength = 30f;   // how far ahead to draw
    public int segments = 20;           // resolution
    public float groundY = 0f;          // or raycast if your ground varies
    public Material lineMaterial;
    public float lineWidth = 0.04f;

    LineRenderer[] lines;
    float currentWidth = 2.5f;

    void Awake()
    {
        lines = new LineRenderer[laneCount];
        for (int i = 0; i < laneCount; i++)
        {
            var go = new GameObject($"LaneGuide_{i}");
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = segments + 1;
            lr.useWorldSpace = true;
            lr.material = lineMaterial;
            lr.widthMultiplier = lineWidth;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.alignment = LineAlignment.View;
            lines[i] = lr;
        }
    }

    void OnEnable() => EndlessLevelGenerator.OnLaneWidthChanged += OnWidthChanged;
    void OnDisable() => EndlessLevelGenerator.OnLaneWidthChanged -= OnWidthChanged;

    void OnWidthChanged(float w) { currentWidth = w; }

    void LateUpdate()
    {
        if (!player) return;

        // lane x centers for 3 lanes: -w, 0, +w (assuming middle lane index 1)
        for (int lane = 0; lane < laneCount; lane++)
        {
            float offset = (lane - 1) * currentWidth; // -w, 0, +w
            for (int s = 0; s <= segments; s++)
            {
                float t = (float)s / segments;
                Vector3 p = player.position + player.forward * (t * segmentLength);
                p += player.right * offset;
                p.y = groundY; // keep simple; optionally do a Physics.Raycast downward to set ground
                lines[lane].SetPosition(s, p);
            }
        }
    }
}
