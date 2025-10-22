using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
public enum SegmentPosition
{
    Start,
    Middle,
    End
}

public class Tile : MonoBehaviour
{
    public List<float> laneXPositions = new List<float>();
    public float laneSpacing = 2.5f; // spacing between lanes
    public SegmentPosition position; // manually set in Inspector

    public string theme; // Park, Urban, etc.
    public void ApplySurroundings(VariantType leftType, VariantType rightType)
    {
        ApplySide("Left", theme, leftType);
        ApplySide("Right", theme, rightType);
    }
    void ApplySide(string sideName, string theme, VariantType expectedType)
    {
        Transform sideParent = transform.Find($"Buildings/{sideName}");
        if (sideParent == null) return;

        List<(GameObject, VariantMetadata)> variants = new();

        foreach (Transform child in sideParent)
        {
            var tag = child.GetComponent<VariantMetadata>();
            if (tag != null && tag.theme == theme)
            {
                variants.Add((child.gameObject, tag));
            }
            child.gameObject.SetActive(false);
        }

        var selected = variants
            .Where(v => v.Item2.type == expectedType)
            .OrderBy(_ => Random.value)
            .FirstOrDefault();

        if (selected.Item1 != null)
        {
            selected.Item1.SetActive(true);
            Debug.Log($"[ApplySide] Activated {sideName} variant: {selected.Item1.name} (type={selected.Item2.type})");
        }
        else
        {
            Debug.LogWarning($"[ApplySide] No variant found for {sideName} with theme={theme} and type={expectedType}");
        }
    }


    public void GenerateLanes()
    {
        laneXPositions.Clear();

        int totalLanes = 3; // Hard lock to 3 lanes
        int centerIndex = (totalLanes - 1) / 2;

        for (int i = 0; i < totalLanes; i++)
        {
            float x = (i - centerIndex) * laneSpacing;
            laneXPositions.Add(x);
        }
    }

}


