using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEditor.SceneManagement;
using UnityEngine;
using WalkingExperience.Production;

[CustomEditor(typeof(S2S3Handoff))]
public sealed class S2S3HandoffEditor : Editor
{
    readonly BoxBoundsHandle area=new();
    public override void OnInspectorGUI()
    {
        var h=(S2S3Handoff)target;
        EditorGUILayout.HelpBox("頭顯進入黃色區域、超過 Minimum Entry Depth 並連續停留 Entry Hold Seconds 後才關門。關門時退回 Reopen Distance 內會重開；以頭顯位置預留身體緩衝，不是全身追蹤。白房等待在 S3 Experience 調整。",MessageType.Info);
        if(Application.isPlaying){EditorGUILayout.LabelField("深入門後／停留",$"{h.HeadDepth:F2}m ／ {h.EntryHoldProgress:F2}s");Repaint();}
        DrawDefaultInspector();
    }
    void OnSceneGUI()
    {
        var h=(S2S3Handoff)target;if(!h.doorAnchor||Application.isPlaying)return;
        using(new Handles.DrawingScope(Color.yellow,h.doorAnchor.localToWorldMatrix))
        {
            area.center=h.entryArea.center;area.size=h.entryArea.size;EditorGUI.BeginChangeCheck();area.DrawHandle();
            if(EditorGUI.EndChangeCheck()){Undo.RecordObject(h,"Edit white room entry volume");h.entryArea=new Bounds(area.center,area.size);EditorUtility.SetDirty(h);EditorSceneManager.MarkSceneDirty(h.gameObject.scene);}
            Handles.color=Color.green;Handles.DrawWireCube(new Vector3(h.entryArea.center.x,h.entryArea.center.y,h.minimumEntryDepth),new Vector3(h.entryArea.size.x,h.entryArea.size.y,.01f));
            Handles.Label(new Vector3(h.entryArea.min.x,h.entryArea.max.y,h.minimumEntryDepth),$"關門深度 {h.minimumEntryDepth:F2}m，停留 {h.entryHoldSeconds:F2}s");
            Handles.color=new Color(1f,.4f,.3f);Handles.DrawWireCube(new Vector3(h.entryArea.center.x,h.entryArea.center.y,h.reopenDistance),new Vector3(h.entryArea.size.x,h.entryArea.size.y,.01f));
            Handles.Label(new Vector3(h.entryArea.min.x,h.entryArea.max.y,h.reopenDistance),$"退回 {h.reopenDistance:F2}m 內重開");
        }
    }
}
