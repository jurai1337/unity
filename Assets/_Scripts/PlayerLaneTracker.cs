using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerLaneTracker : MonoBehaviour
{
    public int currentLane;
    public float laneWidth = 2.5f;
    public int laneCount = 5;

    PlayerWeaponSystem pws;
    int _lastLane = int.MinValue;

    void Awake()
    {
        // Cache once; if your PWS lives on a parent, use GetComponentInParent<PlayerWeaponSystem>()
        pws = GetComponent<PlayerWeaponSystem>();
    }

    void Update()
    {
        float x = transform.position.x;
        int middleLane = laneCount / 2;
        currentLane = Mathf.Clamp(Mathf.RoundToInt(x / laneWidth) + middleLane, 0, laneCount - 1);

        if (currentLane != _lastLane)
        {
            _lastLane = currentLane;
            if (pws) pws.OnLaneChanged(currentLane);
        }
    }
    void OnEnable() { EndlessLevelGenerator.OnLaneWidthChanged += w => laneWidth = w; }
    void OnDisable() { EndlessLevelGenerator.OnLaneWidthChanged -= w => laneWidth = w; }

}
