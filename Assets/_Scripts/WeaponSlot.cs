using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using System.Collections.Generic;

public class WeaponSlot : MonoBehaviour, IDropHandler
{
    public bool isActive = true;
    public WeaponIcon currentWeaponIcon;

    public void SetActive(bool active)
    {
        isActive = active;
        var img = GetComponent<Image>();
        if (img) img.color = active ? Color.white : Color.gray;
    }

    public void OnDrop(PointerEventData eventData)
    {
        var icon = eventData.pointerDrag ? eventData.pointerDrag.GetComponent<WeaponIcon>() : null;
        if (!icon) return;

        var controller = FindAnyObjectByType<WeaponSlotPanelController>();
        if (controller && !controller.IsSlotDropAllowed(this))
        {
            // Not allowed  snap back to origin
            if (icon.originalSlot) icon.originalSlot.AcceptIcon(icon);
            DragBus.LastDropSlot = null;
            return;
        }

        AcceptIcon(icon); // allowed  swap/move
    }



    public void ClearSlot()
    {
        currentWeaponIcon = null;
    }
    public void SetWeaponIcon(WeaponIcon icon)
    {
        currentWeaponIcon = icon;
        if (icon != null)
            icon.transform.SetParent(transform, false);
    }
    public WeaponSlot GetFirstFreeSlot()
    {
        var panel = FindAnyObjectByType<WeaponSlotPanelController>();
        var slots = panel ? panel.GetComponentsInChildren<WeaponSlot>(true) : null;
        foreach (var s in slots)
        {
            if (s && s.transform.childCount == 0 && s.isActive) return s;
        }
        return null;
    }
    // Allows programmatic accept (fallback when Unity doesn't fire OnDrop)
    public void AcceptIcon(WeaponIcon icon)
    {
        var fromSlot = icon.originalSlot;

        // What's actually in THIS slot now (trust hierarchy, not bookkeeping)
        WeaponIcon existingHere = (transform.childCount > 0)
            ? transform.GetChild(0).GetComponent<WeaponIcon>()
            : null;

        bool isSwap = existingHere != null && existingHere != icon && fromSlot != this;

        if (isSwap)
        {
            // Preferred: send the existing icon back to where it came from originally.
            WeaponSlot dest = existingHere.originalSlot;

            // If originalSlot is null or points to THIS slot (stale), try the icon's fromSlot.
            if (dest == null || dest == this) dest = fromSlot;

            // As a last resort, first free slot that's NOT this one.
            if (dest == null || dest == this)
            {
                var controller = FindAnyObjectByType<WeaponSlotPanelController>();
                dest = controller ? controller.GetFirstFreeSlot() : null;
                if (dest == this) dest = null;
            }

            // If still no valid destination, unparent the extra so we can proceed.
            if (dest != null) MoveIconToSlot(existingHere, dest);
            else existingHere.transform.SetParent(null);
        }

        // Place dropped icon here (noop-safe)
        MoveIconToSlot(icon, this);

        // Enforce single child: move any extras away without ever picking THIS slot as destination.
        // Build a list first so child indices don't jump during moves.
        var extras = new List <WeaponIcon>();
        for (int i = 0; i < transform.childCount; i++)
        {
            var c = transform.GetChild(i).GetComponent<WeaponIcon>();
            if (c && c != icon) extras.Add(c);
        }

        var panel = FindAnyObjectByType<WeaponSlotPanelController>();
        foreach (var extra in extras)
        {
            WeaponSlot dest = (extra.originalSlot != null && extra.originalSlot != this)
                ? extra.originalSlot
                : null;

            if (dest == null)
            {
                dest = panel ? panel.GetFirstFreeSlot() : null;
                if (dest == this) dest = null;
            }

            if (dest != null) MoveIconToSlot(extra, dest);
            else extra.transform.SetParent(null); // last resort: unparent to break the loop
        }

        DragBus.LastDropSlot = this;

        // Equip if this is slot 0
        if (transform.GetSiblingIndex() == 0)
            icon.CheckIfInSlotZeroAndEquip();
    }


    void MoveIconToSlot(WeaponIcon icon, WeaponSlot slot)
    {
        if (!icon || !slot) return;

        // If it's already in this slot, just sync pointers and bail.
        if (icon.transform.parent == slot.transform)
        {
            // clear old slot pointer if wrong
            if (icon.originalSlot != slot && icon.originalSlot != null && icon.originalSlot.currentWeaponIcon == icon)
                icon.originalSlot.currentWeaponIcon = null;

            icon.originalSlot = slot;
            slot.currentWeaponIcon = icon;
            icon.transform.localPosition = Vector3.zero;
            return;
        }

        // Clear old bookkeeping
        if (icon.originalSlot && icon.originalSlot.currentWeaponIcon == icon)
            icon.originalSlot.currentWeaponIcon = null;

        // Reparent
        icon.transform.SetParent(slot.transform, false);
        icon.transform.localPosition = Vector3.zero;

        // Update pointers
        icon.originalSlot = slot;
        slot.currentWeaponIcon = icon;
    }


}
