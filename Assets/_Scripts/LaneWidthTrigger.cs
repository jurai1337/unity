using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class LaneWidthTrigger : MonoBehaviour
{
    public float targetWidth = 2.5f;
    public bool oneShot = true;
    public bool cameraNarrow = false;   // true = dolly in; false = reset out
    public float transitionDuration = 0.35f; // default smooth time
    public static readonly System.Collections.Generic.List<LaneWidthTrigger> Active = new();
    public static event System.Action<LaneWidthTrigger> OnPlayerEntered;
    bool _fired;
   
    void OnEnable() { if (!Active.Contains(this)) Active.Add(this); }
    void OnDisable() { Active.Remove(this); }

    void OnTriggerEnter(Collider other)
    {
        if (_fired && oneShot) return;
        if (!other.CompareTag("Player")) return;

        var gen = FindObjectOfType<EndlessLevelGenerator>();
        if (gen) gen.BeginLaneWidthTransition(targetWidth, transitionDuration);

        var resp = FindObjectOfType<CameraWidthResponder>();
        if (resp) resp.SetNarrow(cameraNarrow);

        OnPlayerEntered?.Invoke(this);   // <-- notify arrow to hide immediately

        _fired = true;
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        Gizmos.color = cameraNarrow ? new Color(0.2f, 1f, 0.5f, 0.35f)
                                    : new Color(0.5f, 0.7f, 1f, 0.35f);
        var box = GetComponent<BoxCollider>();
        var m = transform.localToWorldMatrix;
        var c = m.MultiplyPoint(box.center);
        var s = Vector3.Scale(box.size, transform.lossyScale);
        Gizmos.matrix = Matrix4x4.TRS(c, transform.rotation, Vector3.one);
        Gizmos.DrawCube(Vector3.zero, s);
    }
#endif
}
