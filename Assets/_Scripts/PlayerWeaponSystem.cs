using System.Collections;
using UnityEngine;
using System.Collections.Generic;

public class PlayerWeaponSystem : MonoBehaviour
{
    public enum FireMode { AutoFire, HoldFire }
    public FireMode currentFireMode = FireMode.AutoFire;
    [Header("Targeting")]
    public float retargetCooldown = 0.20f;   // seconds before we allow switching target
    public float stickinessBoost = 1.25f;    // score multiplier for current locked zombie
    public float maxAimAngleDeg = 6f;        // muzzle-to-target angle allowed to fire
    public int settleFramesRequired = 2;     // consecutive aligned frames before firing
    public float forwardBiasMinDot = 0.2f;   // low bound for forwardness normalization [0..1]
                                             // Manual target cycling
    [SerializeField] KeyCode cycleKey = KeyCode.Tab;
    [SerializeField] bool reverseWithShift = true;
    List<EnemyZombie> _candidates = new();
    int _selectedIdx = -1;
    private float _nextRetargetAt = 0f;
    private int _alignedFrames = 0;
    private EnemyZombie _lastLocked = null;
    [System.Serializable]
    public class WeaponInstance
    {
        public string weaponId;
        public GameObject gameObject;
        public Transform firePoint;
        public Transform muzzleFlashPoint;
        public WeaponData data;
        public Transform shellPoint;
        [HideInInspector] public int currentAmmoInMag;
        [HideInInspector] public int totalAmmo;
    }

    public List<WeaponInstance> allWeapons = new();
    private WeaponInstance currentWeapon;
    private int currentWeaponIndex = -1;
    public bool hasWeapon = true;
    private bool isReloading = false;
    private bool isWaitingForAimAlignment = false;
    [SerializeField] private WeaponAudioController audioController;
    public Animator weaponAnimator;
    public PlayerLaneTracker laneTracker;
    public Transform ikTargetTransform;
    // ---- Draw/Holster/Throw setup ----
    [Header("Weapon Poses (fallback without clips)")]
    public Transform holsterPoseTarget;  // empty Transform near right hip
    public Transform drawPoseTarget;     // empty Transform near aim start (in front of chest)
    public Transform throwPoseTarget;    // empty Transform slightly forward/right
    [Header("Throw Visual Origin")]
    [Tooltip("Where to spawn a throw prop when discarding from inventory (not equipped). E.g., a right-hand bone or a dummy near the chest.")]
    public Transform throwOrigin; // assign in inspector (right hand or chest)
    [Tooltip("Seconds to blend IK target for draw/holster/throw fallback.")]
    public float poseBlendTime = 0.25f;

    [Tooltip("Thrown weapon prop to spawn when disposing (can be a simple mesh with Rigidbody).")]
    public GameObject thrownWeaponPropPrefab;

    [Tooltip("Impulse for thrown prop.")]
    public float throwImpulse = 6f;

    // cache for a running pose coroutine
    private Coroutine poseRoutine;
    private Movement movement;

    public AimIK aimIKController;
    //public Transform upperBodyBone;
    // public float rotationSpeed = 10f;
    [SerializeField] private bool allowWeaponSwitchInDebug = false;
    public int maxInventorySize = 4;
    private float shootTimer;
    private int currentAmmoInMag;
    private int totalAmmo;
    //public Transform ikTarget;
    private Transform currentTarget;
    public WeaponSlotPanelController slotPanel;
    public EnemyZombie currentZombieTarget;
    private float aimResetTimer = 0f;
    private float aimDuration = 0.1f;
    bool isAlive = true;
    bool IsReadyForTargeting =>
    currentWeapon != null &&
    currentWeapon.data != null &&
    laneTracker != null;
    
