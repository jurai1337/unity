using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
public class WeaponIcon : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler,
    IPointerEnterHandler, IPointerExitHandler
{
    // --- References & Config ---
    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    public Image background;
    [SerializeField] float snapRadiusPixels = 80f; // max distance to “snap” to a slot
    RectTransform panelRect;
    [System.Serializable]
    public struct WeaponVisual
    {
        public string weaponId;              // Identifier for this weapon (e.g., "pistol", "rifle")
        public GameObject visualObject;      // The object that represents the icon visually
        public WeaponData weaponData;        // Reference to ScriptableObject holding data for this weapon
    }

    public List<WeaponVisual> visuals;       // List of all visuals this icon can show (multi-weapon icon setup)

    public string currentWeaponId;          // Currently selected weapon ID in this icon
    public string WeaponId => currentWeaponId; // Public getter

    private Vector2 originalPosition;
    private Transform originalParent;
    public TextMeshProUGUI ammoText;
    private Color originalColor;
    public Color hoverColor = new Color(1f, 1f, 1f, 0.75f);
    public Color dragColor = Color.yellow;
    [HideInInspector] public WeaponSlot originalSlot; // Stores slot we dragged from
    [HideInInspector] public int currentAmmo;         // Local ammo count (stored per icon)
    public float dragScale = 1.2f;
    private Vector3 originalScale;

    // --- Initialization ---
    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        originalColor = background.color;
        originalScale = transform.localScale;
    }  

    // --- Hover Effects ---
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!canvasGroup.interactable) return;
        background.color = hoverColor;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!canvasGroup.interactable) return;
        background.color = originalColor;
    }
 

    // --- Begin Dragging ---

    public void OnBeginDrag(PointerEventData eventData)
    {
        DragBus.IsDragging = true;
        DragBus.LastDropSlot = null;
        DragBus.HoverSlot = null;

        panelRect = FindAnyObjectByType<WeaponSlotPanelController>()?.GetComponent<RectTransform>();

        originalParent = transform.parent;
        originalSlot = originalParent ? originalParent.GetComponent<WeaponSlot>() : null;
        originalPosition = rectTransform.anchoredPosition;

        // Let slots receive raycasts while dragging
        canvasGroup.blocksRaycasts = false;

        // Lift: put the icon under top canvas so it doesn't block raycasts
        transform.SetParent(transform.root, true);
        FindAnyObjectByType<WeaponSlotPanelController>()?.UpdateSlotActiveStates();

        background.color = dragColor;
        transform.localScale = originalScale * dragScale;
        DragBus.DraggedIcon = this;
    }


    // --- During Drag ---
    public void OnDrag(PointerEventData eventData)
    {
        rectTransform.position = eventData.position;

        var panel = FindAnyObjectByType<WeaponSlotPanelController>();
        var slots = panel ? panel.GetComponentsInChildren<WeaponSlot>(true) : null;

        WeaponSlot best = null;
        float bestDist = float.MaxValue;
        float maxSqr = snapRadiusPixels * snapRadiusPixels;
        Vector2 iconCenter = rectTransform.position;

        if (slots != null)
        {
            foreach (var s in slots)
            {
                if (!s) continue;
                //  Use controller rule, not visual isActive, to decide drop-allowed
                if (!panel.IsSlotDropAllowed(s)) continue;

                var rt = s.GetComponent<RectTransform>();
                Vector2 slotCenter = RectTransformUtility.WorldToScreenPoint(null, rt.position);
                float d = (slotCenter - iconCenter).sqrMagnitude;
                if (d <= maxSqr && d < bestDist)
                {
                    bestDist = d;
                    best = s;
                    if (!panel.IsSlotDropAllowed(s)) continue;
                }
            }

            // paint exactly one allowed slot
            foreach (var s in slots)
            {
                var img = s.GetComponent<UnityEngine.UI.Image>();
                if (!img) continue;
                img.color = (s == best) ? Color.green : (s.transform.childCount > 0 ? Color.white : Color.gray);
            }
        }

        DragBus.HoverSlot = best;
        background.color = best ? dragColor : Color.red;
    }



    // --- End Drag ---
    public void OnEndDrag(PointerEventData eventData)
    {
        var controller = FindAnyObjectByType<WeaponSlotPanelController>();
        var weaponSystem = FindAnyObjectByType<PlayerWeaponSystem>();

        // Strict outside check — ignore HoverSlot entirely
        bool pointerInsidePanel = false;
        if (panelRect)
            pointerInsidePanel = RectTransformUtility.RectangleContainsScreenPoint(panelRect, eventData.position, null);

        if (DragBus.LastDropSlot != null)
        {
            // Landed on a slot; OnDrop/AcceptIcon already reparented us.
            background.color = originalColor;
            transform.localScale = originalScale;
            DragBus.DraggedIcon = null;
        }
        else if (!pointerInsidePanel)
        {
            // DISCARD OUTSIDE PANEL
            string id = GetActiveWeaponId();
            bool isEquipped = weaponSystem && !string.IsNullOrEmpty(id) && weaponSystem.CurrentWeaponId == id;
            int count = controller ? controller.TotalIconCount() : 0;
            bool lastIcon = count <= 1;

            if (weaponSystem)
            {
                if (isEquipped) weaponSystem.DisposeCurrentWeaponWithThrow();
                else if (lastIcon) weaponSystem.ThrowPropFromPlayer(id);
            }

            //  clear drag state BEFORE compaction so the compactor doesn't early-return
            canvasGroup.blocksRaycasts = true;
            DragBus.LastDropSlot = null;
            DragBus.HoverSlot = null;
            DragBus.IsDragging = false;
            DragBus.DraggedIcon = null;     // add this line in your file (you weren’t setting it)

            if (controller)
            {
                controller.CompactSlotsAfterRemoving(this);  // reflow now works
                Destroy(gameObject);
                controller.UpdateSlotActiveStates();
            }
            else
            {
                Destroy(gameObject);
            }
            DragBus.DraggedIcon = null;
            return;
        }


        else
        {
            // ==== INSIDE PANEL BUT NO VALID SLOT -> SNAP BACK ====
            if (originalSlot != null)
            {
                originalSlot.AcceptIcon(this); // puts it back and fixes bookkeeping
            }
            else
            {
                // Fallback: restore parent/position
                transform.SetParent(originalParent, false);
                rectTransform.anchoredPosition = originalPosition;
            }
            background.color = originalColor;
            transform.localScale = originalScale;
            DragBus.DraggedIcon = null;
        }

        // clear highlights
        var panel = FindAnyObjectByType<WeaponSlotPanelController>();
        if (panel)
            foreach (var s in panel.GetComponentsInChildren<WeaponSlot>(true))
            {
                var img = s.GetComponent<UnityEngine.UI.Image>();
                if (img) img.color = s.isActive ? Color.white : Color.gray;
            }

        canvasGroup.blocksRaycasts = true;
        DragBus.LastDropSlot = null;
        DragBus.HoverSlot = null;
        DragBus.IsDragging = false;
        DragBus.DraggedIcon = null;
        FindAnyObjectByType<WeaponSlotPanelController>()?.UpdateSlotActiveStates();
        panel.TryFlushPending();
    }


    // --- Icon Setup / Visual Updates ---
    public void SetWeaponVisual(string id)
    {
        currentWeaponId = id;

        foreach (var vis in visuals)
            vis.visualObject.SetActive(vis.weaponId == id);
    }

    public void SetIcon(Sprite sprite)
    {
        if (background != null)
            background.sprite = sprite;
    }

    public void UpdateVisual()
    {
        foreach (var visual in visuals)
            visual.visualObject.SetActive(visual.weaponId == currentWeaponId);
    }

    public void UpdateAmmoUI()
    {
        ammoText.text = currentAmmo.ToString();
    }

    public void SetAmmo(int count)
    {
        currentAmmo = count;
        UpdateAmmoUI();
    }

    // Called when creating the icon or picking up a weapon
    public void SetWeapon(string weaponId, int ammoAmount)
    {
        currentWeaponId = weaponId;
        currentAmmo = ammoAmount;

        UpdateVisual();
        UpdateAmmoUI();
    }

    public void UseAmmo(int amount)
    {
        currentAmmo -= amount;
        if (currentAmmo < 0) currentAmmo = 0;
        UpdateAmmoUI();
    }

    public string GetActiveWeaponId()
    {
        foreach (var visual in visuals)
        {
            if (visual.visualObject.activeSelf)
                return visual.weaponId;
        }

        return null;
    }

    public WeaponData GetWeaponData()
    {
        foreach (var visual in visuals)
        {
            if (visual.weaponId == currentWeaponId)
                return visual.weaponData;
        }

        Debug.LogWarning($"WeaponData for {currentWeaponId} not found!");
        return null;
    }

    public bool IsEmpty()
    {
        return currentAmmo <= 0;
    }

    // --- Equip Logic ---
    public void CheckIfInSlotZeroAndEquip()
    {
        var parent = transform.parent;
        if (parent == null) return;

        if (parent.GetSiblingIndex() == 0)
        {
            var weaponSystem = FindObjectOfType<PlayerWeaponSystem>();
            string id = GetActiveWeaponId();
            if (weaponSystem && !string.IsNullOrEmpty(id))
                weaponSystem.EquipWeaponById(id);
        }
    }

    // --- Utility ---
    private Rect GetWorldRect(RectTransform rt)
    {
        Vector3[] corners = new Vector3[4];
        rt.GetWorldCorners(corners);
        return new Rect(corners[0], corners[2] - corners[0]);
    }

    private Transform FindSlotUnderPosition(Vector2 screenPosition)
    {
        foreach (var slot in GameObject.FindGameObjectsWithTag("Slot"))
        {
            RectTransform rt = slot.GetComponent<RectTransform>();
            if (RectTransformUtility.RectangleContainsScreenPoint(rt, screenPosition, null))
            {
                return slot.transform;
            }
        }

        return null;
    }

    private Transform FindClosestSlot(Vector2 screenPosition, out bool isActiveSlot)
    {
        foreach (var slot in GameObject.FindGameObjectsWithTag("Slot"))
        {
            RectTransform rt = slot.GetComponent<RectTransform>();
            if (RectTransformUtility.RectangleContainsScreenPoint(rt, screenPosition, null))
            {
                WeaponSlot ws = slot.GetComponent<WeaponSlot>();
                isActiveSlot = (ws != null && ws.isActive);
                return slot.transform;
            }
        }

        isActiveSlot = false;
        return null;
    }
}
