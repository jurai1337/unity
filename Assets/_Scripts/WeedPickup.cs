using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WeedPickup : Pickup
{
    public int amount = 1;

    public override void Collect(GameObject collector)
    {
        //Debug.Log("WeedPickup collected by: " + collector.name);

        PlayerStats stats = collector.GetComponentInParent<PlayerStats>();
        if (stats != null)
        {
            stats.AddWeed(amount);
            

        }
        else
        {
            //Debug.LogWarning("No PlayerStats found on collector!");
        }

        Destroy(gameObject);
    }
}
