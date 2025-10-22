// TrafficReservationManager.cs (add gizmos section)
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using System.Collections.Generic;

public class TrafficReservationManager : MonoBehaviour
{
    public static TrafficReservationManager I { get; private set; }
    void Awake() { if (I && I != this) { Destroy(gameObject); return; } I = this; }

    struct Res { public int lane; public float zMin, zMax; public Object owner; }
    readonly List<Res> reservations = new();

    public bool IsFree(int lane, float zMin, float zMax)
    {
        for (int i = 0; i < reservations.Count; i++)
        {
            var r = reservations[i];
            if (r.lane != lane) continue;
            if (zMax < r.zMin || zMin > r.zMax) continue; // no overlap
            return false; // overlap found
        }
        return true;
    }

    public void Reserve(int lane, float zMin, float zMax, Object owner)
    {
        reservations.Add(new Res { lane = lane, zMin = zMin, zMax = zMax, owner = owner });
    }

    public void ReleaseByOwner(Object owner)
    {
        reservations.RemoveAll(r => r.owner == owner);
    }
#if UNITY_EDITOR
    [Header("Debug draw")]
    public bool drawGizmos = true;
    public float laneYOffset = 0.02f;   // lift off the ground
    public float laneXSpacing = 2.5f;   // lateral spacing between lanes (match your Tile lane spacing)

    void OnDrawGizmos()
    {
        if (!drawGizmos) return;

        for (int i = 0; i < reservations.Count; i++)
        {
            var r = reservations[i];
            float x = LaneToX(r.lane);
            Vector3 center = new Vector3(x, laneYOffset, (r.zMin + r.zMax) * 0.5f);
            Vector3 size = new Vector3(1.6f, 0.02f, Mathf.Max(0.05f, r.zMax - r.zMin));

            Color col = Color.Lerp(new Color(0.2f, 1f, 0.6f, 0.35f), new Color(1f, 0.8f, 0.2f, 0.35f), (r.lane % 2));
            Gizmos.color = col;
            Gizmos.DrawCube(center, size);

#if UNITY_EDITOR
            Handles.color = Color.white;
            Handles.Label(center + Vector3.up * 0.05f, $"lane {r.lane}\n{r.zMin:F1}..{r.zMax:F1}");
#endif
        }
    }

    float LaneToX(int lane)
    {
        // Convert lane index (0..N-1) to X in world.
        // If your road is centered at X=0 and 5 lanes wide, set spacing to your lane width.
        int mid = 1; // for 3 lanes; change if you vary lanes dynamically
        return (lane - mid) * laneXSpacing;
    }
#endif
}
