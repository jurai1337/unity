using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WeedDropSystem : MonoBehaviour
{
    public GameObject weedPickupPrefab;
    public Transform player;
    public PlayerStats stats;

    public int weedDropAmount = 5;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space) && stats.CanBuyWeedDrop())
        {
            stats.SpendForWeedDrop();
            DropWeed();
        }
    }

    void DropWeed()
    {
        // nastavit aby droplo weedy na weed spotoch
        for (int i = 0; i < weedDropAmount; i++)
        {
            Vector3 pos = player.position + player.forward * (3f + i * 1.5f);
            Instantiate(weedPickupPrefab, pos, Quaternion.identity);
        }
    }
}

