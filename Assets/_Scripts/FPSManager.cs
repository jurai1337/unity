using UnityEngine;

public class FPSManager : MonoBehaviour
{
    // A value of -1 indicates the platform's default frame rate.
    // Use an integer greater than 0 to set a specific target FPS.
    public int targetFPS = 60;

    void Awake()
    {
        // Disable VSync to allow Application.targetFrameRate to function on desktop platforms.
        // VSync will override targetFrameRate if it is enabled.
        QualitySettings.vSyncCount = 0;

        // Set the target frame rate.
        Application.targetFrameRate = targetFPS;
    }
}
