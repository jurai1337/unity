using UnityEngine;

public static class ProgressStore
{
    public static bool IsLevelComplete(string levelId) => PlayerPrefs.GetInt($"lvl_{levelId}_done", 0) == 1;
    public static void MarkLevelComplete(string levelId) { PlayerPrefs.SetInt($"lvl_{levelId}_done", 1); PlayerPrefs.Save(); }
}
