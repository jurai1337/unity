using UnityEngine;

[RequireComponent(typeof(Collider))]
public class JumpSuccessZone : MonoBehaviour
{
    public bool countOnce = true;
    public float feetMinY = 0f;
    public OvercomeTracker tracker;

    bool _consumed;

    void Reset() { GetComponent<Collider>().isTrigger = true; }

    void OnTriggerEnter(Collider other)
    {
        if (_consumed && countOnce) return;
        if (!other.CompareTag("Player")) return;

        var mv = other.GetComponent<Movement>();
        if (mv == null) return;

        // If we are currently overcoming, DO NOT count as a jump-over
        if (mv.IsOvercoming) return;

        if (!tracker) tracker = GetComponentInParent<OvercomeTracker>();
        // optional extra guard: if this obstacle was just marked overcome, skip
        if (tracker && tracker.WasOvercomeRecently) return;

        var cc = other.GetComponent<CharacterController>();
        bool airborne = cc ? !cc.isGrounded : true;
        bool highEnough = (feetMinY <= 0f) || (other.transform.position.y >= feetMinY);

        if (airborne || highEnough)
        {
            GameEvents.JumpedOverCar();
            _consumed = true;
        }
    }
}
