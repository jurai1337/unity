using UnityEngine;

public class BouncingObstacle : MonoBehaviour
{
    public float moveSpeed = 6f;           // Forward speed
    public float bounceHeight = 1.5f;      // Max height of bounce
    public float bounceFrequency = 2f;     // How fast it bounces
    public float spinSpeed = 300f;         // Visual rotation
    public LayerMask obstacleLayerMask;
    private bool isBouncingSideways = false;

    public Vector3 forwardDirection = Vector3.back; // Assuming the tire moves toward game start
    public GameObject impactFXPrefab;
    private float lastY = 0f;
    private bool wasFalling = false;
    private float bounceTimer;
    private Vector3 startPos;
    
    public float wobbleAmplitude = 5f;       // Degrees
    public float wobbleFrequency = 2f;       // Cycles per second
    private float wobbleTimer;

    private bool stickingToTree = false;
    private float stickTimer = 0f;
    private Vector3 stickStartPos;
    private Quaternion stickStartRot;
    private Vector3 stickTargetPos;
    private Quaternion stickTargetRot;

    void Start()
    {
        lastY = transform.position.y;
        startPos = transform.position;
        bounceTimer = Random.Range(0f, Mathf.PI * 2); // desync
       // wobbleTimer = Random.Range(0f, 10f); // Desync between tires

    }

