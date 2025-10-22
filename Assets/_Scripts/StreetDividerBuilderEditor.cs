using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(StreetDividerBuilder))]
public class StreetDividerBuilderEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        StreetDividerBuilder builder = (StreetDividerBuilder)target;

        GUILayout.Space(10);
        if (GUILayout.Button("Build Divider"))
        {
            builder.BuildDivider();
        }
    }
}
