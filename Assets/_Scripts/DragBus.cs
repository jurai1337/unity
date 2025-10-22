using UnityEngine;

public static class DragBus
{
    public static bool IsDragging;
    public static WeaponSlot LastDropSlot;  // set by WeaponSlot.OnDrop (or by AcceptIcon fallback)
    public static WeaponSlot HoverSlot;     // set by WeaponIcon.OnDrag (single highlighted candidate)
    public static WeaponIcon DraggedIcon;  

}
