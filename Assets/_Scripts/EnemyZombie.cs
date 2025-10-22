using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public class EnemyZombie : MonoBehaviour
{
    public enum ZombieState { Idle, Chasing, Dead, Feeding }
    public ZombieState currentState = ZombieState.Idle;
    public Transform targetPoint;
    public Transform patrolPointA, patrolPointB;
    private Transform currentPatrolTarget;
    public float idleWalkSpeed = 1.5f;
    private bool isWaitingAtPatrolPoint = false;
    public float patrolWaitTime = 1.5f; // seconds to wait before moving to next point
    [Header("Feeding")]
    public float feedApproachSpeed = 1.6f;            // slower approach to corpse
    public float feedStopDistance = 0.5f;             // when to stop and kneel
    public Transform mouthOrHead;                     // where blood should spawn
    private bool feedingApproachPhase = false; // NEW – true while we walk to corpse
    private Transform feedTarget;
    private Vector3 feedOffset;
    private bool isFeeding = false;
    private Coroutine feedingRoutine;
    [Header("Feeding Reachability Safety")]
    [Tooltip("If corpse Y - ground Y exceeds this while feeding, abort feeding to avoid floating.")]
    public float maxAllowedCorpseGap = 0.75f;
    [Header("Feeding Grounding & FX")]
    public LayerMask groundMask;                // set to Ground
    public float groundProbeUp = 2f;
    public float groundProbeDown = 4f;
    public GameObject bloodFXPrefab;            // reuse your projectile blood or a new FX
    public Vector2 bloodIntervalRange = new Vector2(0.25f, 0.6f);
    private bool prevApplyRootMotion;
    private float eatGroundY;                   // locked ground height while eating
    private Coroutine bloodRoutine;
    [Header("Animator Params")]
    [SerializeField] string locomotionSpeedParam = "Speed"; // set to your blend-tree speed param
    [SerializeField] bool locomotionUsesSpeed = true;       // false if you use a bool/trigger instead
    [SerializeField] string locomotionWalkBool = "Walk";    // used if locomotionUsesSpeed == false
    [SerializeField] string feedStartTrigger = "FeedStart"; // your kneel intro
    [SerializeField] string feedLoopBool = "IsFeeding";     // enables loop state
    [SerializeField] string feedLoopStateName = "FeedLoop"; // OPTIONAL: exact state name
    [SerializeField] string feedLoopStateTag = "FeedLoop"; // OPTIONAL: or tag assigned to that state
    public static System.Action<EnemyZombie> OnAnyZombieKilled;
    [SerializeField] Rigidbody rootRb;          // assign if you have a main rigidbody
    [SerializeField] bool useRagdoll = false;   // tick if your zombie has ragdoll rigidbodies

    Rigidbody[] _rb;
    Collider[] _cols;
    Transform _ragRoot;
    static int LAYER_DEAD = -1;

    [Header("Unstuck / Slide")]
    public float stuckSlideStrength = 0.7f;   // how strongly to slide along obstacle
    public float stuckWidenAngle = 45f;    // wider angle to try after a short stall
    public int extraFanPerSide = 2;      // extra fan casts per side in the wider try
    public float stuckBackoffTime = 0.25f;  // seconds to back off if still blocked
    public float stuckBackoffSpeed = 1.2f;   // speed while backing off
    public float stuckThreshold = 0.15f;  // seconds considered stuck
                                          // Smooth steering / jitter control 
    [Header("Steer Smoothing")]
    [Tooltip("How fast desired direction reacts to changes (higher = snappier, lower = smoother).")]
    public float steerResponsiveness = 10f;   // try 6–14
    [Tooltip("Clamp the change in facing (deg/sec).")]
    public float maxTurnDegreesPerSec = 360f; // try 240–420

    //  Soft separation (to avoid overlaps) 
    [Header("Crowd Separation")]
    public float separationRadius = 0.7f;     // half shoulder distance
    public float separationWeight = 1.0f;     // 0.5–2.0
    public float separationHardPush = 0.15f;  // small positional nudge (meters) added in OnAnimatorMove
    [Tooltip("Only consider these layers for neighbor zombies.")]
    public LayerMask zombieNeighborsMask;     // set to your Zombies layer(s)
    [Tooltip("How many neighbors to consider (perf clamp).")]
    public int maxNeighbors = 8;

    // Hysteresis to avoid state flip-flop when blocked 
    [Header("Blocked Hysteresis")]
    public float minSlideHoldTime = 0.15f;
    public float minBackoffHoldTime = 0.2f;
    [Header("Planar Lock (no vertical movement)")]
    public bool forcePlanar = true;
    public float planarY = 0f; // your ground height (0 if your track is at y=0)
    // internal
    private Vector3 smoothedDesiredDir = Vector3.zero;
    private float holdSlideUntil = -999f;
    private float holdBackoffUntil = -999f;
    private int tieBreakBias; // -1 or +1 to break left/right ties consistently


    private float blockedTimer = 0f;
    private bool doingBackoff = false;
    private float backoffUntil = 0f;
    [Header("Obstacle Probing")]
    public float probeRadius = 0.25f;  // thickness of the sweep
    public float probeForward = 1.2f;   // how far ahead to check
    public float shinHeight = 0.35f;  // lower sweep height
    public float chestHeight = 1.1f;   // upper sweep height
    public float lateralOffset = 0.35f;  // left/right offset for parallel sweeps
    public int fanRaysPerSide = 1;      // 0 = just center 1 = center+left+right
    public float sidestepAngle = 25f;    // degrees to try when blocked
    public float sidestepBias = 1.0f;   // weight to blend side step vs. forward
    private Vector3 desiredMoveDir = Vector3.zero;
    private bool isBlockedForward = false;
    public enum ZombieSide { Left, Right }
    public ZombieSide side;
    public int laneIndex;
    public ShootZone currentZone; // Assigned by ShootZone
    public Vector3 bulletDirection;
    private float knockBackForce;
    public float detectRange = 8f;
    public float chaseSpeed = 3f;
    [System.Serializable]
    public class ZombieHitPoint
    {
        public string name; // "Head", "Torso", "Leg"
        public Transform point;
        public float damageMultiplier = 1f;
    }
    
    public List<ZombieHitPoint> hitPoints;
    [SerializeField] private Transform headTransform;
    [SerializeField] private GameObject headExplosionParticles;
    [SerializeField] private GameObject[] gibPrefabs;
    private Animator anim;
    private SkinnedMeshRenderer[] appearances;
    private ZombieHealth health;
    public bool isDisqualified = false;
    private PlayerWeaponSystem weaponSystem;
    private Transform player;
    public bool isAlive = true;
    public static List<EnemyZombie> AllZombies = new List<EnemyZombie>();
    public GameObject ragdollRoot;
    [Header("Grab Settings")]
    [SerializeField] private Collider grabCollider;
    [SerializeField] private ZombieHandGrab handGrab; // assign the hand trigger script in inspector

    public float grabRange = 1.2f;
    public float grabCooldown = 3f;
    private float lastGrabTime = -999f;
    private bool isGrabbing = false;

    void OnEnable() => AllZombies.Add(this);
    void OnDisable() => AllZombies.Remove(this);
    void Awake()
    {
        if (!rootRb) rootRb = GetComponent<Rigidbody>();
       // _rb = GetComponentsInChildren<Rigidbody>(includeInactive: true);
        _ragRoot = ragdollRoot ? ragdollRoot.transform : transform;
        _rb = _ragRoot.GetComponentsInChildren<Rigidbody>(true);
        _cols = _ragRoot.GetComponentsInChildren<Collider>(true);
        if (LAYER_DEAD < 0) LAYER_DEAD = LayerMask.NameToLayer("DeadZombies");

    }
    void Start()
    {
        grabCollider.enabled = false;
        health = GetComponent<ZombieHealth>();
        RandomizeAppearance();
        anim = GetComponent<Animator>();
        tieBreakBias = (GetInstanceID() & 1) == 0 ? -1 : +1; // half prefer left, half prefer right

        // Random animation offset to break sync
        anim.Play(anim.GetCurrentAnimatorStateInfo(0).shortNameHash, -1, Random.Range(0f, 1f));

        // Small random speed variation 
        idleWalkSpeed *= Random.Range(0.9f, 1.1f);
        chaseSpeed *= Random.Range(0.9f, 1.1f);

        anim.applyRootMotion = true;
        weaponSystem = FindFirstObjectByType<PlayerWeaponSystem>();
        player = GameObject.FindGameObjectWithTag("Player")?.transform;
    }


    void Update()
    {
        if (!isAlive || currentState == ZombieState.Dead) return;
        if (currentState == ZombieState.Feeding)
        {
            SnapToGround(); // keep grounded if needed
            return;         // skip chase/idle logic entirely
        }
        float distance = Vector3.Distance(transform.position, player.position);

        if (currentState == ZombieState.Idle && distance <= detectRange)
        {
            currentState = ZombieState.Chasing;
            if (anim) anim.SetTrigger("Walk");
        }


        if (currentState == ZombieState.Idle)
        {
            if (patrolPointA && patrolPointB)
            {
                if (currentPatrolTarget == null)
                    currentPatrolTarget = patrolPointA;

                if (!isWaitingAtPatrolPoint)
                {
                    Vector3 moveDir = ComputeMoveDir(currentPatrolTarget.position);
                    desiredMoveDir = moveDir;
                    if (moveDir != Vector3.zero)
                    {
                        FaceTarget(transform.position + moveDir);
                        // non-root-motion fallback:
                        // if (!anim.applyRootMotion) transform.position += moveDir * idleWalkSpeed * Time.deltaTime;
                    }
                    float t = 1f - Mathf.Exp(-steerResponsiveness * Time.deltaTime);
                    smoothedDesiredDir = Vector3.Slerp(
                        smoothedDesiredDir == Vector3.zero ? transform.forward : smoothedDesiredDir,
                        moveDir == Vector3.zero ? transform.forward : moveDir,
                        t
                    );
                    desiredMoveDir = smoothedDesiredDir;
                    // Root motion will move them; no manual MoveTowards()
                    if (Vector3.Distance(transform.position, currentPatrolTarget.position) < 0.1f)
                        StartCoroutine(PatrolWait());

                    if (anim && !anim.GetCurrentAnimatorStateInfo(0).IsName("Walk"))
                        anim.SetTrigger("Walk");
                }

                else if (anim && !anim.GetCurrentAnimatorStateInfo(0).IsName("Idle"))
                {
                    desiredMoveDir = Vector3.zero;

                    anim.SetTrigger("Idle");
                }
            }
        }

        // In Chase mode:
        if (currentState == ZombieState.Chasing && !isGrabbing)
        {
            Vector3 moveDir = ComputeMoveDir(player.position);
            desiredMoveDir = moveDir; // used by OnAnimatorMove

            // Rotate toward desired direction even if currently blocked
            if (moveDir != Vector3.zero)
                FaceTarget(transform.position + moveDir);

            float distToPlayer = Vector3.Distance(transform.position, player.position);
            if (distToPlayer <= grabRange && Time.time - lastGrabTime >= grabCooldown)
                TryGrabPlayer();
        }
        if (isAlive)
            SnapToGround();
    }
    
    private bool HasObstacleForward(Vector3 dir) => HasObstacleForward(dir, out _);

    private bool HasObstacleForward(Vector3 dir, out RaycastHit firstHit)
    {
        firstHit = default;
        if (dir.sqrMagnitude < 0.0001f) return false;

        float[] heights = { shinHeight, chestHeight };
        Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
        Vector3[] laterals = fanRaysPerSide > 0
            ? new Vector3[] { Vector3.zero, right * lateralOffset, -right * lateralOffset }
            : new Vector3[] { Vector3.zero };

        foreach (float h in heights)
        {
            foreach (var lat in laterals)
            {
                Vector3 basePos = transform.position + Vector3.up * h + lat;
                Vector3 p1 = basePos;
                Vector3 p2 = basePos + Vector3.up * 0.01f;

                if (Physics.CapsuleCast(p1, p2, probeRadius, dir, out RaycastHit hit, probeForward))
                {
                    if (hit.collider != null && hit.collider.CompareTag("Obstacle"))
                    {
                        firstHit = hit;
                        return true;
                    }
                }
            }
        }
        return false;
    }

    void OnAnimatorMove()
    {
        if (!anim || currentState == ZombieState.Dead || !isAlive) return;

        Vector3 delta = anim.deltaPosition;
        transform.rotation *= anim.deltaRotation;

        if (currentState == ZombieState.Feeding)
        {
            if (feedingApproachPhase)
            {
                // your usual projection so they can walk in
                Vector3 dir = desiredMoveDir != Vector3.zero ? desiredMoveDir.normalized : transform.forward;
                Vector3 fwd = Vector3.Project(delta, dir);
                Vector3 side = delta - fwd;
                delta = isBlockedForward ? side * 0.25f : fwd + side * 0.35f;

                // fallback push if clip has no root-motion
                if (delta.sqrMagnitude < 0.00001f)
                    delta += dir * feedApproachSpeed * Time.deltaTime;

                // vertical: glue to ground during approach too
                delta.y = 0f;
                transform.position += delta;
                transform.position = new Vector3(transform.position.x, GroundY(transform.position), transform.position.z);
                return;
            }
            else
            {
                // eat phase: stay put and locked to ground
                delta *= 0.02f;       // tiny micro-motion if needed
                delta.y = 0f;
                transform.position += delta;
                transform.position = new Vector3(transform.position.x, eatGroundY, transform.position.z);
                return;
            }
        }

        // normal locomotion (your existing projection) …
        Vector3 dirN = desiredMoveDir != Vector3.zero ? desiredMoveDir.normalized : transform.forward;
        Vector3 fwdN = Vector3.Project(delta, dirN);
        Vector3 sideN = delta - fwdN;
        delta = isBlockedForward ? sideN * 0.25f : fwdN + sideN * 0.35f;
        delta.y = 0f;
        transform.position += delta;
    }

    float GroundY(Vector3 pos)
    {
        if (Physics.Raycast(pos + Vector3.up * groundProbeUp, Vector3.down, out var hit, groundProbeUp + groundProbeDown, groundMask))
            return hit.point.y;
        return pos.y;
    }

    private Vector3 SurfaceSlideDir(Vector3 desiredDir, in RaycastHit hit)
    {
        // tangent along the obstacle surface (horizontal plane)
        Vector3 normal = hit.normal; normal.y = 0f;
        if (normal.sqrMagnitude < 0.0001f) return Vector3.zero;

        Vector3 tangentA = Vector3.Cross(Vector3.up, normal).normalized;
        Vector3 tangentB = -tangentA;

        // pick the tangent that best preserves our desired heading
        return (Vector3.Dot(tangentA, desiredDir) >= Vector3.Dot(tangentB, desiredDir)) ? tangentA : tangentB;
    }
    Vector3 ComputeSeparation()
    {
        Vector3 accum = Vector3.zero;
        int count = 0;
        // Approximate zombie body as a capsule at shinchest heights
        Vector3 a = transform.position + Vector3.up * shinHeight;
        Vector3 b = transform.position + Vector3.up * chestHeight;
        Collider[] hits = Physics.OverlapCapsule(a, b, separationRadius, zombieNeighborsMask, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < hits.Length && count < maxNeighbors; i++)
        {
            var other = hits[i];
            if (!other || other.attachedRigidbody == null) continue;

            var otherRoot = other.attachedRigidbody.transform.root;
            if (otherRoot == transform.root) continue; // self
            var otherZombie = otherRoot.GetComponent<EnemyZombie>();
            if (otherZombie == null || !otherZombie.isAlive) continue;

            Vector3 toMe = transform.position - otherRoot.position;
            toMe.y = 0f;
            float dist = toMe.magnitude + 1e-4f;
            if (dist > separationRadius * 1.5f) continue; // optional widen
            accum += toMe / (dist * dist); // inverse-square push
            count++;
        }

        if (count == 0) return Vector3.zero;
        accum.y = 0f;
        return accum.normalized;
    }

    private bool IsObstacleHit(RaycastHit hit)
    {
        if (hit.collider == null) return false;
        // Ignore triggers (like your hurt box)
        if (hit.collider.isTrigger) return false;

        // Treat collider or its root as an obstacle if either has the tag
        if (hit.collider.CompareTag("Obstacle")) return true;
        var root = hit.collider.transform.root;
        return root != null && root.CompareTag("Obstacle");
    }
    private void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying) return;

        Vector3 origin = transform.position;
        Vector3[] heights = { origin + Vector3.up * shinHeight, origin + Vector3.up * chestHeight };

        Gizmos.color = Color.yellow;
        foreach (var p in heights)
        {
            Gizmos.DrawWireSphere(p, probeRadius);
            Gizmos.DrawWireSphere(p + Vector3.up * 0.01f, probeRadius);
            Gizmos.DrawLine(p + Vector3.right * probeRadius, p + Vector3.up * 0.01f + Vector3.right * probeRadius);
            Gizmos.DrawLine(p - Vector3.right * probeRadius, p + Vector3.up * 0.01f - Vector3.right * probeRadius);
        }

        Vector3 dir = transform.forward; dir.y = 0f; dir.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;

        Gizmos.color = Color.cyan;
        Vector3[] laterals = fanRaysPerSide > 0
            ? new Vector3[] { Vector3.zero, right * lateralOffset, -right * lateralOffset }
            : new Vector3[] { Vector3.zero };

        foreach (var p in heights)
        {
            foreach (var lat in laterals)
            {
                Vector3 start = p + lat + Vector3.up * 0.005f;
                Gizmos.DrawLine(start, start + dir * probeForward);
                Gizmos.DrawWireSphere(start + dir * probeForward, 0.05f);
            }
        }
    }
    private IEnumerator PatrolWait()
    {
        isWaitingAtPatrolPoint = true;
        // Pick the next patrol point
        currentPatrolTarget = currentPatrolTarget == patrolPointA ? patrolPointB : patrolPointA;

        yield return new WaitForSeconds(patrolWaitTime);
        isWaitingAtPatrolPoint = false;
    }

    void FaceTarget(Vector3 targetPosition)
    {
        Vector3 dir = (targetPosition - transform.position);
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;

        float maxStep = maxTurnDegreesPerSec * Time.deltaTime;
        Quaternion target = Quaternion.LookRotation(dir.normalized);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, target, maxStep);
    }
    // called by animation event when grab phase starts
    public void StartGrabPhase()
    {
        if (grabCollider) grabCollider.enabled = true;
        if (handGrab) handGrab.ResetGrabPhase();
        isGrabbing = true;
    }

    // called by animation event when grab phase ends
    public void EndGrabPhase()
    {
        isGrabbing = false;
        if (grabCollider) grabCollider.enabled = false;
        if (handGrab) handGrab.ResetGrabPhase();
    }

    public bool IsInGrabbingPhase()
    {
        return isGrabbing; // you already had something like this
    }

    // called when hand actually dealt damage
    public void OnSuccessfulGrab()
    {
        // transition out of grab if needed
        EndGrabPhase();
    }
    void TryGrabPlayer()
    {
        if (anim) anim.SetTrigger("Grab");
        grabCollider.enabled = true;
        isGrabbing = true;
        // Optional: disable movement logic here
        StartCoroutine(EndGrabAfterDelay());
    }
    IEnumerator EndGrabAfterDelay()
    {
        // grabCollider.enabled = isGrabbing;

        yield return new WaitForSeconds(1f); // Duration of grab animation
        isGrabbing = false;
    }
    private Vector3 ComputeMoveDir(Vector3 targetPos)
    {
        // honor current backoff window
        if (doingBackoff || Time.time < holdBackoffUntil)
        {
            if (Time.time < backoffUntil) return -transform.forward * stuckBackoffSpeed;
            doingBackoff = false;
        }

        Vector3 forward = (targetPos - transform.position); forward.y = 0f;
        forward = forward.sqrMagnitude > 0.001f ? forward.normalized : transform.forward;

        //  separation bias (soft) 
        Vector3 sep = ComputeSeparation() * separationWeight;
        if (sep != Vector3.zero)
            forward = (forward + sep).normalized;

        bool centerBlocked = HasObstacleForward(forward, out RaycastHit centerHit);
        if (!centerBlocked) { blockedTimer = 0f; isBlockedForward = false; return forward; }

        Vector3 leftDir = Quaternion.AngleAxis(-sidestepAngle, Vector3.up) * forward;
        Vector3 rightDir = Quaternion.AngleAxis(+sidestepAngle, Vector3.up) * forward;

        bool leftBlocked = HasObstacleForward(leftDir);
        bool rightBlocked = HasObstacleForward(rightDir);

        if (!leftBlocked && rightBlocked) { blockedTimer = 0f; isBlockedForward = true; holdSlideUntil = Time.time + minSlideHoldTime; return Vector3.Normalize(forward * (1f - sidestepBias) + leftDir * sidestepBias); }
        if (!rightBlocked && leftBlocked) { blockedTimer = 0f; isBlockedForward = true; holdSlideUntil = Time.time + minSlideHoldTime; return Vector3.Normalize(forward * (1f - sidestepBias) + rightDir * sidestepBias); }

        if (!leftBlocked && !rightBlocked)
        {
            blockedTimer = 0f; isBlockedForward = true; holdSlideUntil = Time.time + minSlideHoldTime;

            //  include separation when scoring both sides 
            float lScore = ClearanceScore(leftDir) + Vector3.Dot(leftDir, sep) * 0.5f;
            float rScore = ClearanceScore(rightDir) + Vector3.Dot(rightDir, sep) * 0.5f;

            Vector3 pick = (lScore > rScore) ? leftDir : (rScore > lScore ? rightDir : (tieBreakBias < 0 ? leftDir : rightDir));
            return Vector3.Normalize(forward * (1f - sidestepBias) + pick * sidestepBias);
        }

        //  both narrow sides blocked
        blockedTimer += Time.deltaTime;
        isBlockedForward = true;

        // 1) Wider fan for a short hold window 
        if (blockedTimer < stuckThreshold || Time.time < holdSlideUntil)
        {
            float step = stuckWidenAngle / Mathf.Max(1, extraFanPerSide);
            for (int k = 1; k <= extraFanPerSide; k++)
            {
                float ang = step * k;
                Vector3 l = Quaternion.AngleAxis(-ang, Vector3.up) * forward;
                Vector3 r = Quaternion.AngleAxis(+ang, Vector3.up) * forward;

                if (!HasObstacleForward(l)) return Vector3.Normalize(forward * (1f - sidestepBias) + l * sidestepBias);
                if (!HasObstacleForward(r)) return Vector3.Normalize(forward * (1f - sidestepBias) + r * sidestepBias);
            }
        }

        // 2) Slide along surface
        Vector3 slide = SurfaceSlideDir(forward, centerHit) * stuckSlideStrength;
        if (slide.sqrMagnitude > 0.0001f && !HasObstacleForward(slide))
        {
            holdSlideUntil = Time.time + minSlideHoldTime; // NEW
            return slide.normalized;
        }

        // 3) Brief backoff (NEW: hold window to avoid ping-pong)
        doingBackoff = true;
        backoffUntil = Time.time + stuckBackoffTime;
        holdBackoffUntil = Time.time + minBackoffHoldTime; // NEW
        return -transform.forward * stuckBackoffSpeed;
    }

    // Higher score == fewer hits along that path
    private float ClearanceScore(Vector3 dir)
    {
        float score = 0f;
        float step = probeForward / 3f; // sample 3 steps
        for (int i = 1; i <= 3; i++)
        {
            float dist = i * step;

            // sample at chest height center
            Vector3 basePos = transform.position + Vector3.up * chestHeight;
            Vector3 p1 = basePos;
            Vector3 p2 = basePos + Vector3.up * 0.01f;

            if (!Physics.CapsuleCast(p1, p2, probeRadius, dir, out RaycastHit hit, dist) ||
                (hit.collider != null && !hit.collider.CompareTag("Obstacle") || hit.collider.CompareTag("Lethal")))
            {
                score += 1f; // add for each step without an obstacle
            }
        }
        return score;
    }

    public void CancelGrab()
    {
        isGrabbing = false;
        if (grabCollider) grabCollider.enabled = false;
        if (handGrab) handGrab.ResetGrabPhase();
    }

    public ZombieHitPoint GetRandomHitPoint()
    {
        if (hitPoints == null || hitPoints.Count == 0)
            return null;

        int index = Random.Range(0, hitPoints.Count);
        return hitPoints[index];
    }
    public ZombieHitPoint MatchHitPoint(Transform hitTransform)
    {
        foreach (var hp in hitPoints)
        {
            if (hp.point == hitTransform)
                return hp;
        }
        return null;
    }
    public void MarkAsBehindPlayer()
    {
        isDisqualified = true;
    }
   
    void SetLayerRecursively(GameObject obj, int newLayer)
    {
        obj.layer = newLayer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, newLayer);
        }
    }
    public void TakeDamage(float damage, Vector3 knockback, float force)
    {
        if (!isAlive) return;
        if (!health)
        {
            Debug.LogWarning($"[Zombie] Missing ZombieHealth on {name}. Auto-dying.");
            DieByRamming(knockback); // or just Die();
            return;
        }
        health.CurrentHP -= damage;
        knockBackForce = force;
        if (health.CurrentHP <= 0) DieByRamming(knockback);
        else if (currentState == ZombieState.Idle)
        {
            currentState = ZombieState.Chasing;
            if (anim) anim.SetTrigger("Walk");
        }
    }

    IEnumerator FinalTextDelay()
    {
        yield return new WaitForSeconds(0.3f);
        ScorePopup.Create(transform.position + Vector3.up * 1f, 100, "KILL!");
        ScoreManager.Instance.AddScore(50, "Zombie Kill");
    }
    void DieByRamming(Vector3 forceDir, float force)
    {
        knockBackForce = force;                   // <-- make force available to ragdoll
        DieByRamming(forceDir);                   // calls ActivateRagdoll(true, forceDir)
    }
    void DieByRamming(Vector3 forceDir)
    {
        isAlive = false;
        if (weaponSystem != null && weaponSystem.IsCurrentlyTargeting(this))
        {
            weaponSystem.ClearCurrentTarget();
        }
        currentState = ZombieState.Dead;     
        OnAnyZombieKilled?.Invoke(this);
        GameEvents.ZombieKilled();
        ActivateRagdoll(true, forceDir);
        int deadZombieLayer = LayerMask.NameToLayer("DeadZombies");
        SetLayerRecursively(gameObject, deadZombieLayer);  // apply to all children
        StartCoroutine(FinalTextDelay());
        IgnorePlayerCollision();
        Destroy(gameObject, 15f);
        
    }
    System.Collections.IEnumerator KnockbackTween(Vector3 dir)
    {
        float t = 0f; float dur = 0.25f;
        Vector3 start = transform.position;
        Vector3 end = start + dir.normalized * 4.0f + Vector3.up * 1.0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / dur), 2f);
            transform.position = Vector3.Lerp(start, end, k);
            yield return null;
        }
    }
    public void LaunchFromPlayer(Vector3 dir, float forwardForce, float upForce, bool killOnHit)
    {
        if (killOnHit)
        {
            // Single source of truth: ragdoll shove happens inside ActivateRagdoll
            DieByRamming(dir.normalized + Vector3.up * (upForce / Mathf.Max(0.01f, forwardForce)),
                         forwardForce);
            return;
        }

        if (useRagdoll && _rb != null && _rb.Length > 0)
        {
            foreach (var rb in _rb)
            {
                if (!rb || rb.isKinematic) continue;
                rb.AddForce(dir.normalized * forwardForce + Vector3.up * upForce, ForceMode.VelocityChange);
            }
        }
        else if (rootRb)
        {
            rootRb.isKinematic = false;
            rootRb.AddForce(dir.normalized * forwardForce + Vector3.up * upForce, ForceMode.VelocityChange);
        }
        else
        {
            // fallback: simple tween push if no RBs at all
            StopAllCoroutines();
            StartCoroutine(KnockbackTween(dir));
        }

        if (killOnHit)
        {
            // If you need to swap to ragdoll, do that here before/after Die()
            DieByRamming(dir);
        }
    }

    public void ActivateRagdoll(bool state, Vector3? forceDir = null)
    {
        gameObject.layer = LAYER_DEAD;

        for (int i = 0; i < _rb.Length; i++)
        {
            var rb = _rb[i]; if (!rb) continue;
            rb.isKinematic = !state;
            if (state)
            {
                rb.constraints = RigidbodyConstraints.None;
                rb.useGravity = true;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            }
        }
        for (int i = 0; i < _cols.Length; i++)
        {
            var c = _cols[i]; if (!c) continue;
            c.enabled = state;
        }

        var anim = GetComponent<Animator>(); if (anim) anim.enabled = !state;
        var mainCol = GetComponent<Collider>(); if (mainCol) mainCol.enabled = !state;
        var mainRb = GetComponent<Rigidbody>(); if (mainRb) mainRb.isKinematic = state;

        if (state && forceDir.HasValue)
        {
            Vector3 f = forceDir.Value.normalized * Mathf.Max(0.01f, knockBackForce);
            for (int i = 0; i < _rb.Length; i++)
            {
                var rb = _rb[i]; if (!rb || rb.isKinematic) continue;
                rb.AddForce(f, ForceMode.VelocityChange);
            }
            // drop to cheaper mode after a short settle
            StopAllCoroutines();
            StartCoroutine(RagdollSettleCo());
        }
    }

    System.Collections.IEnumerator RagdollSettleCo()
    {
        yield return new WaitForSeconds(0.2f);
        for (int i = 0; i < _rb.Length; i++)
        {
            var rb = _rb[i]; if (!rb || rb.isKinematic) continue;
            rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
            rb.interpolation = RigidbodyInterpolation.None;
        }
    }

    private System.Collections.IEnumerator DelayedBlast(Vector3 origin, float force, float radius, float upward)
    {
        yield return new WaitForFixedUpdate(); // wait for physics to register enabled RBs
        ApplyRagdollBlast(origin, force, radius, upward);
       // Debug.Log($"[BoostYeet] Delayed blast fired at {origin} force={force} radius={radius} up={upward}");
    }

    public void ApplyRagdollBlast(Vector3 origin, float force, float radius, float upward)
    {
        Transform root = ragdollRoot ? ragdollRoot.transform : transform;
        var bodies = root.GetComponentsInChildren<Rigidbody>(true);
        int affected = 0;
        foreach (var rb in bodies)
        {
            if (!rb || rb.isKinematic) continue;
            rb.AddExplosionForce(force, origin, radius, upward, ForceMode.Impulse);
            affected++;
        }
       // Debug.Log($"[BoostYeet] ExplosionForce: bodies={bodies.Length}, affected={affected}");
    }

    public void ApplyRagdollSpin(float torque)
    {
        Transform root = ragdollRoot ? ragdollRoot.transform : transform;
        var bodies = root.GetComponentsInChildren<Rigidbody>(true);
        Vector3 axis = Random.onUnitSphere;
        foreach (var rb in bodies)
        {
            if (!rb || rb.isKinematic) continue;
            rb.AddTorque(axis * torque, ForceMode.VelocityChange);
        }
    }

    void IgnorePlayerCollision()
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;

        var playerColliders = player.GetComponentsInChildren<Collider>();
        var zombieColliders = ragdollRoot.GetComponentsInChildren<Collider>();

        foreach (var pc in playerColliders)
        {
            foreach (var zc in zombieColliders)
            {
                Physics.IgnoreCollision(pc, zc, true);
            }
        }
    }
    void SnapToGround()
    {
        RaycastHit hit;
        if (Physics.Raycast(transform.position + Vector3.up, Vector3.down, out hit, 5f, LayerMask.GetMask("Ground")))
        {
            transform.position = new Vector3(transform.position.x, hit.point.y, transform.position.z);
        }
    }
    void RandomizeAppearance()
    {
        // Get all SkinnedMeshRenderers in children, including inactive
        appearances = GetComponentsInChildren<SkinnedMeshRenderer>(true);
        //Debug.Log($"Found {appearances.Length} SkinnedMeshRenderers on '{name}'");
        if (appearances.Length == 0)
        {
            Debug.LogWarning("No SkinnedMeshRenderers found!");
            return;
        }
        // Disable all appearance GameObjects
        foreach (var rend in appearances)
        {
            rend.gameObject.SetActive(false);
            // Debug.Log($"Disabled renderer GameObject: {rend.gameObject.name}");
        }
        int index = Random.Range(0, appearances.Length);
        var chosen = appearances[index];
        // Enable the chosen one
        chosen.gameObject.SetActive(true);
        //Debug.Log($"Enabled random renderer GameObject: {chosen.gameObject.name}");
    }
    private IEnumerator FeedingRoutine()
    {
        // stop weapon targeting, grabbing, etc. (you already have similar) 
        if (weaponSystem != null && weaponSystem.IsCurrentlyTargeting(this))
            weaponSystem.ClearCurrentTarget();
        isGrabbing = false; if (grabCollider) grabCollider.enabled = false;

        // turn OFF root motion for reliability during the whole sequence
        prevApplyRootMotion = anim ? anim.applyRootMotion : false;
        if (anim) anim.applyRootMotion = false;

        // ---- APPROACH (manual) ----
        while (isFeeding && feedingApproachPhase && feedTarget)
        {
            Vector3 anchor = feedTarget.position + feedTarget.TransformVector(feedOffset);
            anchor.y = planarY; // force planar target
            anchor = Grounded(anchor, out float groundY); // this will return planar anyway when forcePlanar==true
            eatGroundY = groundY;
            eatGroundY = groundY;
            if (Mathf.Abs(feedTarget.position.y - planarY) > maxAllowedCorpseGap) // e.g., 0.75f
            {
                // abort feeding; go idle (or do frustrated behavior)
                if (bloodRoutine != null) StopCoroutine(bloodRoutine);
                if (anim) { anim.SetBool("IsFeeding", false); anim.applyRootMotion = prevApplyRootMotion; }
                isFeeding = false; currentState = ZombieState.Idle;
                feedingRoutine = null;
                yield break;
            }
            // move horizontally towards anchor
            Vector3 to = anchor - transform.position; to.y = 0f;
            float dist = to.magnitude;

            if (dist > feedStopDistance)
            {
                Vector3 dir = (dist > 0.001f ? to / dist : transform.forward);
                // face and move
                FaceTarget(transform.position + dir);                        // your method
                transform.position += dir * feedApproachSpeed * Time.deltaTime;
                // stick to ground while moving
                transform.position = new Vector3(transform.position.x, eatGroundY, transform.position.z);

                // OPTIONAL: show walk anim via Speed
                if (anim)
                {
                    if (locomotionUsesSpeed) anim.SetFloat(locomotionSpeedParam, 1f);
                    else anim.SetBool(locomotionWalkBool, true);
                }
            }
            else
            {
                feedingApproachPhase = false;
            }
            yield return null;
        }
        // ---- START EATING ----
        if (anim)
        {
            if (locomotionUsesSpeed) anim.SetFloat(locomotionSpeedParam, 0f);
            else anim.SetBool(locomotionWalkBool, false);
            anim.ResetTrigger(feedStartTrigger);
            anim.SetTrigger(feedStartTrigger);   // play kneel intro once
            anim.SetBool(feedLoopBool, true);    // prepare loop
        }
        // hard pin to ground while eating
        transform.position = new Vector3(transform.position.x, eatGroundY, transform.position.z);
        // loop blood
        yield return StartCoroutine(WaitForFeedLoopState());
        if (bloodFXPrefab) bloodRoutine = StartCoroutine(BloodLoop());
        // face corpse while we play the sequence
        while (isFeeding && !feedingApproachPhase && feedTarget)
        {
            // Re-check gap during loop; if corpse moved up, abort
            if (Mathf.Abs(feedTarget.position.y - eatGroundY) > maxAllowedCorpseGap)
            {
                if (bloodRoutine != null) StopCoroutine(bloodRoutine);
                if (anim) { anim.SetBool(feedLoopBool, false); anim.applyRootMotion = prevApplyRootMotion; }
                isFeeding = false; currentState = ZombieState.Idle;
                feedingRoutine = null;
                yield break;
            }
            // ... existing look-at and ground pin ...
            yield return null;
        }

        // cleanup (if you ever cancel feeding)
        if (bloodRoutine != null) StopCoroutine(bloodRoutine);
        if (anim)
        {
            anim.SetBool("IsFeeding", false);
            anim.applyRootMotion = prevApplyRootMotion;
        }
        isFeeding = false;
        feedingRoutine = null;
    }
    IEnumerator WaitForFeedLoopState()
    {
        if (!anim) yield break;
        int loopHash = !string.IsNullOrEmpty(feedLoopStateName)
            ? Animator.StringToHash(feedLoopStateName)
            : 0;

        // safety timeout in case params are misconfigured
        float t = 0f, timeout = 2f;
        while (t < timeout)
        {
            var cur = anim.GetCurrentAnimatorStateInfo(0);
            var next = anim.GetNextAnimatorStateInfo(0);
            bool byName = loopHash != 0 && (cur.shortNameHash == loopHash || next.shortNameHash == loopHash);
            bool byTag = !string.IsNullOrEmpty(feedLoopStateTag) && (cur.IsTag(feedLoopStateTag) || next.IsTag(feedLoopStateTag));
            if (byName || byTag) break;
            t += Time.deltaTime;
            yield return null;
        }
    }
    IEnumerator BloodLoop()
    {
        while (isFeeding && !feedingApproachPhase && feedTarget)
        {
            Vector3 p = mouthOrHead ? mouthOrHead.position
                                    : transform.position + transform.forward * 0.3f + Vector3.up * 0.6f;
            var fx = Instantiate(bloodFXPrefab, p, Quaternion.identity);
            var ps = fx.GetComponentInChildren<ParticleSystem>();
            if (ps) Destroy(fx, ps.main.duration + ps.main.startLifetime.constantMax);
            else Destroy(fx, 2f);

            yield return new WaitForSeconds(Random.Range(bloodIntervalRange.x, bloodIntervalRange.y));
        }
    }
    Vector3 Grounded(Vector3 pos, out float groundY)
    {
        if (forcePlanar)
        {
            groundY = planarY;
            return new Vector3(pos.x, planarY, pos.z);
        }
        // fallback: only when you WANT raycast grounding (e.g., special arenas)
        groundY = pos.y;
        Vector3 start = pos + Vector3.up * groundProbeUp;
        if (Physics.Raycast(start, Vector3.down, out var hit, groundProbeUp + groundProbeDown, groundMask))
            groundY = hit.point.y;
        return new Vector3(pos.x, groundY, pos.z);
    }
    public void BeginFeeding(Transform corpse, Vector3 localOffset)
    {
        if (!isAlive || currentState == ZombieState.Dead) return;
        feedTarget = corpse;
        feedOffset = localOffset;
        currentState = ZombieState.Feeding;
        isFeeding = true;
        feedingApproachPhase = true;
        if (feedingRoutine != null) StopCoroutine(feedingRoutine);
        feedingRoutine = StartCoroutine(FeedingRoutine());
    }

    public void ExplodeHead()
    {
        if (headTransform == null) return;
        // Shrink the head
        headTransform.localScale = Vector3.zero;
        // Blood particles
        if (headExplosionParticles != null)
        {
            Instantiate(headExplosionParticles, headTransform.position, Quaternion.identity);
        }

        // Spawn gibs
        foreach (GameObject gib in gibPrefabs)
        {
            GameObject gibInstance = Instantiate(gib, headTransform.position, Random.rotation);
            Rigidbody gibRb = gibInstance.GetComponent<Rigidbody>();
            if (gibRb != null)
            {
                Vector3 randomDir = Random.onUnitSphere;
                gibRb.AddForce(randomDir * Random.Range(3f, 7f), ForceMode.Impulse);
            }
            Destroy(gibInstance, 5f); // Optional: auto-cleanup
        }
    }
    void OnTriggerEnter(Collider other)
    {
        if (!isAlive) return;
        if (other.CompareTag("Disqualifier"))
        {
            isDisqualified = true;          // NEW
                                            // or: MarkAsBehindPlayer();   // if you prefer your helper

            if (weaponSystem != null && weaponSystem.IsCurrentlyTargeting(this))
            {
                weaponSystem.ClearCurrentTarget();
            }
        }

        if (!other.CompareTag("Player")) return;
        var mv = other.GetComponent<Movement>();
        if (mv && mv.IsBoostActive && mv.IsInvulnerableTo(gameObject))
        {
            CancelGrab();
            // base forward, then add slight lateral + vertical spice
            Vector3 fwd = mv.transform.forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            float side = Random.Range(-0.35f, 0.35f);  // side jitter
            float up = Random.Range(0.18f, 0.32f);   // upward bias
            Vector3 dir = (fwd + right * side + Vector3.up * up).normalized;
            // stronger shove feels better now that it varies
            float shoveForce = 20f;    // your tested value
            DieByRamming(dir, shoveForce);
            // optional: give the ragdoll some spin for drama
            ApplyRagdollSpin(Random.Range(7f, 12f));
            // blast one physics tick later (you already have DelayedBlast)
            Vector3 hitOrigin = other.transform.position
                                + other.transform.forward * 0.15f
                                + Vector3.up * 0.9f;
            StartCoroutine(DelayedBlast(hitOrigin, force: 12f, radius: 3f, upward: 0.6f));

            var fxPos = other.transform.position + other.transform.forward * 0.2f + Vector3.up * 0.9f;
            
            if (mv && mv.boostHitFXPrefab) Instantiate(mv.boostHitFXPrefab, fxPos, Quaternion.identity);

            // Shake from player location so trauma is meaningful at your world scale
            ImpactFeedback.Instance?.ShakeAt(other.transform.position, 0.55f, 60f, false);
            return;
        }
    }
}
