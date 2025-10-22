using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StickyTree : MonoBehaviour
{
    public GameObject leavesBurst;
    public AudioSource treeImpact;
    
    public void TireStick()
    {
        if (leavesBurst) Instantiate(leavesBurst, transform.position, Quaternion.identity);
        if (treeImpact) treeImpact.Play();
    }
}
