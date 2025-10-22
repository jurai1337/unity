using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HealthPickup : Pickup
{
    public int healAmount = 1;

    public override void Collect(GameObject collector)
    {
        //Debug.Log("HealthPickup collected by: " + collector.name);

        PlayerStats stats = collector.GetComponentInParent<PlayerStats>();
        if (stats != null)
        {
            
           // stats.Heal(healAmount);

        }
        else
        {
            Debug.LogWarning("No PlayerStats found on collector!");
        }

        Destroy(gameObject);
    }
}


