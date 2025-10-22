// CarSpawnPoint_Gizmos.cs
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(CarSpawnPoint))]
public class CarSpawnPoint_Gizmos : MonoBehaviour
{
    public bool showLabel = true;

    void OnDrawGizmos()
    {
        var p = GetComponent<CarSpawnPoint>();
        if (!p) return;

        Color c = (p.facingGroup == CarFacingGroup.FacingPlayer)
            ? new Color(0.95f, 0.35f, 0.35f, 0.9f)   // red-ish for “facing player”
            : new Color(0.35f, 0.65f, 1f, 0.9f);     // blue-ish for “facing away”

        Gizmos.color = c;
        Gizmos.DrawSphere(transform.position + Vector3.up * 0.03f, 0.12f);

        // little arrow to show road direction (world +Z by default; tweak if needed)
        Vector3 from = transform.position + Vector3.up * 0.03f;
        Vector3 to = from + Vector3.forward * 0.6f;
        Handles.color = c;
        Handles.ArrowHandleCap(0, from, Quaternion.LookRotation(Vector3.forward), 0.6f, EventType.Repaint);

        if (showLabel)
        {
            Handles.color = Color.white;
            Handles.Label(transform.position + Vector3.up * 0.25f,
                $"lane {p.laneIndex}\nidx {p.orderInLane}\n{p.facingGroup}");
        }
    }
}
#endif
