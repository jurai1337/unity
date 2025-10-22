using UnityEngine;

public class NumericPickup : MonoBehaviour
{
    [Range(0, 9)] public int digit;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        GameEvents.NumericPickup(digit);
        SimplePool.Release(gameObject); // return to pool
    }
}
