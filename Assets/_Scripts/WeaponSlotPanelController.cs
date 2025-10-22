using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using System;

public class WeaponSlotPanelController : MonoBehaviour
{
    public GameObject weaponIconPrefab;   // Assign in inspector
    public PlayerWeaponSystem playerWeaponSystem;  // Assign in inspector

    private WeaponSlot[] slots; //  Cached array of slots for quick access

    void Awake()
    {
        // Cache all slots ONCE at startup
        slots = new WeaponSlot[transform.childCount];
        for (int i = 0; i < transform.childCount; i++)
        {
            slots[i] = transform.GetChild(i).GetComponent<WeaponSlot>();
        }
    }

    //  Universal getter for any slot
    public WeaponSlot GetSlot(int index)
    {
        if (index >= 0 && index < slots.Length)
            return slots[index];
        return null;
    }
  

    //  Getter for WeaponIcon in a given slot
    public WeaponIcon GetIconInSlot(int index)
    {
        if (index < 0 || index >= slots.Length) return null;
        var slot = slots[index];
        if (slot.transform.childCount > 0)
            return slot.transform.GetChild(0).GetComponent<WeaponIcon>();
        return null;
    }


    //  Everything below here can now use `slots[]` instead of transform.GetChild
    public void CompactSlots()
    {
        if (DragBus.IsDragging) return;

        // Gather icons left-to-right by actual children in slots
        var present = new List<WeaponIcon>(4);
        foreach (var s in slots)
            if (s && s.transform.childCount > 0)
            {
                var w = s.transform.GetChild(0).GetComponent<WeaponIcon>();
                if (w) present.Add(w);
            }

        // Reflow to the left: move i-th present icon to slots[i]
        for (int i = 0; i < present.Count; i++)
        {
            var want = slots[i];
            var icon = present[i];

            if (icon.transform.parent != want.transform)
            {
                // Use slot's Move to keep bookkeeping in sync
                want.AcceptIcon(icon);
            }
        }

        // Clear any icons that somehow sit beyond 'present.Count'
        for (int i = present.Count; i < slots.Length; i++)
        {
            if (slots[i].transform.childCount > 0)
            {
                var orphan = slots[i].transform.GetChild(0).GetComponent<WeaponIcon>();
                if (orphan)
                {
                    // push to first free slot left side
                    var free = GetFirstFreeSlot();
                    if (free != null && free != slots[i]) free.AcceptIcon(orphan);
                    else orphan.transform.SetParent(null, false);
                }
            }
        }

        UpdateSlotActiveStates();
        // Equip unequip after compaction
        var slot0 = slots.Length > 0 ? slots[0] : null;
        if (slot0 && slot0.transform.childCount > 0)
            slot0.transform.GetChild(0).GetComponent<WeaponIcon>()?.CheckIfInSlotZeroAndEquip();
        else
            FindAnyObjectByType<PlayerWeaponSystem>()?.UnequipWeapon();
    }
    public void UpdateSlotActiveStates()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            var s = slots[i];
            if (!s) continue;

            bool hasIcon = s.transform.childCount > 0;
            bool isOrigin = DragBus.IsDragging && DragBus.DraggedIcon && DragBus.DraggedIcon.originalSlot == s;

