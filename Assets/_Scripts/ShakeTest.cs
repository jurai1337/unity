using UnityEngine;

public class ShakeTest : MonoBehaviour
{
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F1))
        {
            var camShaker = FindObjectOfType<CameraShake>(true);
            if (camShaker) { camShaker.AddTrauma(0.8f); Debug.Log("ShakeTest: trauma 0.8"); }
            else Debug.LogWarning("ShakeTest: no CameraShake found");
        }
    }
}
