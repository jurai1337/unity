using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum ProjectileMode { Hitscan, Ballistic }
[CreateAssetMenu(fileName = "NewWeaponData", menuName = "Weapons/Weapon Data")]
public class WeaponData : ScriptableObject
{
    [Header("Mode")]
    public ProjectileMode projectileMode = ProjectileMode.Hitscan;

    [Header("Common")]
    public string weaponName;
    public Sprite weaponIcon;    
    public float shootInterval = 0.6f;     
    public LayerMask hitMask;    
    public int magazineSize;
    public AudioClip fireSfx;
    public AudioClip eqiupSound;

    [Header("Hitscan (Bullets)")]
    public float bulletForce = 50f;
    public float weaponDamage = 30f;
    public float range = 25f;
    public GameObject bulletPrefab;
    public GameObject muzzleFlashPrefab;
    public GameObject shellPrefab;
    public float cameraKick = 0.15f;


    [Header("Ballistic (Grenade)")]
    public float grenadeMuzzleVelocity = 28f;
    public float grenadeGravity = 11f;
    public float grenadeFuseSeconds = 2.2f;
    public float grenadeBlastRadius = 4.0f;
    public float grenadeMaxDamage = 90f;
    public float grenadeMinDamage = 10f;
    public AnimationCurve grenadeFalloff = AnimationCurve.EaseInOut(0, 1, 1, 0); // 0=center,1=edge
    public GameObject grenadeProjectilePrefab;
    public GameObject explosionVfxPrefab;
    public AudioClip explodeSfx;

    public ObjectPool grenadeProjectilePool;
    public ObjectPool explosionVfxPool;


#if UNITY_EDITOR
    void OnValidate()
    {
        CheckPrefabAsset(nameof(bulletPrefab), bulletPrefab);
        CheckPrefabAsset(nameof(muzzleFlashPrefab), muzzleFlashPrefab);
        CheckPrefabAsset(nameof(grenadeProjectilePrefab), grenadeProjectilePrefab);
        // add any other pooled FX here
    }

    void CheckPrefabAsset(string field, GameObject go)
    {
        if (!go) return;
        if (go.scene.IsValid())
            Debug.LogError($"WeaponData '{name}': field '{field}' references a SCENE OBJECT '{go.name}'. " +
                           $"Drag the prefab from the Project window, not from the Hierarchy.");
    }
#endif

}

