using UnityEngine;

public class FogCurtainHUD : MonoBehaviour
{
    void OnGUI()
    {
        var pos = Shader.GetGlobalVector("_FogPlanePos");
        var nrm = Shader.GetGlobalVector("_FogPlaneNormal");
        var w = Shader.GetGlobalFloat("_FogRevealWidth");
        GUI.Label(new Rect(10, 10, 600, 20), $"Plane Pos: {pos}");
        GUI.Label(new Rect(10, 30, 600, 20), $"Plane Nrm: {nrm}  Len:{new Vector3(nrm.x, nrm.y, nrm.z).magnitude:F2}");
        GUI.Label(new Rect(10, 50, 600, 20), $"Reveal Width: {w:F2}");
    }
}
