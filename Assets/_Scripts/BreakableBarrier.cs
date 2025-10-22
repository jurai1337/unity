using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BreakableBarrier : MonoBehaviour
{
    public GameObject trashedFx;
    public AudioSource trashedSx;
    // Start is called before the first frame update
    
    public void Die()
    {
        if (trashedFx) Instantiate(trashedFx, transform.position, Quaternion.identity);
        if (trashedSx) trashedSx.Play();
        Destroy(gameObject);
    }
    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        var mv = other.GetComponent<Movement>();

        if (mv && mv.IsBoostActive && mv.IsInvulnerableTo(gameObject))
        {
            // Boost breaks the barrier instead
            Die();
            ImpactFeedback.Instance?.ShakeAt(transform.position, 0.65f, 22f, true);
            return;
        }

        // otherwise lethal as before
        other.GetComponent<PlayerHealth>()?.TakeDamage(100);
    }
}
