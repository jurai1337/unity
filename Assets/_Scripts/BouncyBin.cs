using UnityEngine;
using System.Collections;

public class BouncyBin : MonoBehaviour
{
    // Movement state
    bool isMoving;
    Vector3 moveDir;
    float speed;
    float startSpeed;
    float decelTime;
    float timeAlive;

    // Source of motion
    public enum PushSource { None, Tire, Player, Chain }
    PushSource source = PushSource.None;

    // Optional lethal child
    [SerializeField] Collider lethalCollider;

    // Sweep shape (set these to roughly match your bin)
    [Header("Sweep Settings")]
    public LayerMask collideMask;      // walls, barriers, bins, cars, trees
    public float radius = 0.35f;       // capsule radius
    public float height = 0.9f;        // capsule height
    public float skin = 0.02f;         // small offset

    // Tuning
    [Header("Motion")]
    public float defaultSpeed = 12f;
    public float defaultDecelTime = 2f;
    public float chainSpeedLoss = 0.25f; // tire->bin keeps (1-loss); player->bin both keep almost all
    public float playerPairLoss = 0.1f;

    // Pusher tracking (to handle rule c)
    Movement lastPusher;
    float pusherGrace;                 // seconds since last push by player
    public float pusherKillWindow = 0.3f;

    void Awake()
    {
        if (!lethalCollider)
        {
            var cols = GetComponentsInChildren<Collider>(true);
            foreach (var c in cols) if (c && c.CompareTag("Lethal")) { lethalCollider = c; break; }
        }
    }

    // Called by tire
    public void Activate(Vector3 dir)
    {
        InternalStart(dir, defaultSpeed, defaultDecelTime, PushSource.Tire, null, 0f);
    }

    // Called by player boost
    public void ActivateFromBoost(Transform player, float lethalMute = 0.8f)
    {
        Vector3 dir = player ? player.forward : Vector3.forward;
        InternalStart(dir, defaultSpeed, defaultDecelTime, PushSource.Player, player.GetComponent<Movement>(), lethalMute);
    }

    // Called when a moving bin starts another bin (chain)
    public void ActivateFromChain(Vector3 dir, float inheritSpeed, float inheritDecel, PushSource src, Movement pusher)
    {
        InternalStart(dir, inheritSpeed, inheritDecel, src, pusher, 0f);
    }

    void InternalStart(Vector3 dir, float speedStart, float decel, PushSource src, Movement pusher, float lethalMute)
    {
        dir.y = 0f;
        moveDir = dir.sqrMagnitude > 0.001f ? dir.normalized : transform.forward;

        startSpeed = speedStart;
        speed = speedStart;
        decelTime = Mathf.Max(0.01f, decel);
        timeAlive = 0f;
        isMoving = true;

        source = src;
        lastPusher = pusher;
        pusherGrace = 0f;

        if (lethalMute > 0f && lethalCollider && pusher)
        {
            var playerCol = pusher.GetComponent<CharacterController>() as Collider;
            if (!playerCol) playerCol = pusher.GetComponent<Collider>();
            if (playerCol) StartCoroutine(TemporaryIgnore(playerCol, lethalMute));
        }
    }

    IEnumerator TemporaryIgnore(Collider playerCol, float seconds)
    {
        Physics.IgnoreCollision(lethalCollider, playerCol, true);
        yield return new WaitForSeconds(seconds);
        if (lethalCollider && playerCol) Physics.IgnoreCollision(lethalCollider, playerCol, false);
    }

