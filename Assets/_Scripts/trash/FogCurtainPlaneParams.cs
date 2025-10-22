using UnityEngine;

[ExecuteAlways]
public class FogCurtainPlaneParams : MonoBehaviour
{
    [Range(0f, 5f)] public float revealWidth = 1.5f;
    public bool invertNormal = false;

    public string planePosProp = "_FogPlanePos";
    public string planeNormalProp = "_FogPlaneNormal";
    public string revealWidthProp = "_FogRevealWidth";

    void LateUpdate()
    {
        var pos = transform.position;
        Vector3 n = Vector3.forward;

        var cam = Camera.main;
        if (cam) n = (cam.transform.position - pos).normalized; // from curtain -> camera
        if (invertNormal) n = -n;

        Shader.SetGlobalVector(planePosProp, new Vector4(pos.x, pos.y, pos.z, 1));
        Shader.SetGlobalVector(planeNormalProp, new Vector4(n.x, n.y, n.z, 0));
        Shader.SetGlobalFloat(revealWidthProp, Mathf.Max(0.0001f, revealWidth));
    }
}
