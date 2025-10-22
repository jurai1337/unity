using UnityEngine;

[RequireComponent(typeof(Collider))]
public class SlideSuccessZone : MonoBehaviour
{
    [Tooltip("Count only once per obstacle.")]
    public bool countOnce = true;

    bool _consumed;

    void Reset()
    {
        var col = GetComponent<Collider>();
        col.isTrigger = true; // make sure it's a trigger
    }

    void OnTriggerEnter(Collider other)
    {
        if (_consumed && countOnce) return;
        if (!other.CompareTag("Player")) return;

        var mv = other.GetComponent<Movement>();
        if (mv != null && mv.IsSliding)
        {
            GameEvents.SlidUnderObstacle();
            _consumed = true;
            // (Optional) small local FX or audio here if you want
        }
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        var col = GetComponent<Collider>();
        if (!col) return;
        Gizmos.color = new Color(0f, 1f, 1f, 0.25f);
        var box = col as BoxCollider;
        if (box)
        {
            var m = transform.localToWorldMatrix;
            var center = m.MultiplyPoint(box.center);
            var size = Vector3.Scale(box.size, transform.lossyScale);
            Gizmos.matrix = Matrix4x4.TRS(center, transform.rotation, Vector3.one);
            Gizmos.DrawCube(Vector3.zero, size);
            Gizmos.matrix = Matrix4x4.identity;
        }
    }
#endif
}
