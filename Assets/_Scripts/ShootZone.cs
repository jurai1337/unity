using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ShootZone : MonoBehaviour
{
    public string zoneId; // e.g., "LeftFront", "RightBack", etc.

    [Tooltip("List of player lanes (0–4) from which this zone can be shot")]
    public List<int> shootableFromLanes = new List<int>();

    private List<EnemyZombie> zombiesInZone = new List<EnemyZombie>();

    void OnTriggerEnter(Collider other)
    {
        var zombie = other.GetComponent<EnemyZombie>();
        if (zombie != null)
        {
            zombiesInZone.Add(zombie);
            zombie.currentZone = this;
        }
    }

    void OnTriggerExit(Collider other)
    {
        var zombie = other.GetComponent<EnemyZombie>();
        if (zombie != null)
        {
            zombiesInZone.Remove(zombie);
            if (zombie.currentZone == this)
                zombie.currentZone = null;
        }
    }

    public List<EnemyZombie> GetZombies() => zombiesInZone;
}
