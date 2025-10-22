using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WeaponInventoryManager : MonoBehaviour
{
    public Transform slotsParent; // drag your WeaponSlots panel here
    public GameObject weaponIconPrefab;

    public List<WeaponData> collectedWeapons = new List<WeaponData>(); // All collected weapons
    public Dictionary<WeaponData, int> weaponAmmo = new Dictionary<WeaponData, int>();

    void Start()
    {
        RefreshSlots();
    }

    public bool AddWeapon(WeaponData data, int ammo)
    {
        if (!collectedWeapons.Contains(data))
        {
            collectedWeapons.Add(data);
            weaponAmmo[data] = ammo;
            RefreshSlots();
            return true;
        }
        else
        {
            // Optional: increase ammo if already owned
            weaponAmmo[data] += ammo;
            RefreshSlots();
            return true;
        }

        // return false; // If you want to block duplicate pickups
    }

    void RefreshSlots()
    {
        var slots = slotsParent.GetComponentsInChildren<WeaponSlot>();
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i].ClearSlot();

            if (i < collectedWeapons.Count)
            {
                var icon = Instantiate(weaponIconPrefab).GetComponent<WeaponIcon>();
               // icon.Setup(collectedWeapons[i], weaponAmmo[collectedWeapons[i]]);
                slots[i].SetWeaponIcon(icon);
               // icon.originalSlot = slots[i];
            }
        }
    }

    public void UpdateAmmoDisplay(WeaponData weapon, int currentAmmo)
    {
        weaponAmmo[weapon] = currentAmmo;
        RefreshSlots();
    }
}
