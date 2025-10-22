using System.Collections.Generic;
using UnityEngine;

public class ObjectiveManager : MonoBehaviour
{
    public LevelSO level;                                    // assign at runtime by bootstrapper
    public List<ObjectiveRuntime> Active { get; private set; } = new();
    public int CompletedCount { get; private set; }
    public bool LevelPassed { get; private set; }

    public System.Action<ObjectiveRuntime> OnObjectiveProgress;
    public System.Action<ObjectiveRuntime> OnObjectiveCompleted;
    public System.Action OnLevelPassed;

    int requiredCount;

    public void BeginLevel(LevelSO lvl)
    {
        level = lvl;
        CompletedCount = 0; LevelPassed = false;
        requiredCount = (lvl.requiredObjectives <= 0 || lvl.requiredObjectives > lvl.objectives.Length)
            ? (lvl.objectives?.Length ?? 0)
            : lvl.requiredObjectives;

        // create runtimes
        Active.Clear();
        if (lvl.objectives != null)
        {
            foreach (var so in lvl.objectives)
            {
                if (!so) continue;
                var rt = so.CreateRuntime();
                rt.OnProgress += (o) => OnObjectiveProgress?.Invoke(o);
                rt.OnCompleted += HandleObjectiveCompleted;
                Active.Add(rt);
            }
        }
        // start listening
        foreach (var rt in Active) rt.Begin();
    }

    public void EndLevel()
    {
        foreach (var rt in Active) rt.End();
        Active.Clear();
    }

    void HandleObjectiveCompleted(ObjectiveRuntime o)
    {
        CompletedCount++;
        OnObjectiveCompleted?.Invoke(o);
        if (!LevelPassed && CompletedCount >= requiredCount)
        {
            LevelPassed = true;
            OnLevelPassed?.Invoke();
            // you can EndLevel() here or wait for fade out / celebration, etc.
        }
    }
}
