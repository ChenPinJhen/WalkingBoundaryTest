using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[CustomEditor(typeof(BoundarySceneSequence))]
public sealed class BoundarySceneSequenceEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var sequence = (BoundarySceneSequence)target;
        EditorGUILayout.HelpBox("手動點選模型後暫停自動切換；可按下方按鈕恢復。各模型根物件都有 Boundary Model Scaler，可獨立勾選 X / Y / Z。", MessageType.Info);
        for (int i = 0; i < sequence.Models.Length; i++)
        {
            GameObject model = sequence.Models[i];
            if (model == null) continue;
            if (GUILayout.Button((sequence.CurrentModel == i ? "● " : "切換 ") + model.name))
            {
                Undo.RecordObject(sequence, "Select environment model");
                foreach (var item in sequence.Models) if (item != null) Undo.RecordObject(item, "Select environment model");
                sequence.SelectModel(i);
                EditorUtility.SetDirty(sequence);
                if (!Application.isPlaying) EditorSceneManager.MarkSceneDirty(sequence.gameObject.scene);
            }
        }
        if (GUILayout.Button("恢復依限縮進度自動切換"))
        {
            Undo.RecordObject(sequence, "Resume automatic environments"); sequence.ResumeAutomatic(); EditorUtility.SetDirty(sequence);
        }
        if (Application.isPlaying) Repaint();
    }
}
