using UnityEngine;

[ExecuteAlways]
public class FadePlaneController : MonoBehaviour
{
    [Range(0.2f, 5f)] public float revealWidth = 1.5f; // meters of fade band
    public bool invertNormal = false; // flip if everything hides

    void LateUpdate()
    {
        var cam = Camera.main;
        var pos = transform.position;
        // normal points FROM curtain TO camera so “in front” = positive distance
        Vector3 n = cam ? (cam.transform.position - pos).normalized : transform.forward;
        if (invertNormal) n = -n;

        Shader.SetGlobalVector("_FadePlanePos", new Vector4(pos.x, pos.y, pos.z, 1));
        Shader.SetGlobalVector("_FadePlaneNormal", new Vector4(n.x, n.y, n.z, 0));
        Shader.SetGlobalFloat("_FadeRevealWidth", Mathf.Max(0.0001f, revealWidth));
    }
}