    void OnEnable() => PlayerDeathEvents.OnPlayerDied += OnPlayerDied;
    void OnDisable() => PlayerDeathEvents.OnPlayerDied -= OnPlayerDied;
    bool IsTargetValid(Transform target, Transform player, float maxAngle = 60f, float maxDistance = 15f)
    {
        Vector3 toTarget = target.position - player.position;
        Vector3 playerForward = player.forward; // or weapon barrel's forward if available
        float angle = Vector3.Angle(playerForward, toTarget);
        //Debug.Log("angle je " + angle);

        float distance = toTarget.magnitude;

        return angle < maxAngle && distance < maxDistance;
    }
    private Dictionary<int, List<string>> laneZonePriority = new()
    {
        { 0, new() { "LeftEdge", "LeftSide", "Left" } },
        { 1, new() { "Left", "LeftEdge", "Center" } },
        { 2, new() { "Center", "Left", "Right" } },
        { 3, new() { "Right", "RightEdge", "Center" } },
        { 4, new() { "RightEdge", "RightSide", "Right" } },
    };
    private void Awake()
    {
        //audioController = GetComponent<WeaponAudioController>();
        
    }
    void Start()
    {
        foreach (var weapon in allWeapons)
        {
            if (weapon.gameObject != null)
                weapon.gameObject.SetActive(false);
        }
        ForceVisualResync();
        movement = GetComponentInParent<Movement>();
        if (movement != null)
        {
            movement.OnBoostStarted += HandleBoostStart;
            movement.OnBoostEnded += HandleBoostEnd;
        }
    }
    void Update()
    {
        if (!isAlive) return;

        // manual cycling still allowed only when not boosting
        if (Input.GetKeyDown(cycleKey))
        {
            if (!IsReadyForTargeting) return;
            if (IsBoosting()) return; // block cycling during boost

            int dir = (reverseWithShift && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))) ? -1 : 1;
            CycleTarget(dir);
        }

        HandleWeaponSwitchInput();

        // If we are boosting, do not target, do not aim, do not shoot
        if (IsBoosting())
        {
            if (currentZombieTarget != null) ClearCurrentTarget();
            return;
        }

        if (!hasWeapon || currentFireMode == FireMode.HoldFire || currentWeapon == null) return;

        shootTimer += Time.deltaTime;

        if (!IsCurrentZombieStillValid())
        {
            ClearCurrentTarget();
            _nextRetargetAt = 0f;
        }

        if (currentAmmoInMag <= 0 && totalAmmo > 0 && !isReloading)
        {
            // audio for empty mag if you want
        }

        if (shootTimer >= currentWeapon.data.shootInterval && currentAmmoInMag > 0)
        {
            if (currentWeapon != null && currentZombieTarget != null && IsCurrentZombieStillValid())
            {
                ikTargetTransform.position = currentTarget.position;

                if (IsAlignedNow())
                {
                    if (!IsAhead(currentZombieTarget.transform, forwardBiasMinDot))
                    {
                        ClearCurrentTarget();
                        return;
                    }
                    Shoot(currentZombieTarget);
                    shootTimer = 0f;
                }
            }
            else
            {
                ClearCurrentTarget();
                SelectNewTarget();
            }
        }
    }


    void LateUpdate()
    {
        if (IsBoosting()) return;
        if (currentTarget != null)
        {
            aimResetTimer -= Time.deltaTime;

            if (!IsCurrentZombieStillValid())
            {
                ClearCurrentTarget();
                _nextRetargetAt = 0f;
                return;
            }

            if (ikTargetTransform != null)
            {
                //ikTargetTransform.position = currentTarget.position;
                UpdateIKTarget(currentTarget.position);
            }

            if (currentTarget != null && currentWeapon != null)
            {
                // Aim gun forward
                Vector3 directionToTarget = currentTarget.position - currentWeapon.firePoint.position;
                currentWeapon.firePoint.rotation = Quaternion.LookRotation(directionToTarget);
            }

            if (aimResetTimer <= 0f)
            {
                //  Debug.Log("Lost target: fired and aim duration expired.");
                //ClearCurrentTarget();
            }
        }
    }
    public void ResetOnRespawn()
    {
        isAlive = true;
        currentFireMode = FireMode.AutoFire; // or HoldFire, your default

    }
    void OnPlayerDied(Transform player, Vector3 point)
    {
        // Single-player: any death event means *this* player died.
        isAlive = false;

        // Kill autofire and aiming immediately
        currentFireMode = FireMode.HoldFire;
        ClearCurrentTarget();
        isReloading = false;
        isWaitingForAimAlignment = false;
        shootTimer = 0f;

        // Stop any timers you might start elsewhere
        CancelInvoke();

        // Optional: visually hide the equipped weapon
        //if (currentWeapon) currentWeapon.gameObject.SetActive(false);

        // Optional: silence sounds
        // audioController?.StopAll();
    }


    public void EquipWeaponById(string weaponId)
    {
        for (int i = 0; i < allWeapons.Count; i++)
        {
            if (allWeapons[i].weaponId == weaponId)
            {
                //Debug.Log($"[WeaponSystem] Equipping {weaponId} at index {i}");
                EquipWeapon(i);
                return;
            }
        }

        // Debug.LogWarning($"[WeaponSystem] Weapon ID '{weaponId}' not found in allWeapons list!");
    }


    public bool IsCurrentlyTargeting(EnemyZombie zombie)
    {
        return currentZombieTarget == zombie;
    }
    public void ClearCurrentTarget()
    {
        currentTarget = null;
        currentZombieTarget = null;
        aimIKController.currentTarget = null;
        TargetIndicatorManager.Instance?.Hide();
        _selectedIdx = -1;
    }
    void SelectNewTarget()
    {
        if (Time.time < _nextRetargetAt) return;

        var zombies = EnemyZombie.AllZombies;
        var valid = new List<EnemyZombie>();

        foreach (var z in zombies)
        {
            if (!z || !z.isAlive || z.currentZone == null) continue;
            if (!z.currentZone.shootableFromLanes.Contains(laneTracker.currentLane)) continue;
            if (z.transform.position.z < transform.position.z + 0.5f) continue; // only ahead
            if (currentWeapon == null) continue;
            if (Vector3.Distance(transform.position, z.transform.position) > currentWeapon.data.range) continue;

            valid.Add(z);
        }

        if (!laneZonePriority.TryGetValue(laneTracker.currentLane, out var zonePriority))
            return;

        EnemyZombie best = null;
        float bestScore = 0f;

        foreach (var zoneName in zonePriority)
        {
            foreach (var z in valid)
            {
                if (z.currentZone.zoneId != zoneName) continue;

                float dist = Vector3.Distance(transform.position, z.transform.position);
                float distScore = 1f / Mathf.Max(0.001f, dist); // closer is better

                Vector3 to = (z.transform.position - transform.position).normalized;
                float forward = Mathf.Clamp01(Mathf.InverseLerp(forwardBiasMinDot, 1f, Vector3.Dot(transform.forward, to)));

                float score = distScore * 0.6f + forward * 0.4f;
                if (_lastLocked == z) score *= stickinessBoost; // hysteresis

                if (score > bestScore) { bestScore = score; best = z; }
            }
            // if we already found a strong candidate in a higher-priority zone, keep it
        }

        if (best != null)
        {
            if (currentZombieTarget != best)
            {
                _nextRetargetAt = Time.time + retargetCooldown;
                _lastLocked = best;
            }

            currentZombieTarget = best;

            var hitPoint = best.GetRandomHitPoint(); // you already have this API
            if (hitPoint != null)
            {
                currentTarget = hitPoint.point;
                aimResetTimer = aimDuration;

                // face target for arm IK (you already do this elsewhere)
                ikTargetTransform.rotation = Quaternion.LookRotation(currentTarget.position - transform.position);
                aimIKController.currentTarget = ikTargetTransform;
            }
        }
        else
        {
            ClearCurrentTarget();
        }
    }
    bool IsAlignedNow()
    {
        if (currentTarget == null || currentWeapon == null) return false;

        // 1) IK layer blended enough?
        bool ikReady = aimIKController != null && aimIKController.IsAimingReady();

        // 2) Muzzle facing target within angle?
        Vector3 from = currentWeapon.firePoint.position;
        Vector3 dir = (currentTarget.position - from).normalized;
        float ang = Vector3.Angle(currentWeapon.firePoint.forward, dir);

        bool aligned = ikReady && ang <= maxAimAngleDeg;

        _alignedFrames = aligned ? Mathf.Min(settleFramesRequired, _alignedFrames + 1) : 0;
        return _alignedFrames >= settleFramesRequired;
    }

    private WeaponIcon GetActiveWeaponIcon()
    {
        var controller = FindObjectOfType<WeaponSlotPanelController>();
        if (controller == null) return null;

        WeaponSlot slot0 = controller.GetSlot(0); // make sure you have GetSlot() in your controller
        if (slot0 != null && slot0.transform.childCount > 0)
        {
            return slot0.transform.GetChild(0).GetComponent<WeaponIcon>();
        }

        return null;
    }

    bool IsAhead(Transform t, float minDot = 0.1f)
    {
        Vector3 to = t.position - transform.position;
        if (to.sqrMagnitude < 0.0001f) return false;
        to.y = 0f;
        return Vector3.Dot(transform.forward, to.normalized) > minDot;
    }
    System.Collections.IEnumerator ReturnFx(GameObject go, float t)
    {
        yield return new WaitForSeconds(t);
        PoolingBridge.Despawn(go);
    }
    void Shoot(EnemyZombie enemy)
    {
        if (!isAlive) return;
        //  Find the active weapon icon (slot 0)
        WeaponIcon activeIcon = GetActiveWeaponIcon();
        if (activeIcon == null)
        {
            Debug.LogWarning("No active weapon icon found in slot 0.");
            return;
        }
        if (IsBoosting())
        {
            // block fire entirely
            return;
        }
        //  Make sure the weapon has ammo
        if (activeIcon.currentAmmo <= 0)
        {
            //Debug.Log("Out of ammo!");
            return;
        }
        
        //  Check if reloading or missing parts
        if (isReloading) return;
        if (!currentWeapon.firePoint || !currentWeapon.muzzleFlashPoint) return;

        //  Aim at zombie
        var hitPoint = enemy.GetRandomHitPoint();
        if (hitPoint == null) return;

        currentZombieTarget = enemy;
        aimResetTimer = aimDuration;

        ikTargetTransform.rotation = Quaternion.LookRotation(currentTarget.position - transform.position);
        aimIKController.currentTarget = ikTargetTransform;

        //  Animation
        var anim = currentWeapon.gameObject.GetComponent<Animator>();
        if (anim != null) anim.SetTrigger("Shoot");
        //  Spawn projectile


        if (currentWeapon.data.projectileMode == ProjectileMode.Hitscan)
        {
            var pf = currentWeapon.data.bulletPrefab;
            if (pf == null)
            {
                Debug.LogError("Shoot: bullet prefab is null.");
            }
            if (pf.scene.IsValid())
            {
                var po2 = pf.GetComponent<PooledObject2>();
                if (po2 && po2.prefabSource) pf = po2.prefabSource;
                else
                {
                    Debug.LogError("Shoot: bulletPrefab is a scene instance. Assign a prefab asset.");
                    return;
                }
            }
            var proj = PoolingBridge.Spawn(pf, null, currentWeapon.firePoint.position, currentWeapon.firePoint.rotation);
            
            proj.GetComponent<Projectile>()?.SetTarget(hitPoint.point, enemy, hitPoint, 1,
                                                       currentWeapon.data.weaponDamage,
                                                       currentWeapon.data.bulletForce,
                                                       currentWeapon.data.weaponName);
            
            //  Audio & FX
            audioController.PlayFireSound();
            ImpactFeedback.Instance?.GunKick(currentWeapon.data.cameraKick); // we can add TUNABLE cameraKick in WeaponData
            // MUZZLE FLASH (world-space, auto-destroy)
            if (currentWeapon.data.muzzleFlashPrefab)
            {
                var fx = PoolingBridge.Spawn(currentWeapon.data.muzzleFlashPrefab,
                                             null,
                                             currentWeapon.muzzleFlashPoint.position,
                                             currentWeapon.muzzleFlashPoint.rotation, currentWeapon.muzzleFlashPoint);
                // auto-return
                var ps = fx.GetComponent<ParticleSystem>();
                float t = ps ? ps.main.duration + ps.main.startLifetime.constantMax : 1f;
                StartCoroutine(ReturnFx(fx, t));
            }


        }
        else if(currentWeapon.data.projectileMode == ProjectileMode.Ballistic)
        {
            Vector3 dir;
            bool solved = BallisticSolver.TrySolveLow(currentWeapon.firePoint.position,
                                                      enemy.transform.position,
                                                      currentWeapon.data.grenadeMuzzleVelocity,
                                                      currentWeapon.data.grenadeGravity,
                                                      out dir);
            if (!solved)
            {
                Vector3 fallbackDir = (enemy.transform.position - currentWeapon.firePoint.position).normalized;
                dir = Vector3.Slerp(fallbackDir, Vector3.up, 0.08f);
            }

            // Spawn projectile (pool if assigned on data)
            GameObject go = PoolingBridge.Spawn(
                  currentWeapon.data.grenadeProjectilePrefab,
                  currentWeapon.data.grenadeProjectilePool, // may be null; bridge handles it
                  currentWeapon.firePoint.position,
                  Quaternion.LookRotation(dir)
                     );

            // ensure it has some pooled object component to make Despawn cheap later
            if (!go.GetComponent<PooledObject2>() && !go.GetComponent<PooledObject>())
                go.AddComponent<PooledObject2>();

            var grenade = go.GetComponent<GrenadeProjectile>();
            if (grenade != null)
            {
                grenade.Init(
                    origin: currentWeapon.firePoint.position,
                    velocity: dir * currentWeapon.data.grenadeMuzzleVelocity,
                    gravity: currentWeapon.data.grenadeGravity,
                    fuseSeconds: currentWeapon.data.grenadeFuseSeconds,
                    hitMask: currentWeapon.data.hitMask, // reuse your bullet mask if you have one
                    blastRadius: currentWeapon.data.grenadeBlastRadius,
                    maxDamage: currentWeapon.data.grenadeMaxDamage,
                    minDamage: currentWeapon.data.grenadeMinDamage,
                    falloff: currentWeapon.data.grenadeFalloff,
                    explosionPrefab: currentWeapon.data.explosionVfxPrefab,
                    vfxPool: currentWeapon.data.explosionVfxPool
                );
            }

            // optional muzzle puff for launcher
            if (currentWeapon.data.muzzleFlashPrefab)
            {
                var fx = PoolingBridge.Spawn(currentWeapon.data.muzzleFlashPrefab,
                                             null,
                                             currentWeapon.muzzleFlashPoint.position,
                                             currentWeapon.muzzleFlashPoint.rotation, currentWeapon.muzzleFlashPoint);
                // auto-return
                var ps = fx.GetComponent<ParticleSystem>();
                float t = ps ? ps.main.duration + ps.main.startLifetime.constantMax : 1f;
                StartCoroutine(ReturnFx(fx, t));
            }
            //  audioController.PlayFireSound();
        }

        // SHELL EJECTION (world-space, auto-destroy)
        if (currentWeapon.data.shellPrefab)
        {
            var shell = PoolingBridge.Spawn(currentWeapon.data.shellPrefab,
                                            null,
                                            currentWeapon.shellPoint.position,
                                            currentWeapon.shellPoint.rotation);
            var rb = shell.GetComponent<Rigidbody>();
            if (rb)
            {
                rb.AddForce(currentWeapon.shellPoint.right * 1.5f, ForceMode.VelocityChange);
                rb.AddTorque(Random.onUnitSphere * 2f, ForceMode.VelocityChange);
            }
            StartCoroutine(ReturnFx(shell, 2f));
        }

        //  Reduce ammo from the icon directly
        activeIcon.UseAmmo(1);

        if (activeIcon.IsEmpty())
        {
            // Throw the current weapon away (visual)
            DisposeCurrentWeaponWithThrow();

            var slotController = FindAnyObjectByType<WeaponSlotPanelController>();
            if (slotController != null)
            {
                slotController.RemoveWeaponIcon(activeIcon);
                WeaponIcon nextIcon = slotController.GetIconInSlot(0);
                if (nextIcon != null)
                    EquipWeaponById(nextIcon.GetActiveWeaponId());
                else
                    UnequipWeapon();
            }
        }
    }

    void UpdateIKTarget(Vector3 position)
    {
        ikTargetTransform.position = position;
        ikTargetTransform.rotation = Quaternion.LookRotation(position - transform.position);
        aimIKController.currentTarget = ikTargetTransform;
    }
    IEnumerator BlendIKTo(Transform target, float time)
    {
        if (target == null || ikTargetTransform == null) yield break;

        Vector3 startPos = ikTargetTransform.position;
        Quaternion startRot = ikTargetTransform.rotation;
        Vector3 endPos = target.position;
        Quaternion endRot = target.rotation;

        float t = 0f;
        while (t < time)
        {
            float k = t / time;
            ikTargetTransform.position = Vector3.Lerp(startPos, endPos, k);
            ikTargetTransform.rotation = Quaternion.Slerp(startRot, endRot, k);
            t += Time.deltaTime;
            yield return null;
        }
        ikTargetTransform.position = endPos;
        ikTargetTransform.rotation = endRot;
    }

    void ShowHeldWeapon(bool show)
    {
        if (currentWeapon != null)
            currentWeapon.gameObject.SetActive(show);
    }


    void HandleWeaponSwitchInput()
    {
        if (!allowWeaponSwitchInDebug) return;
        if (Input.GetKeyDown(KeyCode.F))
            ToggleFireMode();

        for (int i = 0; i < allWeapons.Count && i < 9; i++)
        {
            if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)))
            {
                EquipWeapon(i);
                break;
            }
        }
    }

    public void SetFireMode(FireMode mode)
    {
        currentFireMode = mode;

        // Stop any current pose blend
        if (poseRoutine != null) StopCoroutine(poseRoutine);

        if (currentFireMode == FireMode.AutoFire)
        {
            // SHOW weapon + quick draw pose (fallback). Real clip hook below.
            ShowHeldWeapon(true);

            // TODO anim: weaponAnimator?.SetTrigger("Draw");
            // Fallback procedural pose:
            if (drawPoseTarget != null)
                poseRoutine = StartCoroutine(BlendIKTo(drawPoseTarget, poseBlendTime));
        }
        else
        {
            // QUICK holster: move IK then hide weapon at end (fallback)
            // TODO anim: weaponAnimator?.SetTrigger("Holster");
            if (holsterPoseTarget != null)
                poseRoutine = StartCoroutine(HolsterThenHide());
            else
                ShowHeldWeapon(false);
        }
    }
    IEnumerator HolsterThenHide()
    {
        yield return BlendIKTo(holsterPoseTarget, poseBlendTime);
        ShowHeldWeapon(false);
    }
    public void DisposeCurrentWeaponWithThrow()
    {
        if (currentWeapon == null) return;

        // Cache the weapon we are disposing so later equip doesn’t get hidden
        var weaponToDispose = currentWeapon;
        if (poseRoutine != null) StopCoroutine(poseRoutine);

        // TODO anim: weaponAnimator?.SetTrigger("Throw");
        StartCoroutine(DoThrowAndHide(weaponToDispose));
    }
    public void ThrowPropFromPlayer(string weaponId)
    {
        SpawnThrowProp(weaponId, throwOrigin);
    }
    private IEnumerator DoThrowAndHide(WeaponInstance weaponToDispose)
    {
        if (throwPoseTarget != null)
            yield return BlendIKTo(throwPoseTarget, poseBlendTime);

        // Spawn the thrown prop from the *disposing* weapon’s hand/point
        if (weaponToDispose != null && thrownWeaponPropPrefab != null)
        {
            Transform origin = weaponToDispose.firePoint != null
                ? weaponToDispose.firePoint
                : weaponToDispose.gameObject.transform;

            SpawnThrowProp(weaponToDispose.weaponId, origin);
        }
        bool stillEquipped = (currentWeapon == weaponToDispose);
        if (!stillEquipped || currentFireMode != FireMode.AutoFire)
        {
            if (weaponToDispose != null && weaponToDispose.gameObject)
                weaponToDispose.gameObject.SetActive(false);
        }


    }
    // Centralized visibility rule for the in-hand weapon.
    private void ApplyHeldWeaponVisibility()
    {
        // If there's a weapon equipped, only show it when AutoFire is active
        if (currentWeapon != null)
        {
            bool shouldShow = (currentFireMode == FireMode.AutoFire);
            currentWeapon.gameObject.SetActive(shouldShow);
        }
    }
    void CycleTarget(int dir)
    {
        if (currentWeapon == null) return;
        RebuildCandidates();
        if (_candidates.Count == 0) { ApplySelectionFromIdx(); return; }

        if (_selectedIdx < 0) _selectedIdx = 0;
        else _selectedIdx = ((_selectedIdx + dir) % _candidates.Count + _candidates.Count) % _candidates.Count;

        ApplySelectionFromIdx();
    }

    void ApplySelectionFromIdx()
    {
        if (_selectedIdx < 0 || _selectedIdx >= _candidates.Count)
        {
            // clear
            currentZombieTarget = null;
            currentTarget = null;
            if (aimIKController) aimIKController.currentTarget = null;
            TargetIndicatorManager.Instance?.Hide();
            return;
        }

        var z = _candidates[_selectedIdx];
        if (z == null || !z.isAlive)
        {
            RebuildCandidates();
            ApplySelectionFromIdx();
            return;
        }

        currentZombieTarget = z;
        _lastLocked = z;              // reuse your stickiness
        _nextRetargetAt = Time.time;  // allow normal retarget soon

        var hp = z.GetRandomHitPoint();
        if (hp != null)
        {
            currentTarget = hp.point;
            aimResetTimer = aimDuration;
            ikTargetTransform.rotation = Quaternion.LookRotation(currentTarget.position - transform.position);
            aimIKController.currentTarget = ikTargetTransform;
            // show indicator above zombie (use head/best point if you want)
            TargetIndicatorManager.Instance?.PointAt(z.transform);
        }
    }
    public void OnLaneChanged(int newLane)
    {
        if (!IsReadyForTargeting)
        {
            // No weapon yet — clear UI state and bail
            TargetIndicatorManager.Instance?.Hide();
            _candidates.Clear();
            _selectedIdx = -1;
            return;
        }

        if (currentZombieTarget != null)
        {
            bool shootable = currentZombieTarget.currentZone &&
                             currentZombieTarget.currentZone.shootableFromLanes.Contains(newLane);
            if (!shootable)
                ClearCurrentTarget();
        }

        RebuildCandidates();
    }

    void RebuildCandidates()
    {
        _candidates.Clear();
        if (!IsReadyForTargeting) return;

        var zombies = EnemyZombie.AllZombies;
        if (zombies == null) return;

        float maxRange = currentWeapon.data.range;

        foreach (var z in zombies)
        {
            if (!z || !z.isAlive || z.currentZone == null) continue;
            if (z.isDisqualified) continue; // NEW: never consider behind-again
            if (!z.currentZone.shootableFromLanes.Contains(laneTracker.currentLane)) continue;
            if (Vector3.Distance(transform.position, z.transform.position) > maxRange) continue;
            if (!IsAhead(z.transform, forwardBiasMinDot)) continue; // NEW: robust “ahead” test

            _candidates.Add(z);
        }

        _candidates.Sort((a, b) => {
            float sa = ScoreForCycle(a);
            float sb = ScoreForCycle(b);
            return sb.CompareTo(sa);
        });

        _selectedIdx = (_candidates.Count == 0) ? -1 : Mathf.Clamp(_selectedIdx, 0, _candidates.Count - 1);
    }


    float ScoreForCycle(EnemyZombie z)
    {
        Vector3 to = (z.transform.position - transform.position);
        float dist = to.magnitude;
        float forward = Mathf.Clamp01(Mathf.InverseLerp(0.2f, 1f, Vector3.Dot(transform.forward, to.normalized)));
        return (1f / Mathf.Max(0.01f, dist)) * 0.6f + forward * 0.4f;
    }

    public void ToggleFireMode()
    {
        var next = currentFireMode == FireMode.AutoFire ? FireMode.HoldFire : FireMode.AutoFire;
        SetFireMode(next);
    }
    private GameObject SpawnThrowProp(string weaponId, Transform origin)
    {
        if (thrownWeaponPropPrefab == null) return null;

        Vector3 pos = origin ? origin.position : transform.position + transform.forward * 0.5f + Vector3.up * 1.2f;
        Quaternion rot = origin ? origin.rotation : transform.rotation;

        var prop = Instantiate(thrownWeaponPropPrefab, pos, rot);

        // Select correct model
        var selector = prop.GetComponent<ThrownWeaponProp>();
        if (selector) selector.Apply(weaponId);

        // Kick it
        var rb = prop.GetComponent<Rigidbody>();
        if (rb)
        {
            Vector3 dir = (transform.forward + transform.up * 0.2f).normalized;
            rb.AddForce(dir * throwImpulse, ForceMode.VelocityChange);
            rb.AddTorque(Random.onUnitSphere * 4f, ForceMode.VelocityChange);
        }

        return prop;
    }

    public void EquipWeapon(int index)
    {
        if (index < 0 || index >= allWeapons.Count) return;
        // if (currentWeapon != null) currentWeapon.gameObject.SetActive(false);
        ShowNone();
        currentWeaponIndex = index;
        currentWeapon = allWeapons[index];
        ShowOnly(currentWeapon);
        // Only show if AutoFire is enabled; otherwise keep it hidden in-hand
        bool shouldShow = (currentFireMode == FireMode.AutoFire);
        currentWeapon.gameObject.SetActive(shouldShow);

        if (audioController == null)
        {
            Debug.LogError("No WeaponAudioController found on the equipped weapon prefab!");
            return;
        }
        audioController.SetWeapon(currentWeapon.data);

        WeaponIcon icon = slotPanel.GetIconInSlot(0);
        if (icon != null && icon.GetActiveWeaponId() == currentWeapon.weaponId)
        {
            currentAmmoInMag = icon.currentAmmo;
            totalAmmo = 0; // You don’t use reserve ammo — optional
        }
        else
        {
            // Fallback
            currentAmmoInMag = currentWeapon.data.magazineSize;
            totalAmmo = 0;
        }
        RebuildCandidates();

    }

    public void UnequipWeapon()
    {
        ClearCurrentTarget();
        ShowNone();
        currentWeapon = null;
        currentWeaponIndex = -1;
        currentAmmoInMag = 0;
        totalAmmo = 0;

        //Debug.Log("[PlayerWeaponSystem] All weapons unequipped.");
    }
    // Returns currently equipped weapon id or null
    public string CurrentWeaponId => currentWeapon != null ? currentWeapon.weaponId : null;

    // Deactivate every in-hand weapon mesh/GO
    public void ShowNone()
    {
        if (allWeapons == null) return;
        for (int i = 0; i < allWeapons.Count; i++)
        {
            var w = allWeapons[i];
            if (w != null && w.gameObject != null)
                w.gameObject.SetActive(false);
        }
    }

    // Activate only the given weapon (and only if AutoFire); hide all others
    public void ShowOnly(WeaponInstance weapon)
    {
        if (allWeapons == null) return;

        bool show = (weapon != null && currentFireMode == FireMode.AutoFire);
        var toggled = new HashSet<GameObject>();
        foreach (var w in allWeapons)
        {
            if (w?.gameObject == null) continue;
            if (!toggled.Add(w.gameObject)) continue;

            bool isTargetGO = (weapon != null && w.gameObject == weapon.gameObject);
            w.gameObject.SetActive(show && isTargetGO);
        }
        
    }

    // Resync visuals to state (call this on Start/Respawn)
    public void ForceVisualResync()
    {
        if (currentWeapon != null) ShowOnly(currentWeapon);
        else ShowNone();
    }


    public void AddAmmo(int amount) => totalAmmo += amount;

    bool IsCurrentZombieStillValid()
    {
        if (currentZombieTarget == null || !currentZombieTarget.isAlive) return false;
        if (currentWeapon == null || currentWeapon.data == null) return false;
        if (laneTracker == null) return false;

        var zone = currentZombieTarget.currentZone;
        if (zone == null || !zone.shootableFromLanes.Contains(laneTracker.currentLane))
            return false;

        float range = currentWeapon.data.range;
        if (Vector3.Distance(transform.position, currentZombieTarget.transform.position) > range)
            return false;

        // NEW: must still be ahead
        if (!IsAhead(currentZombieTarget.transform, forwardBiasMinDot))
            return false;

        return true;
    }

    void OnDestroy()
    {
        if (movement != null)
        {
            movement.OnBoostStarted -= HandleBoostStart;
            movement.OnBoostEnded -= HandleBoostEnd;
        }
    }

    void HandleBoostStart()
    {
        ClearCurrentTarget();
        // optional: hide indicator
        TargetIndicatorManager.Instance?.Hide();
    }

    void HandleBoostEnd()
    {
        // nothing needed; targeting will resume next Update
    }
    bool IsBoosting()
    {
        var mv = GetComponentInParent<Movement>();
        return mv != null && mv.IsBoosted();
    }
    void OnDrawGizmos()
    {
        if (currentTarget != null)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawSphere(currentTarget.position, 0.2f);
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position + Vector3.up * 1.5f, currentTarget.position);
        }
    }
}