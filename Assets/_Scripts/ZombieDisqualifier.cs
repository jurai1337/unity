using UnityEngine;

public class ZombieDisqualifier : MonoBehaviour
{
    private PlayerWeaponSystem weaponSystem;

    void Start()
    {
        // Find player weapon system once
        weaponSystem = FindObjectOfType<PlayerWeaponSystem>();
        if (weaponSystem == null)
            Debug.LogError("No PlayerWeaponSystem found!");
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Obstacle")) Destroy(gameObject, 2);
        var zombie = other.GetComponentInParent<EnemyZombie>();
        if (zombie != null && weaponSystem != null)
        {
            if (weaponSystem.IsCurrentlyTargeting(zombie))
            {
                weaponSystem.ClearCurrentTarget();
                //Debug.Log($"Zombie {zombie.name} entered clear zone — target reset.");
            }
        }
    }
    void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(transform.position, GetComponent<BoxCollider>().size);
    }
}

