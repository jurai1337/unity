using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

public class Movement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float forwardSpeed = 5f;
    public float laneDistance = 2.5f; // Distance between lanes
    public int numberOfLanes = 5;
    public float laneSwitchSpeed = 10f;
    public int CurrentLaneIndex => currentLane;

    [Header("Speed Multipliers")]
    public float slideSpeedMultiplier = 1.4f;
    public float overcomeSpeedMultiplier = 0.6f;
    private float speedMultiplier = 1f;
    private bool isOvercoming = false;

    [Header("Lane Blocking")]
    private HashSet<int> blockedLanes = new HashSet<int>();
    

    [Header("Boost")]
    public GameObject boostHitFXPrefab;
    public KeyCode boostKey = KeyCode.B;
    public float boostDuration = 1.75f;       // max on-time per activation
    public float boostSpeedMultiplier = 1.8f; // how fast we run during boost
    public float boostCooldown = 0.5f;        // short lockout after boost ends
    public float boostChargePerKill = 25f;    // % per kill
    public float boostMax = 100f;             // meter cap
    public float boostDrainPerSecond = 60f;   // %/sec while boosting
    public ParticleSystem boostTrailVfx;      // optional trail during boost
    [Header("Boost � Tag-based protection")]
    // Optional: extra tags you want protected during Boost (besides the components below)
    public string[] boostProtectedTags = new[] { "Zombie", "TrashBin", "Barrier", "Tire" };
    // Tag used for truly lethal hazards (you already have this)
    public string lethalTag = "Lethal";
    public float BoostCharge01 => boostMax <= 0f ? 0f : (boostMeter / boostMax);
    public bool BoostReady => !boostActive && (boostMeter >= boostMax) && (Time.time >= nextBoostAllowedAt);
    public float BoostSecondsRemaining => boostActive ? Mathf.Max(0f, boostEndTime - Time.time) : 0f;
    public float BoostTimeFrac01 => boostActive && boostDuration > 0f
                                            ? Mathf.Clamp01(BoostSecondsRemaining / boostDuration)
                                            : 0f;
    public KeyCode BoostKey => boostKey;
    // Debug toggles
    public bool debugBoostLogs = true;

    public bool IsBoostActive => boostActive;
    float boostMeter = 0f;
    bool boostActive = false;
    float boostEndTime = 0f;
    float nextBoostAllowedAt = 0f;
    Coroutine boostCo;

    [Header("Jump & Slide Settings")]
    public float jumpForce = 7f;
    public float gravity = -20f;
    private float verticalVelocity;
    private bool isSliding = false;
    private bool wasGrounded;

    [Header("Particle Effects")]
    public ParticleSystem jumpStartParticles;
    public ParticleSystem jumpLandParticles;
    public ParticleSystem slideParticles;
    public ParticleSystem hitParticles;
    public ParticleSystem stepParticles;
    public ParticleSystem weedPickup;
    public ParticleSystem moneyCollect;


    [Header("Death Settings")]
    public GameObject ragdollRoot;
    public bool isDead = false;

    [Header("References")]
    private CharacterController controller;
    private Animator animator;
    [Header("Jump Responsiveness")]
    [Tooltip("Time after losing ground in which a jump will still trigger.")]
    [SerializeField] float coyoteTime = 0.12f;

    [Tooltip("Time a pressed jump is remembered before you become grounded.")]
    [SerializeField] float jumpBufferTime = 0.15f;

    [Tooltip("Extra gravity when rising (tighter arc). 1 = off.")]
    [SerializeField] float riseGravityMultiplier = 1.0f;

    [Tooltip("Extra gravity when falling (faster fall). 1 = off.")]
    [SerializeField] float fallGravityMultiplier = 1.6f;
    public event System.Action OnBoostStarted;
    public event System.Action OnBoostEnded;
    float coyoteTimer;
    float jumpBufferTimer;
    bool jumpRequested;
    [Header("Ground Probe")]
    [SerializeField] LayerMask walkableMask; // set to Ground | Obstacles (cars) in Inspector
    [SerializeField] float groundProbeUp = 0.2f;
    [SerializeField] float groundProbeDown = 0.4f;
    [SerializeField] float extraSlopeAllowance = 5f; // degrees beyond controller.slopeLimit
    bool groundedForAnim; // our robust grounded flag

    // Internal
    private List<float> laneXPositions = new List<float>();
    private int currentLane;
    private Vector3 targetPosition; 
    public bool debugBoost = false;
    private Coroutine footstepCoroutine;
    private bool isMoving;

    void Start()
    {        
        //BlockLane(0); // blokne okraje na start
        // BlockLane(4);// pouzi unblocklane na odblokovanie
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();
        InitializeLanes();
        EndlessLevelGenerator.OnLaneWidthChanged += OnWidthChanged;
        currentLane = numberOfLanes / 2; // start at center
        targetPosition = transform.position;
        footstepCoroutine = StartCoroutine(PlayFootsteps());
    }

    void Update()
    {
        if (isDead) return;
        var gener = FindAnyObjectByType<EndlessLevelGenerator>();
        if (!gener.IsReady()) return; // skip movement until warmup done
        animator.SetBool("Airborne", !groundedForAnim);
        if (Input.GetKeyDown(KeyCode.UpArrow))
        {
            jumpRequested = true;
            jumpBufferTimer = jumpBufferTime;
        }
        else
        {
            jumpBufferTimer -= Time.deltaTime;
            if (jumpBufferTimer <= 0f) jumpRequested = false;
        }

        // Keep a short grace period after leaving ground
        if (controller.isGrounded)
        {
            coyoteTimer = coyoteTime;
        }
        else
        {
            coyoteTimer -= Time.deltaTime;
        }
        HandleInput();
        isMoving = controller.velocity.magnitude > 0.1f && groundedForAnim && !isSliding;

        Vector3 move = transform.forward * forwardSpeed * speedMultiplier;


        // Lane movement
        float targetX = laneXPositions[currentLane];
        float deltaX = Mathf.Lerp(transform.position.x, targetX, Time.deltaTime * laneSwitchSpeed);
        move.x = (deltaX - transform.position.x) / Time.deltaTime;

        // Jumping and Gravity
        // --- Jumping & Gravity (buffered + coyote) ---
        if (controller.isGrounded && !wasGrounded)
        {
            stepParticles?.Play();
        }

        // Can we jump? Either grounded now or still within coyote grace
        bool canJumpNow = (controller.isGrounded || coyoteTimer > 0f);

        if (jumpRequested && canJumpNow)
        {
            // perform jump
            verticalVelocity = jumpForce;
            animator.SetTrigger("Jump");
            jumpStartParticles?.Play();
            AudioController.Instance?.PlayJump();

            // consume buffered input & coyote
            jumpRequested = false;
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
        }
        else
        {
            // Apply gravity with a slightly heavier fall for responsiveness
            float g = gravity;
            if (verticalVelocity > 0f) g *= riseGravityMultiplier;
            else g *= fallGravityMultiplier;

            verticalVelocity += g * Time.deltaTime;

            // small stick-to-ground while grounded and not jumping
            if (controller.isGrounded && !jumpRequested && !isSliding)
                verticalVelocity = Mathf.Min(verticalVelocity, -1f);
        }

        // Slide input remains immediate when grounded
        if (controller.isGrounded && Input.GetKeyDown(KeyCode.DownArrow))
        {
            StartCoroutine(Slide());
        }


        move.y = verticalVelocity;

        controller.Move(move * Time.deltaTime);
        RaycastHit gHit;
        bool onWalkable = ProbeWalkable(out gHit);

        if (!controller.isGrounded && onWalkable && verticalVelocity <= 0f)
        {
            // Snap down to the surface so we stop "hover-sliding"
            float snap = Mathf.Max(gHit.distance - controller.skinWidth, 0f);
            if (snap > 0f) controller.Move(Vector3.down * snap);
            // Set a small downward velocity to stay stuck this frame
            verticalVelocity = Mathf.Min(verticalVelocity, -2f);
        }

        groundedForAnim = controller.isGrounded || onWalkable;


        if (!wasGrounded && groundedForAnim)
        {
            jumpLandParticles?.Play();
            AudioController.Instance?.PlayLand();
        }
        wasGrounded = groundedForAnim;
    }
    public bool IsInvulnerableTo(GameObject hazard)
    {
        if (!boostActive || !hazard) return false;

        // If it has the lethal tag, check for exceptions (our protected object types)
        if (hazard.CompareTag(lethalTag))
        {
            if (IsBoostProtectedObject(hazard))
            {
                if (debugBoostLogs) Debug.Log($"[BOOST] Ignored lethal from protected object: {hazard.name}");
                return true; // protected during Boost
            }
            // lethal but not an exception => still lethal during boost
            return false;
        }

        // If it's one of our protected object types by tag or component, ignore during Boost
        if (IsBoostProtectedObject(hazard) || IsInProtectedTagList(hazard))
        {
            if (debugBoostLogs) Debug.Log($"[BOOST] Ignored damage from: {hazard.name}");
            return true;
        }

        // Not lethal, not protected: default ignore (most misc things shouldn't kill anyway)
        return true;
    }
    bool IsInProtectedTagList(GameObject go)
    {
        if (boostProtectedTags == null) return false;
        for (int i = 0; i < boostProtectedTags.Length; i++)
            if (!string.IsNullOrEmpty(boostProtectedTags[i]) && go.CompareTag(boostProtectedTags[i]))
                return true;
        return false;
    }
    bool ShouldIgnoreLethalWhileBoost(GameObject hazard)
    {
        if (!IsBoostActive || hazard == null) return false;

        // If the lethal collider is a child (like your "lethal" box), check up the hierarchy
        if (IsBoostProtectedObject(hazard) || IsInProtectedTagList(hazard)) return true;

        var p = hazard.transform.parent;
        while (p != null)
        {
            if (IsBoostProtectedObject(p.gameObject) || IsInProtectedTagList(p.gameObject)) return true;
            p = p.parent;
        }
        return false;
    }

    
    /// <summary>Checks by component type in the collider's hierarchy.</summary>
    bool IsBoostProtectedObject(GameObject go)
    {
        // these are your actual classes in project
        if (go.GetComponentInParent<EnemyZombie>()) return true;
        if (go.GetComponentInParent<BouncyBin>()) return true;
        if (go.GetComponent<BreakableBarrier>()) return true;
        if (go.GetComponent<BouncingObstacle>()) return true;
        //if (go.GetComponentInParent<BoostProtected>()) return true; // optional marker (see below)
                                                                    // the tire
        return false;
    }
    void OnEnable() { EnemyZombie.OnAnyZombieKilled += OnZombieKilled; }
    void OnDisable() 
    { 
        EnemyZombie.OnAnyZombieKilled -= OnZombieKilled;
        EndlessLevelGenerator.OnLaneWidthChanged -= OnWidthChanged;

    }
    void OnZombieKilled(EnemyZombie z)
    {
        if (isDead) return;
        boostMeter = Mathf.Min(boostMax, boostMeter + boostChargePerKill);
        if (debugBoostLogs)
            Debug.Log($"[BOOST] +{boostChargePerKill:0} charge  {boostMeter:0}/{boostMax:0} ({BoostPercent01() * 100f:0}%)");
    }
    void TryActivateBoost()
    {
        if (boostActive) return;
        if (Time.time < nextBoostAllowedAt)
        {
            if (debugBoostLogs) Debug.Log($"[BOOST] On cooldown {Mathf.CeilToInt(nextBoostAllowedAt - Time.time)}s");
            return;
        }

        float need = boostMax;                       // you currently require full charge
        if (boostMeter < need)
        {
            if (debugBoostLogs) Debug.Log($"[BOOST] Need {need:0} charge, have {boostMeter:0} ({(boostMeter / boostMax * 100f):0}% )");
            return;
        }

        if (debugBoostLogs) Debug.Log($"[BOOST] ACTIVATED (duration {boostDuration:0.00}s, speed x{boostSpeedMultiplier:0.00})");
        if (boostCo != null) StopCoroutine(boostCo);
        boostCo = StartCoroutine(BoostRoutine());
    }
    void OnWidthChanged(float w)
    {
        laneDistance = w;
        InitializeLanes();                 // rebuild laneXPositions
        currentLane = Mathf.Clamp(currentLane, 0, laneXPositions.Count - 1);
        UpdateTargetPosition();            // keep target in-lane
    }

    IEnumerator BoostRoutine()
    {
        boostActive = true;
        OnBoostStarted?.Invoke();

        debugBoost = true;

        float prevSpeedMult = speedMultiplier;
        speedMultiplier = prevSpeedMult * boostSpeedMultiplier;

        boostEndTime = Time.time + boostDuration;

        // --- VFX: force-follow and restart cleanly ---
        if (boostTrailVfx)
        {
            // ensure it's parented to the player *now*
            if (boostTrailVfx.transform.parent != transform)
                boostTrailVfx.transform.SetParent(transform, worldPositionStays: false);

            // reset position/orientation if needed, then restart
            boostTrailVfx.transform.localPosition = Vector3.zero; // or your desired offset
            boostTrailVfx.transform.localRotation = Quaternion.identity;

            var main = boostTrailVfx.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            boostTrailVfx.Clear(true);
            boostTrailVfx.Play(true);
        }
        // ---------------------------------------------

        ImpactFeedback.Instance?.PlayerHitObstacle(0.3f);

        while (boostActive)
        {
            float drain = boostDrainPerSecond * Time.deltaTime;
            boostMeter = Mathf.Max(0f, boostMeter - drain);

            if (boostMeter <= 0f || Time.time >= boostEndTime)
                break;

            yield return null;
        }

        boostActive = false;
        OnBoostEnded?.Invoke();

        debugBoost = false;
        speedMultiplier = prevSpeedMult;

        // stop & clear so it doesn't linger at the end point
        if (boostTrailVfx)
            boostTrailVfx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        

        nextBoostAllowedAt = Time.time + boostCooldown;
    }
    public bool IsSliding => isSliding;

    public bool IsBoosted()
    {
        return boostActive; // replaces the old toggle semantics
    }

    // Optional: expose meter % for UI
    public float BoostPercent01() => boostMax <= 0f ? 0f : (boostMeter / boostMax);

    public void BlockLane(int laneIndex)
    {
        if (!blockedLanes.Contains(laneIndex))
            blockedLanes.Add(laneIndex);
    }

    public void UnblockLane(int laneIndex)
    {
        blockedLanes.Remove(laneIndex);
    }
    bool ProbeWalkable(out RaycastHit hit)
    {
        // Start just above feet, cast down a short distance
        Vector3 start = transform.position + Vector3.up * (controller.radius + groundProbeUp);
        float dist = controller.skinWidth + groundProbeDown;

        if (Physics.SphereCast(start, controller.radius * 0.9f, Vector3.down, out hit, dist, walkableMask, QueryTriggerInteraction.Ignore))
        {
            float slope = Vector3.Angle(hit.normal, Vector3.up);
            return slope <= (controller.slopeLimit + extraSlopeAllowance);
        }
        hit = default;
        return false;
    }

    public bool IsLaneBlocked(int laneIndex)
    {
        return blockedLanes.Contains(laneIndex);
    }
    void HandleInput()
    {
        if (isSliding || !groundedForAnim) return;

        if (Input.GetKeyDown(KeyCode.RightArrow) && currentLane < laneXPositions.Count - 1)
        {
            int targetLane = currentLane + 1;
            if (CanSwitchToLane(targetLane))
            {
                currentLane = targetLane;
                UpdateTargetPosition();
            }
        }
        else if (Input.GetKeyDown(KeyCode.LeftArrow) && currentLane > 0)
        {
            int targetLane = currentLane - 1;
            if (CanSwitchToLane(targetLane))
            {
                currentLane = targetLane;
                UpdateTargetPosition();
            }
        }

        // Toggle boost on key press
        if (Input.GetKeyDown(boostKey))
            TryActivateBoost();
    }
   
    void UpdateTargetPosition()
    {
        targetPosition = new Vector3(laneXPositions[currentLane], transform.position.y, transform.position.z);
        
    }

    void InitializeLanes()
    {
        laneXPositions.Clear();
        int half = numberOfLanes / 2;
        for (int i = 0; i < numberOfLanes; i++)
        {
            laneXPositions.Add((i - half) * laneDistance);
        }
    }
    IEnumerator PlayFootsteps()
    {
        while (true)
        {
            if (isMoving && !isDead)
            {
                AudioController.Instance?.PlayFootstep();
            }

            yield return new WaitForSeconds(0.45f); // Adjust to match running rhythm
        }
    }

    IEnumerator Slide()
    {
        if (isSliding) yield break;

        isSliding = true;
        speedMultiplier = slideSpeedMultiplier;

        animator.SetTrigger("Slide");
        slideParticles?.Play();
        AudioController.Instance?.PlaySlide();

        controller.height = 1f;
        controller.stepOffset = 0f;
        controller.center = new Vector3(0, 0.5f, 0);

        yield return new WaitForSeconds(1f); // match slide anim

        controller.height = 2f;
        controller.stepOffset = 0.5f;
        controller.center = new Vector3(0, 1f, 0);
        speedMultiplier = 1f;
        isSliding = false;
    }
    IEnumerator OvercomeObstacle(bool doSlide)
    {
        if (isSliding) yield break;
        IsOvercoming = true;
        try
        {
            isSliding = true;
            animator.SetTrigger("Overcome");
            isOvercoming = true;

            speedMultiplier = overcomeSpeedMultiplier;

            // Optional: prevent lane switching/movement here
            yield return new WaitForSeconds(0.6f);
            speedMultiplier = 1f;
            isOvercoming = false;

            if (doSlide)
            {
                // Continue directly into slide
                animator.SetTrigger("Slide");
                slideParticles?.Play();
                AudioController.Instance?.PlaySlide();

                controller.height = 1f;
                controller.center = new Vector3(0, 0.5f, 0);
                controller.stepOffset = 0f;

                yield return new WaitForSeconds(1f);
                controller.height = 2f;
                controller.center = new Vector3(0, 1f, 0);
                controller.stepOffset = 0.5f;
            }

            // Done
            isSliding = false;
        }
        finally
        {
            IsOvercoming = false;
        }

        
    }
    public bool IsOvercoming { get; private set; }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (isDead) return;

        if (hit.collider.CompareTag(lethalTag))
        {
            LethalObstacle lethal = hit.collider.GetComponent<LethalObstacle>();
            if (lethal != null)
            {
                float playerY = transform.position.y;
                float obstacleY = hit.collider.bounds.center.y;

                if (playerY > lethal.overcomeThresholdY)
                {
                    StartCoroutine(OvercomeObstacle(lethal.continueWithSlide));
                    return;
                }
            }

            //  NEW: if we are boosting and this lethal belongs to a protected object,
            // do the object-specific �ram� behavior here and don't die.
            if (ShouldIgnoreLethalWhileBoost(hit.gameObject))
            {
                var root = hit.collider.attachedRigidbody
                           ? hit.collider.attachedRigidbody.transform.root
                           : hit.collider.transform.root;

                // Barrier: smash
                var barrier = root.GetComponentInChildren<BreakableBarrier>();
                if (barrier)
                {
                    barrier.Die();

                    // FX + shake from player
                    if (boostHitFXPrefab) Instantiate(boostHitFXPrefab, hit.point, Quaternion.identity);
                    ImpactFeedback.Instance?.ShakeAt(transform.position, 0.55f, 60f, false);

                    if (debugBoostLogs) Debug.Log("[BOOST] Broke barrier");
                    return;
                }

                // Bin: kick AWAY from player (downtrack)
                var bin = hit.collider.GetComponentInParent<BouncyBin>();
                if (bin)
                {
                    bin.ActivateFromBoost(transform, lethalMute: 0.9f);

                    // FX + shake from player
                    if (boostHitFXPrefab) Instantiate(boostHitFXPrefab, hit.point, Quaternion.identity);
                    ImpactFeedback.Instance?.ShakeAt(transform.position, 0.45f, 50f, false);
                    if (debugBoostLogs) Debug.Log("[BOOST] Kicked bin");
                    return;
                }

                // Tire: optional small shake only
                var tire = root.GetComponentInChildren<BouncingObstacle>();
                if (tire)
                {
                    ImpactFeedback.Instance?.ShakeAt(transform.position, 0.40f, 45f, false);
                    return;
                }

                if (debugBoostLogs) Debug.Log("[BOOST] Ignored lethal on protected object");
                return;
            }


            // Not protected or not boosting  normal death
            GetComponent<PlayerHealth>()?.TakeDamage(9999);
            return;
        }
        else if (hit.collider.CompareTag("Obstacle"))
        {
            // (optional) obstacle graze logic�
        }
    }

    public void Die()
    {
        if (FindFirstObjectByType<DebugManager>()?.IsGodMode() == true || isDead)
            return;

        if (footstepCoroutine != null)
        {
            StopCoroutine(footstepCoroutine);
            footstepCoroutine = null;
        }

        isDead = true;

        // Disable animation and control
        animator.enabled = false;
        controller.enabled = false;

        // Move ragdoll root to current position

        var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
        float pelvisHeight = hips.position.y - transform.position.y;
        float skin = 0.03f; // small clearance

        ragdollRoot.transform.SetPositionAndRotation(
            new Vector3(transform.position.x, transform.position.y + pelvisHeight + skin, transform.position.z),
            transform.rotation
        );

        var ragdoll = GetComponent<RagdollEnabler>();

        // FIRST activate ragdoll (makes rigidbodies non-kinematic)
        ragdoll.ActivateRagdoll();

        // THEN apply force (now it will have effect)
        Vector3 hitOrigin = transform.position - transform.forward * 1.2f + Vector3.up * 0.5f;
        ragdoll.ApplyExplosionForce(hitOrigin, forceAmount: 12f, upwardBoost: 4f, backBoost: 4f);
        ImpactFeedback.Instance?.PlayerHitObstacle(0.55f);
        hitParticles?.Play();

        StartCoroutine(WaitUntilRagdollSettles(ragdollRoot.transform));
        Invoke(nameof(ShowGameOver), 2.5f);
    }

    IEnumerator WaitUntilRagdollSettles(Transform ragdollRoot)
    {
        Rigidbody[] rbs = ragdollRoot.GetComponentsInChildren<Rigidbody>();
        float stillTime = 0f;

        while (stillTime < 0.6f) // needs to be still for 0.6s
        {
            bool allSlow = true;
            foreach (var rb in rbs)
            {
                if (rb.linearVelocity.magnitude > 0.2f)
                {
                    allSlow = false;
                    break;
                }
            }

            if (allSlow)
                stillTime += Time.deltaTime;
            else
                stillTime = 0f;

            yield return null;
        }

        // Start zombie swarm after settled
        PlayerDeathEvents.Raise(ragdollRoot, ragdollRoot.position);
    }

    bool CanSwitchToLane(int targetLane)
    {
        // Clamp range to be safe
        if (targetLane < 0 || targetLane >= laneXPositions.Count)
            return false;

        // Check if target lane is directly or indirectly blocked
        int direction = targetLane - currentLane;
        int step = direction > 0 ? 1 : -1;

        for (int i = currentLane + step; i != targetLane + step; i += step)
        {
            if (IsLaneBlocked(i))
            {
                //Debug.Log($"Cannot switch: Lane {i} is blocked.");
                return false;
            }
        }

        // Raycast to detect physical obstacles (existing check)
        Vector3 side = Vector3.right * direction;
        Vector3 origin = transform.position + Vector3.up * 0.5f + transform.forward * 1f;
        float rayDistance = Mathf.Abs(direction) * laneDistance;

        if (Physics.Raycast(origin, side.normalized, out RaycastHit hit, rayDistance))
        {
            if (hit.collider.CompareTag("Obstacle") || hit.collider.CompareTag("Lethal"))
            {
                //Debug.Log($"Blocked: Obstacle in lane {targetLane}");
                return false;
            }
        }

        return true;
    }

    private void OnDrawGizmos()
    {
        if (!Application.isPlaying) return;

        Gizmos.color = Color.green;
        Vector3 playerFeet = transform.position;
        Gizmos.DrawSphere(playerFeet, 0.1f);

#if UNITY_EDITOR
        Handles.Label(playerFeet + Vector3.up * 0.3f, $"Feet Y: {playerFeet.y:F2}");
#endif
    }

    void ShowGameOver()
    {
        Debug.Log("Show game over UI here.");
    }
}
