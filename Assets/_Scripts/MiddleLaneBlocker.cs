using UnityEngine;

public class MiddleLaneBlocker : MonoBehaviour
{
    public float forwardLength = 15f; // Total z-length of the divider
    public float zOriginOffset = 0f; // Local offset from root to start
    public float zWorldStart => transform.position.z + zOriginOffset;
    public float zWorldEnd => zWorldStart + forwardLength;
  
    public bool IsBlockingPoint(Vector3 point)
    {
        float z = point.z;
        return z >= zWorldStart && z <= zWorldEnd;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(
            new Vector3(transform.position.x, transform.position.y, zWorldStart + forwardLength / 2f),
            new Vector3(2f, 1f, forwardLength)
        );
    }
    public Bounds GetWorldBounds()
    {
        float startZ = transform.position.z + zOriginOffset;
        float endZ = startZ + forwardLength;

        Vector3 center = new Vector3(transform.position.x, 0, (startZ + endZ) / 2f);
        Vector3 size = new Vector3(1f, 1f, endZ - startZ); // 1 unit wide and tall (adjust as needed)

        return new Bounds(center, size);
    }

}