    void Update()
    {
        if (isBouncingSideways)
            return;
        // Bounce logic
        bounceTimer += Time.deltaTime * bounceFrequency;
        float yOffset = Mathf.Abs(Mathf.Sin(bounceTimer)) * bounceHeight;
        bool isFalling = transform.position.y < lastY;

        if (wasFalling && !isFalling && Mathf.Abs(transform.position.y - startPos.y) < 0.05f)
        {
            // Just hit the ground
            SpawnImpactFX();
        }
        lastY = transform.position.y;
        wasFalling = isFalling;
        // Move forward in a fixed direction
        startPos += forwardDirection * moveSpeed * Time.deltaTime;
        transform.position = new Vector3(startPos.x, yOffset, startPos.z);
        if (stickingToTree)
        {
            stickTimer += Time.deltaTime / 0.3f;
            transform.position = Vector3.Lerp(stickStartPos, stickTargetPos, stickTimer);
            transform.rotation = Quaternion.Slerp(stickStartRot, stickTargetRot, stickTimer);

            if (stickTimer >= 1f)
            {
                stickingToTree = false;
                transform.SetParent(null); // or parent to tree if needed
                enabled = false; // Disable further behavior
            }

            return; // Skip other movement logic
        }
        /* wobbleTimer += Time.deltaTime * wobbleFrequency;
         wobbleAmplitude = Mathf.Clamp(wobbleAmplitude, 0f, 15f);

         float wobbleX = Mathf.Sin(wobbleTimer) * wobbleAmplitude;
         float wobbleZ = Mathf.Cos(wobbleTimer * 1.3f) * wobbleAmplitude;

         Quaternion wobbleRotation = Quaternion.Euler(wobbleX, 0f, wobbleZ);
         transform.rotation = wobbleRotation * transform.rotation;*/
        // Optional: spin around local X axis
        //transform.Rotate(Vector3.right, spinSpeed * Time.deltaTime, Space.Self);
    }
    void SpawnImpactFX()
    {
        if (impactFXPrefab != null)
        {
            var fx = Instantiate(impactFXPrefab, transform.position, Quaternion.identity);
            Destroy(fx, 2f); // Auto-cleanup
        }
    }
    void OnTriggerEnter(Collider other)
    {

        if (other.CompareTag("Player"))
        {
            var mv = other.GetComponent<Movement>();
            if (mv && mv.IsBoostActive && mv.IsInvulnerableTo(gameObject))
            {
                // bounce the tire away; no player damage
                ImpactFeedback.Instance?.ShakeAt(transform.position, 0.5f, 20f, false);
                BounceSideways(other.transform.position);
                return;
            }

            // Normal hit = hurt the player
            other.GetComponent<PlayerHealth>()?.TakeDamage(100);
            return;
        }
        else if (other.CompareTag("Zombie"))
        {
           // Debug.Log("Tire hit zombie!");
            other.GetComponent<EnemyZombie>()?.TakeDamage(100, forwardDirection, 10);
            
            ImpactFeedback.Instance?.ShakeAt(transform.position, baseTrauma: 0.55f, reach: 20f, pulse: false);
            // or play death anim
        }
        GameObject hitObj = other.gameObject;
       
        if (hitObj.GetComponent<BreakableBarrier>())
        {
           // Debug.Log("Tire crushed through barrier.");
            hitObj.GetComponent<BreakableBarrier>().Die();
            ImpactFeedback.Instance?.ShakeAt(transform.position, baseTrauma: 0.65f, reach: 22f, pulse: true);

        }
        else if (hitObj.GetComponent<BouncyBin>())
        {
            // Debug.Log("Tire bounced off bin.");
            var bin = hitObj.GetComponent<BouncyBin>();
            if (bin)
            {
                // Tire travels toward player, so push bin TOWARD the player:
                // if you use 'forwardDirection' to move the tire, use -forwardDirection
                bin.Activate(forwardDirection.normalized);

                // optional small FX
                // ImpactFeedback.Instance?.ShakeAt(transform.position, 0.35f, 40f, false);
            }

        }
        else if (hitObj.GetComponent<AlarmCar>())
          {
          //  Debug.Log("Tire hit car, triggering alarm.");
            hitObj.GetComponent<AlarmCar>().HitByTire();
            ImpactFeedback.Instance?.ShakeAt(transform.position, baseTrauma: 0.5f, reach: 26f, pulse: true);

        }
        else if (hitObj.GetComponent<StickyTree>())
        {
           // Debug.Log("Tire got stuck in a tree.");
            hitObj.GetComponent<StickyTree>().TireStick();
            StickToTree(hitObj.transform);
        }
        else
        {
            // Default obstacle behavior
          //  Debug.Log("Tire hit unknown obstacle.");
          //  Destroy(gameObject);
        }

    }
    void BounceSideways(Vector3 impactPoint)
    {
        ImpactFeedback.Instance?.ShakeAt(transform.position, baseTrauma: 0.5f, reach: 18f, pulse: false);

        Destroy(gameObject, 3f);

        isBouncingSideways = true;
        var rb = GetComponent<Rigidbody>();
        rb.isKinematic = false;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        Vector3 sideDir = (Random.value < 0.5f ? Vector3.left : Vector3.right) + Vector3.up * 0.5f;
        rb.AddForce(sideDir.normalized * 8f, ForceMode.VelocityChange);
        rb.AddTorque(Random.insideUnitSphere * 50f, ForceMode.VelocityChange);
  

    }

    void StickToTree(Transform tree)
    {
        stickingToTree = true;
        stickTimer = 0f;

        stickStartPos = transform.position;
        stickStartRot = transform.rotation;

        // Choose a point in the tree to aim for (center-ish + offset)
        Vector3 center = tree.position + Vector3.up * 1.2f + Vector3.forward * Random.Range(-0.2f, 0.2f);
        stickTargetPos = center + new Vector3(Random.Range(-0.1f, 0.1f), Random.Range(0.2f, 0.5f), Random.Range(-0.1f, 0.1f));

        // Random tilt
        Vector3 randomTilt = new Vector3(Random.Range(-15f, 15f), Random.Range(0f, 360f), Random.Range(-15f, 15f));
        stickTargetRot = Quaternion.Euler(randomTilt);

        // Optional: disable trail or particles
        var trail = GetComponentInChildren<TrailRenderer>();
        if (trail) trail.emitting = false;
    }

}
