using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ZombieHealth : MonoBehaviour
{
    public float MaxHP = 3;
    public float CurrentHP { get;  set; }

    void Awake()
    {
        CurrentHP = MaxHP;
    }
    public void SetHealth(float hp)
    {
        MaxHP = hp;
        CurrentHP = hp;
    }
}


