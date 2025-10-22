using UnityEngine;

public enum ImpactMaterial { Flesh, Metal, Concrete, Glass, Wood, Default }

public class SurfaceTag : MonoBehaviour
{
    public ImpactMaterial type = ImpactMaterial.Default;
}
