using UnityEngine;

[RequireComponent(typeof(Collider))]
public class OvercomeGate : MonoBehaviour
{
    [Tooltip("Leave empty to auto-find on parent/root")]
    public OvercomeTracker tracker;
    public bool countOnce = true;
    public string obstacleId = ""; // optional tag/kind for objectives

    bool _consumed;

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (_consumed && countOnce) return;
        if (!other.CompareTag("Player")) return;

        var mv = other.GetComponent<Movement>();
        if (mv == null) return;

        // Only count if we are TRULY in the Overcome/vault state right now
        if (!mv.IsOvercoming) return;

        if (!tracker) tracker = GetComponentInParent<OvercomeTracker>();
        tracker?.MarkOvercome();

        GameEvents.ObstacleOvercame(obstacleId);
        _consumed = true;
    }
}
