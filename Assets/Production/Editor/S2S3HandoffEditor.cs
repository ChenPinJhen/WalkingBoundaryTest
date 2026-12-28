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
        EditorGUILayout.HelpBox("黃色區域為完全進入白房的判定。進入後關 5 號門，在門關閉時交接 S3。等待秒數在 S3 Content 的 S3 Experience 調整。",MessageType.Info);
        DrawDefaultInspector();
    }
    void OnSceneGUI()
    {
        var h=(S2S3Handoff)target;if(!h.doorAnchor||Application.isPlaying)return;
        using(new Handles.DrawingScope(Color.yellow,h.doorAnchor.localToWorldMatrix))
        {
            area.center=h.entryArea.center;area.size=h.entryArea.size;EditorGUI.BeginChangeCheck();area.DrawHandle();
            if(EditorGUI.EndChangeCheck()){Undo.RecordObject(h,"Edit white room entry volume");h.entryArea=new Bounds(area.center,area.size);EditorUtility.SetDirty(h);EditorSceneManager.MarkSceneDirty(h.gameObject.scene);}
        }
    }
}
