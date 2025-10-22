using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public class WeaponGranadeLauncher : WeaponBase
{
    public ObjectPool projectilePool;   // optional: your pooling system
    public ObjectPool vfxPool;          // for explosion

    public override bool CanFire() => ammoInMag > 0;

    public override void FireAt(Vector3 aimPoint, EnemyZombie primaryTarget)
    {
        if (!CanFire()) return;

        // compute a lob direction; if no closed-form works (too close/too far), fallback to low-arc
        Vector3 dir;
        if (!BallisticSolver.TrySolveLow(firePoint.position, aimPoint, data.grenadeMuzzleVelocity, data.grenadeGravity, out dir))
        {
            // fallback slight upward bias
            dir = (aimPoint - firePoint.position).normalized;
            dir = Vector3.Slerp(dir, Vector3.up, 0.08f);
        }

        // spawn projectile
        GameObject go = projectilePool ? projectilePool.Get() : Instantiate(data.grenadeProjectilePrefab);
        var proj = go.GetComponent<GrenadeProjectile>();
        proj.Init(
            origin: firePoint.position,
            velocity: dir * data.grenadeMuzzleVelocity,
            gravity: data.grenadeGravity,
            fuseSeconds: data.grenadeFuseSeconds,
            hitMask: data.hitMask,
            blastRadius: data.grenadeBlastRadius,
            maxDamage: data.grenadeMaxDamage,
            minDamage: data.grenadeMinDamage,
            falloff: data.grenadeFalloff,
            explosionPrefab: data.explosionVfxPrefab,
            vfxPool: vfxPool
        );

        // sfx, recoil, camera kick, muzzle flash if desired
        AudioSource.PlayClipAtPoint(data.fireSfx, firePoint.position, 0.85f);
        ammoInMag -= 1;
    }
  

}
