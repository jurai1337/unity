using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class WeaponBase : MonoBehaviour
{
    public WeaponData data;
    public Transform firePoint;           // muzzle
    public int ammoInMag = 1;

    public abstract bool CanFire();
    public abstract void FireAt(Vector3 aimPoint, EnemyZombie primaryTarget);
}

