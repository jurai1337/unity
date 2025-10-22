using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RagdollEnabler : MonoBehaviour
{
    public Rigidbody[] ragdollBodies;
    public Collider[] ragdollColliders;
    public Animator animator;

    void Start()
    {
        SetRagdollState(false);
        
    }

    public void ActivateRagdoll()
    {
        StartCoroutine(DisablePhysicsAfterSeconds(3f));
        
        animator.enabled = false;
        SetRagdollState(true);
        
    }

    void SetRagdollState(bool state)
    {
        foreach (var rb in ragdollBodies)
            rb.isKinematic = !state;
            

        foreach (var col in ragdollColliders)
            col.enabled = state;
    }

    public void ApplyExplosionForce(Vector3 forceOrigin, float forceAmount = 10f, float upwardBoost = 2f, float backBoost = 2f)
{
    foreach (var rb in ragdollBodies)
    {
        if (rb == null) continue;

        Vector3 direction = rb.transform.position - forceOrigin;

        // Add upward and backward (relative to player forward)
        Vector3 upward = Vector3.up * upwardBoost;
        Vector3 backward = -transform.forward * backBoost;

        Vector3 finalForce = direction.normalized * forceAmount + upward + backward;

        rb.AddForce(finalForce, ForceMode.Impulse);
    }
}


    IEnumerator DisablePhysicsAfterSeconds(float t)
    {
        yield return new WaitForSeconds(t);
        foreach (var rb in GetComponentsInChildren<Rigidbody>())
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
        }
    }
}
