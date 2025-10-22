#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

[ExecuteAlways]
public class LethalObstacle : MonoBehaviour
{
    [Tooltip("Height above which player can overcome this obstacle (world Y)")]
    public float overcomeThresholdY = 1.4f;

    [Tooltip("Should player slide after overcoming this obstacle?")]
    public bool continueWithSlide = false;

    private void OnDrawGizmos()
    {
        // Threshold line
        Gizmos.color = Color.yellow;
        Vector3 center = GetComponent<Collider>()?.bounds.center ?? transform.position;
        Vector3 left = new Vector3(center.x - 1f, overcomeThresholdY, center.z);
        Vector3 right = new Vector3(center.x + 1f, overcomeThresholdY, center.z);
        Gizmos.DrawLine(left, right);

        // Label
#if UNITY_EDITOR
        Handles.Label(center + Vector3.up * 1.2f, $"Overcome Y: {overcomeThresholdY}");
#endif
    }
}
