#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(MiddleLaneObstacleSpawner))]
public class MiddleLaneObstacleSpawnerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        MiddleLaneObstacleSpawner spawner = (MiddleLaneObstacleSpawner)target;

        GUILayout.Space(10);

        if (GUILayout.Button("Preview Obstacles"))
        {
            spawner.SpawnObstacles();
        }

        if (GUILayout.Button("Clear Previews"))
        {
            ClearPreviewObstacles(spawner);
        }
    }

    private void ClearPreviewObstacles(MiddleLaneObstacleSpawner spawner)
    {
        if (spawner.middleLaneSpawnPoints == null) return;

        foreach (Transform point in spawner.middleLaneSpawnPoints)
        {
            if (point == null) continue;

            for (int i = point.childCount - 1; i >= 0; i--)
            {
                Transform child = point.GetChild(i);
                if (child.name.StartsWith("Preview_"))
                {
                    DestroyImmediate(child.gameObject);
                }
            }
        }
    }
}
#endif