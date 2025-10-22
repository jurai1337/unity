// VehicleFootprintGizmos.cs
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(VehicleFootprint))]
public class VehicleFootprintGizmos : MonoBehaviour
{
    public Color bodyColor = new Color(0.2f, 0.9f, 1f, 0.7f);
    public Color paddingColor = new Color(1f, 0.7f, 0.2f, 0.7f);

    void OnDrawGizmosSelected()
    {
        var fp = GetComponent<VehicleFootprint>();
        if (!fp) return;

        // local forward is the car’s forward (we keep prefab rotation at spawn)
        Vector3 f = transform.forward;
        Vector3 r = transform.right;

        // BODY box (length x width), centered at car position on the ground
        Vector3 bodySize = new Vector3(fp.width, 0.05f, fp.length);
        Gizmos.color = bodyColor;
        Gizmos.matrix = Matrix4x4.TRS(
            new Vector3(transform.position.x, transform.position.y + 0.03f, transform.position.z),
            transform.rotation,
            Vector3.one
        );
        Gizmos.DrawWireCube(Vector3.zero, bodySize);

        // PADDING box (adds extra front/back)
        float padLen = fp.length + fp.extraFront + fp.extraBack;
        Vector3 padSize = new Vector3(fp.width, 0.01f, padLen);
        Gizmos.color = paddingColor;
        Gizmos.DrawWireCube(Vector3.zero, padSize);

        // Front/back lines
        Handles.color = Color.red;
        Vector3 front = f * (padLen * 0.5f - fp.extraFront);
        Vector3 back = -f * (padLen * 0.5f - fp.extraBack);
        Handles.DrawLine(Vector3.zero, front);
        Handles.color = Color.green;
        Handles.DrawLine(Vector3.zero, back);

        // Label
        Handles.color = Color.white;
        Handles.Label(transform.position + Vector3.up * 0.2f,
            $"len {fp.length:F2}  width {fp.width:F2}\nfront +{fp.extraFront:F2}  back +{fp.extraBack:F2}\nslots {Mathf.Max(1, fp.slots)}");
    }
}
#endif
