using UnityEngine;

public enum VehicleCategory { Sedan, Van, Bus } // add more if you want
public enum SlotAnchor { Center, FrontAligned, BackAligned }

public class VehicleFootprint : MonoBehaviour
{
    [Header("Semantic")]
    public VehicleCategory category = VehicleCategory.Sedan;

    [Header("Dimensions (world)")]
    public float length = 3.5f;
    public float width = 1.8f;

    [Header("Spawn-point consumption")]
    public int slots = 1;          // Bus typically 2 (or 3)

    [Header("Padding")]
    public float extraFront = 0.25f;
    public float extraBack = 0.20f;
    [Header("How to consume spawn points")]
    public SlotAnchor slotAnchor = SlotAnchor.Center;
}
