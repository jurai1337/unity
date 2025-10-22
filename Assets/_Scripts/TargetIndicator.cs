using UnityEngine;

public class TargetIndicator : MonoBehaviour
{
    public Vector3 worldOffset = new Vector3(0, 1.8f, 0); // tweak per zombie height
    Transform _follow;
    Camera _cam;

    public void Follow(Transform t) { _follow = t; }
    public void Unfollow() { _follow = null; gameObject.SetActive(false); }

    void Awake() { _cam = Camera.main; gameObject.SetActive(false); }

    void LateUpdate()
    {
        if (!_follow) return;
        // position
        transform.position = _follow.position + worldOffset;
        // face camera (billboard)
        if (_cam) transform.rotation = Quaternion.LookRotation(_cam.transform.forward, Vector3.up);
    }

    public void Show(Transform t)
    {
        Follow(t);
        gameObject.SetActive(true);
    }
}
