using UnityEngine;

public class FollowPlayer : MonoBehaviour
{
    public Transform player;
    public Vector3 offset = new Vector3(0, 5, -10);
    public float smoothSpeed = 5f;
    public static bool disableFollow = false;

    void LateUpdate()
    {
        if (!player) return;
        if (disableFollow) return;

        Vector3 desiredPosition = player.position + offset;
        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
    }

    public void SetFollowEnabled(bool enabled)
    {
        disableFollow = !enabled;
    }
}
