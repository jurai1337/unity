using UnityEngine;

[ExecuteAlways]
public class TileDebugDisplay : MonoBehaviour
{
    public bool show = true;
    public string tileName;
    public string tileReason;
    public string nextTileHint;
    public string leftVariantInfo;
    public string rightVariantInfo;
    public string leftSeqPhase;
    public string rightSeqPhase;
    private void OnDrawGizmos()
    {
        if (!show) return;
        Vector3 pos = transform.position + Vector3.up * 2.5f;
        string info = $"{tileName}\n{tileReason}\n{nextTileHint}\nL: {leftVariantInfo} ({leftSeqPhase})\nR: {rightVariantInfo} ({rightSeqPhase})";


        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = 14;
        style.normal.textColor = Color.yellow;

#if UNITY_EDITOR
        UnityEditor.Handles.Label(pos, info, style);
#endif
    }
}
