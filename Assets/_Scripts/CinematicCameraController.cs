using UnityEngine;

[DefaultExecutionOrder(900)] // after FollowPlayer, before CameraShake(1000)
public class CinematicCameraController : MonoBehaviour
{
    public enum Mode { Default, TargetAware, CorridorAutoZoom, TargetAwarePlusCorridor }

    [Header("Scene Refs")]
    public Transform cameraRoot;      // <-- assign ShakePivot here
    public Camera cam;                // <-- Main Camera (child of ShakePivot)
    public Transform player;          // player root/hips
    public PlayerWeaponSystem pws;    // optional (for TargetAware)

    [Header("Arm / Framing")]
    public float baseHeight = 5f;
    public float baseArmLength = 10f;
    public float minArmLength = 5.5f;
    public float maxArmLength = 12f;
    public float armSmooth = 10f;

    [Header("Obstruction Avoidance")]
    public LayerMask collisionMask;   // walls/level only
    public float collisionRadius = 0.35f;
    public float collisionBuffer = 0.25f;

    [Header("Target-Aware Pan")]
    public Mode mode = Mode.Default;
    public float panWeight = 0.25f;
    public float maxPanYawDeg = 15f;
    public float aimSlerp = 8f;

    [Header("Width Change Zoom Offset")]
    public float narrowArmOffset = -1.4f;   // how much to move *in* on narrow
    public float narrowFovOffset = -5f;     // optional FOV tweak (negative = zoom in)
    public float zoomOffsetSmooth = 8f;

    float _armOffsetLerp, _armOffsetTarget;
    float _fovOffsetLerp, _fovOffsetTarget;

    [Header("Corridor Auto-Zoom")]
    public float corridorProbeWidth = 1.0f;
    public float corridorProbeDist = 3.5f;
    public float corridorTightThreshold = 0.9f;
    public float corridorDollyIn = 3.0f;
    public float corridorFovBoost = -8f; // negative = zoom in
    public float fovSmooth = 8f;
    public float baseFov = 60f;

    float _arm;
    float _fov;

    void Awake()
    {
        if (!cam) cam = GetComponentInChildren<Camera>(true);
        if (_arm == 0) _arm = Mathf.Clamp(baseArmLength, minArmLength, maxArmLength);
        if (_fov == 0) _fov = cam ? cam.fieldOfView : baseFov;
    }

    void LateUpdate()
    {
        if (!player || !cameraRoot || !cam)
        {
            // minimal fail-safe: keep child at base offset
            if (cameraRoot)
            {
                cameraRoot.localPosition = new Vector3(0f, baseHeight, -baseArmLength);
                cameraRoot.localRotation = Quaternion.identity;
            }
            return;
        }

        // 1) Decide look direction (pan towards target if enabled)
        Quaternion desiredYaw = ComputeDesiredYaw();
        _armOffsetLerp = Mathf.Lerp(_armOffsetLerp, _armOffsetTarget, Time.deltaTime * zoomOffsetSmooth);
        _fovOffsetLerp = Mathf.Lerp(_fovOffsetLerp, _fovOffsetTarget, Time.deltaTime * zoomOffsetSmooth);
        // 2) Arm length & FOV (corridor + obstruction)
        float desiredArm = baseArmLength + _armOffsetLerp;  
        float desiredFov = baseFov + _fovOffsetLerp;        

        if (mode == Mode.CorridorAutoZoom || mode == Mode.TargetAwarePlusCorridor)
        {
            if (IsTightCorridor())
            {
                desiredArm = Mathf.Max(minArmLength, baseArmLength - corridorDollyIn);
                desiredFov = baseFov + corridorFovBoost;
            }
        }

        desiredArm = ObstructionAdjustedArm(desiredArm, desiredYaw);

        // Smooth
        _arm = Mathf.Lerp(_arm, Mathf.Clamp(desiredArm, minArmLength, maxArmLength), Time.deltaTime * armSmooth);
        _fov = Mathf.Lerp(_fov, desiredFov, Time.deltaTime * fovSmooth);
        cam.fieldOfView = _fov;

        // 3) Apply to child (ShakePivot) — NOT this transform
        cameraRoot.localPosition = new Vector3(0f, baseHeight, -_arm);
        cameraRoot.localRotation = Quaternion.identity;

        // Pivot (this) handles yaw only (keep banking simple)
        transform.rotation = Quaternion.Slerp(transform.rotation, desiredYaw, Time.deltaTime * aimSlerp);
    }

