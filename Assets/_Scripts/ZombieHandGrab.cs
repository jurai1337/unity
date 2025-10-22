using UnityEngine;

public class ZombieHandGrab : MonoBehaviour
{
    [SerializeField] private int damage = 34;
    [SerializeField] private float hitCooldown = 0.2f; // small guard if triggers spam

    private EnemyZombie enemyZombie;
    private Collider handTrigger;
    private bool grabbedThisPhase = false;
    private float nextAllowedTime = 0f;

    private void Awake()
    {
        enemyZombie = GetComponentInParent<EnemyZombie>();
        handTrigger = GetComponent<Collider>();
        if (handTrigger && !handTrigger.isTrigger)
            handTrigger.isTrigger = true; // ensure it is a trigger, not a collider
    }

    private void OnEnable()
    {
        // fresh phase if this object is enabled/reenabled by animation
        grabbedThisPhase = false;
        nextAllowedTime = 0f;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (enemyZombie == null) return;
        if (!enemyZombie.IsInGrabbingPhase()) return;   // only deal damage during the specific grab window
        if (!other.CompareTag("Player")) return;

        // BOOST guard: do not damage while the player is boosted and protected
        var mv = other.GetComponent<Movement>();
        if (mv && mv.IsBoostActive && mv.IsInvulnerableTo(enemyZombie.gameObject))
        {
            // Optional: abort this grab completely
            grabbedThisPhase = false;
            enemyZombie.CancelGrab();    // add this method on EnemyZombie if you do not have it; see below
            ForceDisableFor(0.3f);       // prevent reentry spam for a short time
            return;
        }

        if (Time.time < nextAllowedTime) return;
        if (grabbedThisPhase) return;    // single hit per grab phase

        var health = other.GetComponent<PlayerHealth>();
        if (health != null && !health.IsDead())
        {
            health.TakeDamage(damage);
            grabbedThisPhase = true;
            nextAllowedTime = Time.time + hitCooldown;

            // Tell the zombie the grab succeeded (so it can transition state)
            enemyZombie.OnSuccessfulGrab();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        // Do not auto-reset here; the phase should be reset by the zombie when the
        // grab window closes, not by collider separation alone. Keeping this empty
        // avoids multi-hits from quick reentries.
    }

    // Called by EnemyZombie when grab phase ends, or when boost cancels the grab
    public void ResetGrabPhase()
    {
        grabbedThisPhase = false;
        nextAllowedTime = 0f;
    }

    // Optional helper to momentarily disable the hand so we do not get repeated enters in the same frame
    public void ForceDisableFor(float seconds)
    {
        if (!handTrigger) return;
        if (!gameObject.activeInHierarchy) return;
        StartCoroutine(ForceDisableCo(seconds));
    }

    private System.Collections.IEnumerator ForceDisableCo(float seconds)
    {
        handTrigger.enabled = false;
        yield return new WaitForSeconds(seconds);
        if (handTrigger) handTrigger.enabled = true;
    }
}
