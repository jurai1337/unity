using UnityEngine;

public class LevelBootstrapper : MonoBehaviour
{
    [Header("Pick a level here while there's no main menu")]
    public LevelSO levelToPlay;

    [Header("Refs")]
    public ObjectiveManager objectiveManager;

    float _elapsed;

    void Awake()
    {
        if (!objectiveManager) objectiveManager = FindFirstObjectByType<ObjectiveManager>();
        objectiveManager.BeginLevel(levelToPlay);

        // Optional: hook pass event
        objectiveManager.OnLevelPassed += () => {
            Debug.Log($"LEVEL PASSED: {levelToPlay.displayName}");
            // TODO: trigger win UI, save, fade, etc.
        };
    }

    void Update()
    {
        _elapsed += Time.deltaTime;
        GameEvents.RunTimeTick(_elapsed);   // feed survive objective
    }
}
