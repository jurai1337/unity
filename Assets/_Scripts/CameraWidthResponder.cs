using UnityEngine;

public class CameraWidthResponder : MonoBehaviour
{
    public CinematicCameraController controller;
    [Tooltip("Anything strictly below this is treated as 'narrow'.")]
    public float narrowThreshold = 2.2f;

    void OnEnable() => EndlessLevelGenerator.OnLaneWidthChanged += OnWidth;
    void OnDisable() => EndlessLevelGenerator.OnLaneWidthChanged -= OnWidth;

    void Start()
    {
        // if the generator already decided a width before we enabled, sync once
        var gen = FindObjectOfType<EndlessLevelGenerator>();
        if (gen != null) OnWidth(gen.CurrentLaneWidth); // or expose a getter for current width
    }
    public void SetNarrow(bool narrow)
    {
        if (controller) controller.SetNarrowMode(narrow);
    }

    void OnWidth(float w)
    {
        // Route width changes (from triggers or anywhere) to the camera smoothly
        SetNarrow(w < narrowThreshold);
    }
}
