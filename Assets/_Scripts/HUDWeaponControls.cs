using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HUDWeaponControls : MonoBehaviour
{
    public Button fireModeToggleButton;
    public List<WeaponSlot> slots; // references to your 4 slots
    public List<WeaponIcon> icons;
    private PlayerWeaponSystem weaponManager;
    // Start is called before the first frame update
    void Start()
    {
        weaponManager = FindObjectOfType<PlayerWeaponSystem>();

        // Clean slot setup
        for (int i = 0; i < slots.Count; i++)
        {
            slots[i].SetActive(false); // gray color, disable dropping
            slots[i].ClearSlot(); // optional: remove old icons
        }

        // Clean up nulls from inspector list
        icons.RemoveAll(icon => icon == null);

        // Set up icons to slots (ensure indexes match)
        for (int i = 0; i < icons.Count && i < slots.Count; i++)
        {
            if (icons[i] != null && slots[i] != null)
            {
                icons[i].transform.SetParent(slots[i].transform);
                icons[i].GetComponent<RectTransform>().anchoredPosition = Vector2.zero;

                slots[i].SetActive(true);
                slots[i].SetWeaponIcon(icons[i]);
            }
        }

        if (fireModeToggleButton != null)
            fireModeToggleButton.onClick.AddListener(ToggleFireMode);
    }

    public string GetWeaponSlotWeaponId(int index)
    {
        if(index >= 0 && index > slots.Count)
        {
            return slots[index].GetComponent<WeaponIcon>().visuals[index].weaponId;
        }
        return null;
    }


    void ToggleFireMode()
    {
        weaponManager.ToggleFireMode();
    }

    void EquipWeaponViaUI(int index)
    {
        weaponManager.EquipWeapon(index);
    }
   
}