    Quaternion ComputeDesiredYaw()
    {
        Vector3 fwd = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
        if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;

        // Default: face where player is heading
        Vector3 playerCenter = player.position + Vector3.up * 1.6f;
        Vector3 toPlayer = playerCenter - transform.position;
        Vector3 flatToPlayer = Vector3.ProjectOnPlane(toPlayer, Vector3.up).normalized;
        Quaternion baseYaw = Quaternion.LookRotation(flatToPlayer, Vector3.up);

        // Target-aware bias
        if ((mode == Mode.TargetAware || mode == Mode.TargetAwarePlusCorridor) && pws && pws.currentZombieTarget)
        {
            Vector3 tpos = pws.currentZombieTarget.transform.position + Vector3.up * 1.2f;
            Vector3 panPoint = Vector3.Lerp(playerCenter, tpos, panWeight);
            Vector3 flatToPan = Vector3.ProjectOnPlane(panPoint - transform.position, Vector3.up);
            if (flatToPan.sqrMagnitude > 0.001f)
            {
                Quaternion targetYaw = Quaternion.LookRotation(flatToPan.normalized, Vector3.up);
                // clamp yaw offset
                float yawDelta = Mathf.DeltaAngle(transform.eulerAngles.y, targetYaw.eulerAngles.y);
                yawDelta = Mathf.Clamp(yawDelta, -maxPanYawDeg, maxPanYawDeg);
                return Quaternion.Euler(0f, transform.eulerAngles.y + yawDelta, 0f);
            }
        }
        return baseYaw;
    }

    float ObstructionAdjustedArm(float desiredArm, Quaternion yaw)
    {
        // world pivot = this (FramingPivot)
        Vector3 pivot = transform.position;
        // desired world cam position = pivot + yaw * (0, baseHeight, -desiredArm)
        Vector3 local = new Vector3(0f, baseHeight, -desiredArm);
        Vector3 worldDesired = pivot + (yaw * local);

        Vector3 dir = (worldDesired - pivot);
        float dist = dir.magnitude;
        if (dist <= 0.001f) return desiredArm;
        dir /= dist;

        if (Physics.SphereCast(pivot, collisionRadius, dir, out var hit, dist, collisionMask, QueryTriggerInteraction.Ignore))
        {
            float safe = Mathf.Max(0.1f, hit.distance - collisionBuffer);
            return Mathf.Min(desiredArm, safe);
        }
        return desiredArm;
    }
    public void SetNarrowMode(bool narrow)
    {
        _armOffsetTarget = narrow ? narrowArmOffset : 0f;
        _fovOffsetTarget = narrow ? narrowFovOffset : 0f;
    }
    bool IsTightCorridor()
    {
        Vector3 fwd = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
        Vector3 left = Vector3.Cross(Vector3.up, fwd).normalized;

        Vector3 originL = player.position + left * corridorProbeWidth + Vector3.up * 1.0f;
        Vector3 originR = player.position - left * corridorProbeWidth + Vector3.up * 1.0f;

        bool hitL = Physics.Raycast(originL, fwd, out var h1, corridorProbeDist, collisionMask, QueryTriggerInteraction.Ignore);
        bool hitR = Physics.Raycast(originR, fwd, out var h2, corridorProbeDist, collisionMask, QueryTriggerInteraction.Ignore);
        if (!hitL || !hitR) return false;

        return (h1.distance < corridorTightThreshold && h2.distance < corridorTightThreshold);
    }

    // quick tester
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.C))
        {
            mode = (Mode)(((int)mode + 1) % System.Enum.GetValues(typeof(Mode)).Length);
            Debug.Log("Camera mode: " + mode);
        }
    }
}
