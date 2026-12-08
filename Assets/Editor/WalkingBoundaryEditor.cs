using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[CustomEditor(typeof(WalkingBoundary))]
public sealed class WalkingBoundaryEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        WalkingBoundary boundary = (WalkingBoundary)target;
        serializedObject.Update();
        if (serializedObject.FindProperty("route").intValue != (int)WalkingBoundary.Route.Hybrid) return;
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("目前階段", boundary.IsDiagonal ? "對角斜直線限縮" : "5 × 6 自由探索");
        if (Application.isPlaying)
        {
            EditorGUILayout.LabelField("已觸發四面網格", boundary.VisitedEdgeCount + " / 4");
            string[] names = { "左", "右", "下", "上" };
            using (new EditorGUI.DisabledScope(true))
                for (int i = 0; i < 4; i++) EditorGUILayout.Toggle(names[i], (boundary.VisitedEdgesMask & (1 << i)) != 0);
            if (boundary.DiagonalPending) EditorGUILayout.HelpBox("四面已完成。跟著蝴蝶走入斜線走廊後自動切換。", MessageType.Info);
        }
        if (GUILayout.Button(boundary.IsDiagonal ? "重設為自由探索" : "手動切換至對角斜直線"))
        {
            Undo.RecordObject(boundary, "Switch walking route");
            boundary.SetHybridDiagonal(!boundary.IsDiagonal);
            EditorUtility.SetDirty(boundary);
            if (!Application.isPlaying) EditorSceneManager.MarkSceneDirty(boundary.gameObject.scene);
            SceneView.RepaintAll();
        }
        if (Application.isPlaying && GUILayout.Button("回到左下角出生點")) boundary.PlaceParticipantAtSpawn();
        if (Application.isPlaying) Repaint();
    }
}