    void Update()
    {
        if (!isMoving) return;

        timeAlive += Time.deltaTime;
        if (lastPusher) pusherGrace += Time.deltaTime;

        // ease speed down over decel time
        float t = Mathf.Clamp01(timeAlive / decelTime);
        float cur = Mathf.Lerp(startSpeed, 0f, t);
        speed = cur;

        if (speed <= 0.01f) { isMoving = false; return; }

        float step = speed * Time.deltaTime;
        Vector3 start = transform.position;
        Vector3 end = start + moveDir * step;

        // Sweep ahead to catch collisions before we go through
        if (CapsuleSweep(start, moveDir, step + skin, out RaycastHit hit))
        {
            // Move up to the hit minus small skin
            float moveDist = Mathf.Max(0f, hit.distance - skin);
            transform.position = start + moveDir * moveDist;

            // Resolve based on what we hit
            HandleHit(hit);
        }
        else
        {
            // No blocking hit, move normally
            transform.position = end;
        }
    }

    bool CapsuleSweep(Vector3 origin, Vector3 dir, float dist, out RaycastHit hit)
    {
        // Build capsule endpoints in world space
        Vector3 up = Vector3.up;
        float half = Mathf.Max(0f, (height * 0.5f) - radius);
        Vector3 p1 = origin + up * half;
        Vector3 p2 = origin - up * half;

        return Physics.CapsuleCast(p1, p2, radius, dir, out hit, dist, collideMask, QueryTriggerInteraction.Ignore);
    }

    void HandleHit(RaycastHit hit)
    {
        Transform root = hit.collider.attachedRigidbody ? hit.collider.attachedRigidbody.transform.root : hit.collider.transform.root;

        // a) barrier: destroy and continue without losing speed
        var barrier = root.GetComponentInChildren<BreakableBarrier>();
        if (barrier)
        {
            barrier.Die();
            // optional dust FX here

            // Nudge past the contact so we do not immediately resweep the same surface
            transform.position += moveDir * (skin * 2f);
            return;
        }

        // b) another bin
        var otherBin = root.GetComponentInChildren<BouncyBin>();
        if (otherBin && otherBin != this)
        {
            // Compute what speed to pass on
            float outgoing = speed;
            float toOther = 0f;
            float keep = 0f;

            if (source == PushSource.Tire || source == PushSource.Chain)
            {
                // tire chain: transfer most to the hit bin, keep some
                toOther = outgoing * (1f - chainSpeedLoss);   // e.g., 75%
                keep = outgoing * chainSpeedLoss;          // e.g., 25%
                // start the other bin moving same direction, with similar decel left
                float otherDecel = Mathf.Max(0.25f, decelTime - timeAlive);
                otherBin.ActivateFromChain(moveDir, toOther, otherDecel, PushSource.Chain, null);
                // reduce our speed
                startSpeed = keep; timeAlive = 0f;
            }
            else if (source == PushSource.Player)
            {
                // player push: both move together, no overlap
                toOther = Mathf.Max(outgoing * (1f - playerPairLoss), 0.01f); // almost same speed
                float otherDecel = Mathf.Max(0.25f, decelTime - timeAlive);
                otherBin.ActivateFromChain(moveDir, toOther, otherDecel, PushSource.Chain, lastPusher);

                // Slightly reduce current to avoid endless trains
                startSpeed = Mathf.Max(outgoing * (1f - playerPairLoss), 0.01f);
                timeAlive = 0f;

                // Push the other bin a tiny step forward to separate
                otherBin.transform.position += moveDir * (radius + skin);
            }

            // Move our bin a tiny step forward to separate
            transform.position += moveDir * (radius + skin);
            return;
        }

        // c) immovable: car, tree, big rock, etc.
        bool immovable =
            root.GetComponentInChildren<AlarmCar>() != null ||
            root.GetComponentInChildren<StickyTree>() != null ||
            root.CompareTag("Obstacle"); // use your tag or a specific component

        if (immovable)
        {
            isMoving = false;
            speed = 0f;

            // If the player is pushing and still within the grace window, kill player
            if (source == PushSource.Player && lastPusher && pusherGrace <= pusherKillWindow)
            {
                var ph = lastPusher.GetComponent<PlayerHealth>();
                ph?.TakeDamage(9999);
            }

            return;
        }

        // Unknown hit: stop to be safe
        isMoving = false;
        speed = 0f;
    }
}
