
using System.Collections;
using UnityEngine;
using UnityEngine.Animations.Rigging;

[RequireComponent(typeof(Animator))]
public class AimIK : MonoBehaviour
{
    [Header("Layer Setup")]
    public int aimLayerIndex = 1;
    public float aimBlendSpeed = 5f;

    [Header("Target Handling")]
    public Transform currentTarget; // assigned by external logic
    public Transform ikTarget; // the IK bone target (TwoBoneIKConstraint)
    public Vector3 aimOffset = new Vector3(0, 1.5f, 0); // offset from zombie root to head
    public float rotationOffsetY = 90f; // IK target rotation adjustment

    [Header("Aiming Conditions")]
    public float maxAimAngle = 25f; // angle within which aiming is considered accurate
    [Header("IK Rigging")]
    public TwoBoneIKConstraint rightArmIK;

    [Header("Debug")]
    public bool debugRay = true;
    public bool debugLogs = true;

    private Animator animator;
    public float layerWeight = 0f;
    private float timeSinceTargetLost = 0f;
    private bool wasAiming = false;
    private Movement movement;
    [SerializeField] private bool clampToBoost = true; // if true, IK hard-disables during Boost
    void Awake()
    {
        animator = GetComponent<Animator>();
        // find Movement on this object or up the hierarchy
        movement = GetComponent<Movement>();
        if (!movement) movement = GetComponentInParent<Movement>();
    }

    void Update()
    {
        bool boosting = clampToBoost && movement != null && movement.IsBoostActive;

        bool hasTarget = !boosting && currentTarget != null;

        if (hasTarget)
        {
            timeSinceTargetLost = 0f;
            layerWeight = Mathf.Lerp(layerWeight, 1f, Time.deltaTime * aimBlendSpeed);

            Vector3 worldTargetPos = currentTarget.position + aimOffset;
            // move IK target only if not boosting
            ikTarget.position = Vector3.Lerp(ikTarget.position, worldTargetPos, Time.deltaTime * 20f);

            Vector3 toTarget = worldTargetPos - ikTarget.position;
            if (toTarget != Vector3.zero)
                ikTarget.rotation = Quaternion.LookRotation(toTarget);
        }
        else
        {
            timeSinceTargetLost += Time.deltaTime;
            // when boosting, force target weight toward 0
            float tgt = boosting ? 0f : 0f; // keep as 0 but explicit for clarity
            layerWeight = Mathf.Lerp(layerWeight, tgt, Time.deltaTime * aimBlendSpeed);
        }

        // Apply animator layer and IK weights
        animator.SetLayerWeight(aimLayerIndex, layerWeight);
        if (rightArmIK != null)
            rightArmIK.weight = layerWeight;

        wasAiming = layerWeight > 0.95f;

        if (debugRay && currentTarget != null && !boosting)
        {
            Debug.DrawLine(transform.position + Vector3.up * 1.5f, currentTarget.position, Color.red);
        }
    }

    public bool IsAimingReady()
    {
        if (movement && movement.IsBoostActive) return false;
        return currentTarget != null && layerWeight > 0.95f;
    }
}
