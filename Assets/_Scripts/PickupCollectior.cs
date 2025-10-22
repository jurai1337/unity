using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class PickupCollectior : MonoBehaviour
{
    
    void OnTriggerEnter(Collider other)
    {
        Pickup pickup = other.GetComponent<Pickup>();
        if (pickup != null)
        {
           // Debug.Log("Trigger entered pickup: " + other.name);
            pickup.Collect(gameObject);
            Movement mov = GetComponentInParent<Movement>();
            mov.weedPickup.Play();
        }
        else
        {
           // Debug.Log("Trigger hit non-pickup object: " + other.name);
        }
    }
}


