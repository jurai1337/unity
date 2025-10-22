using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PickupSpawner : MonoBehaviour
{
    public Transform[] pickupPoints;
    public GameObject[] pickupPrefabs;
    [Range(0f, 1f)] public float spawnChance = 0.8f;

    public void SpawnPickups()
    {
        //Debug.Log("PickupSpawner: Spawning pickups...");

        foreach (var point in pickupPoints)
        {
            if (Random.value < spawnChance)
            {
                GameObject prefab = pickupPrefabs[Random.Range(0, pickupPrefabs.Length)];
                GameObject spawned = SpawnUtil.InstantiateBudgeted(prefab, point.position, Quaternion.identity, transform);
                //Debug.Log("Spawned pickup: " + spawned.name + " at " + point.position);
            }
        }
    }
}


