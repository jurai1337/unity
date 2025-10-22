using UnityEngine;
using UnityEngine.AI;

/// Hard-locks this object to the ground plane (y = 0) and strips root-motion Y.
[DisallowMultipleComponent]
public class GroundPlaneClamp : MonoBehaviour
{
    [Tooltip("Also set NavMeshAgent.baseOffset = 0 each frame if present.")]
    public bool clampNavAgent = true;

    [Tooltip("Clamp in LateUpdate (after animations) to stomp any Y drift.")]
    public bool clampInLateUpdate = true;

    Animator anim;
    NavMeshAgent agent;
    Rigidbody rb;

    void Awake()
    {
        anim = GetComponentInChildren<Animator>();
        agent = GetComponent<NavMeshAgent>();
        rb = GetComponent<Rigidbody>();

        // Freeze physics Y if we have a Rigidbody
        if (rb)
        {
            rb.constraints |= RigidbodyConstraints.FreezePositionY;
            // Often helpful to limit tilt too:
            rb.constraints |= RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        }

        // Zero any existing height
        SnapYToZero();
        if (agent) agent.baseOffset = 0f;
    }

    void LateUpdate()
    {
        if (!clampInLateUpdate) return;

        // Reassert planar position
        SnapYToZero();

        if (clampNavAgent && agent)
            agent.baseOffset = 0f;
    }

    // If you use Animator RootMotion, strip Y from it.
    void OnAnimatorMove()
    {
        if (!anim || !anim.applyRootMotion) return;

        Vector3 delta = anim.deltaPosition;
        delta.y = 0f; // strip vertical motion
        transform.position += delta;

        // Keep rotation (usually yaw only)
        transform.rotation *= anim.deltaRotation;
        // Immediately clamp Y after applying root motion
        SnapYToZero();
    }

    void SnapYToZero()
    {
        var p = transform.position;
        if (p.y != 0f) { p.y = 0f; transform.position = p; }
    }
}
