using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class WeaponPickup : MonoBehaviour
{
    public string weaponType;
    public int ammoCount;
    public WeaponData weaponData;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        // Prevent weird UI states: don't add pickups while a drag is in progress
        if (DragBus.IsDragging) return;

        var panel = FindObjectOfType<WeaponSlotPanelController>();
        if (!panel) return;

        bool added = panel.TryAddWeaponIcon(weaponType, ammoCount);
        if (added) Destroy(gameObject);
    }
}
