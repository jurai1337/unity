using UnityEngine;

public class SlotZeroEquipper : MonoBehaviour
{
    private WeaponIcon lastEquippedIcon;

    void Update()
    {
        if (DragBus.IsDragging) return;

        if (transform.childCount == 0)
        {
            if (lastEquippedIcon != null)
            {
                FindObjectOfType<PlayerWeaponSystem>()?.UnequipWeapon();
                lastEquippedIcon = null;
                FindObjectOfType<WeaponSlotPanelController>()?.CompactSlots();
            }
            return;
        }

        var icon = transform.GetChild(0).GetComponent<WeaponIcon>();
        if (icon != lastEquippedIcon)
        {
            lastEquippedIcon = icon;
            FindObjectOfType<PlayerWeaponSystem>()?.EquipWeaponById(icon.GetActiveWeaponId());
        }
    }

}