            // Visual rule: active only if it currently holds an icon, or it’s the origin slot while dragging
            s.SetActive(hasIcon || isOrigin);
        }
    }
    public bool IsSlotDropAllowed(WeaponSlot slot)
    {
        if (!slot) return false;

        int idx = System.Array.IndexOf(slots, slot);
        if (idx < 0) return false;

        bool slotOccupied = slot.transform.childCount > 0;
        if (slotOccupied)
        {
            // Always allow dropping onto an occupied slot (for swap)
            return true;
        }

        // For empty slots, only allow the immediate next free (no gaps)
        int occupied = TotalIconCount(); // counts children actually in slots (dragged icon is out)
        return (idx == occupied && occupied < slots.Length);
    }


    public int IndexOf(WeaponSlot slot)
    {
        for (int i = 0; i < slots.Length; i++)
            if (slots[i] == slot) return i;
        return -1;
    }

    public int FirstFreeIndex()
    {
        for (int i = 0; i < slots.Length; i++)
            if (slots[i] && slots[i].transform.childCount == 0) return i;
        return -1;
    }

    

    /// Reflow left starting at the first empty index.
    public void ReflowLeftFrom(int emptyIndex)
    {
        if (emptyIndex < 0 || emptyIndex >= slots.Length) return;

        for (int i = emptyIndex + 1; i < slots.Length; i++)
        {
            if (slots[i].transform.childCount > 0)
            {
                var icon = slots[i].transform.GetChild(0).GetComponent<WeaponIcon>();
                if (icon) slots[i - 1].AcceptIcon(icon);
            }
        }

        UpdateSlotActiveStates();

        // Equip or unequip after reflow
        if (slots[0].transform.childCount > 0)
            slots[0].transform.GetChild(0).GetComponent<WeaponIcon>()?.CheckIfInSlotZeroAndEquip();
        else
            FindAnyObjectByType<PlayerWeaponSystem>()?.UnequipWeapon();
    }
    public WeaponSlot GetFirstFreeSlot()
    {
        foreach (var s in slots)
            if (s && s.transform.childCount == 0) return s;
        return null;
    }
    public void CompactSlotsAfterRemoving(WeaponIcon removed)
    {
        

        // Detach the removed icon from hierarchy & bookkeeping
        var from = removed ? removed.originalSlot : null;
        int emptyIdx = from ? IndexOf(from) : -1;

        if (removed)
        {
            if (from && from.currentWeaponIcon == removed) from.currentWeaponIcon = null;
            removed.transform.SetParent(null, false);
            removed.originalSlot = null;
        }

        // If we know which slot became empty, reflow from there; else do a generic compact.
        if (emptyIdx >= 0) ReflowLeftFrom(emptyIdx);
        else CompactSlots(); // your existing generic pass (if you keep it)
    }

    

    public bool HasFreeSlot()
    {
        foreach (WeaponSlot ws in slots)
        {
            if (ws != null && (!ws.isActive || (ws.isActive && ws.transform.childCount == 0)))
                return true;
        }
        return false;
    }

    public string GetWeaponIdFromSlotOne()
    {
        WeaponIcon icon = GetIconInSlot(0);
        return icon != null ? icon.GetActiveWeaponId() : null;
    }

    public bool TryAddWeaponIcon(string weaponId, int ammo)
    {
        // Don’t add during drag (prevents the “ghost icon while discarding” issue)
        if (DragBus.IsDragging) return false;

        // Hard-cap to slot count
        if (TotalIconCount() >= slots.Length) return false;

        int idx = FirstFreeIndex();          // uses childCount, not isActive
        if (idx < 0) return false;

        var slot = slots[idx];
        // Ensure the visual is white for used slots
        slot.SetActive(true);

        // Instantiate directly under the chosen slot — no drag-safe relocation on pickup
        GameObject iconObj = Instantiate(weaponIconPrefab, slot.transform);
        iconObj.transform.localPosition = Vector3.zero;

        WeaponIcon icon = iconObj.GetComponent<WeaponIcon>();
        if (icon != null)
        {
            icon.SetAmmo(ammo);
            icon.SetWeaponVisual(weaponId);
            icon.currentWeaponId = weaponId;
            icon.UpdateVisual();
            // Bookkeeping for the slot
            slot.currentWeaponIcon = icon;
            icon.originalSlot = slot;

            // Equip if this went to slot 0 and autofire is on
            if (idx == 0 && playerWeaponSystem != null &&
                playerWeaponSystem.currentFireMode == PlayerWeaponSystem.FireMode.AutoFire)
            {
                playerWeaponSystem.EquipWeaponById(weaponId);
            }
        }

        UpdateSlotActiveStates();
        return true;
    }

    /// Drag-safe placement for newly spawned pickup icons.
    /// Returns the slot used or null if no room.
    public WeaponSlot PlaceNewIconDragSafe(WeaponIcon icon)
    {
        // Hard-cap: only 4 icons (or slots.Length)
        if (TotalIconCount() >= slots.Length) return null;

        // If dragging, do NOT use the origin slot of the dragged icon.
        WeaponSlot origin = DragBus.IsDragging && DragBus.DraggedIcon ? DragBus.DraggedIcon.originalSlot : null;

        // Prefer the first free slot that is NOT the origin (when dragging)
        WeaponSlot target = null;
        for (int i = 0; i < slots.Length; i++)
        {
            var s = slots[i];
            if (!s) continue;
            if (s.transform.childCount == 0 && s != origin) { target = s; break; }
        }

        // If every free slot is the origin (possible with 1 free slot), either:
        //  - defer until drag ends, or
        //  - place at the immediate next free slot index (which equals FirstFreeIndex()) if origin is null.
        if (target == null)
        {
            if (DragBus.IsDragging) return null; // defer (optional: queue the pickup)
            int idx = FirstFreeIndex();
            if (idx >= 0) target = slots[idx];
        }

        if (target == null) return null;

        target.AcceptIcon(icon);
        UpdateSlotActiveStates();
        return target;
    }

    
    public int TotalIconCount()
    {
        int count = 0;
        foreach (var s in slots)
            if (s && s.transform.childCount > 0) count++;
        return count;
    }
    private readonly System.Collections.Generic.List<WeaponIcon> _pending = new();

    public void QueueIcon(WeaponIcon icon) { _pending.Add(icon); }

    public void TryFlushPending()
    {
        if (DragBus.IsDragging) return;
        for (int i = _pending.Count - 1; i >= 0; i--)
        {
            var icon = _pending[i];
            if (!icon) { _pending.RemoveAt(i); continue; }
            var slot = PlaceNewIconDragSafe(icon);
            if (slot != null) _pending.RemoveAt(i);
        }
    }
    public void RemoveWeaponIcon(WeaponIcon icon)
    {
        
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i].transform.childCount > 0 && slots[i].transform.GetChild(0) == icon.transform)
            {
                Destroy(icon.gameObject);

                StartCoroutine(DelayedCompact());

                return;
            }
        }
    }
    private IEnumerator DelayedCompact()
    {
        yield return null; // Wait 1 frame so icon is fully destroyed
        CompactSlots();
    }

}
