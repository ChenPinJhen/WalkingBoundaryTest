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
        EditorGUILayout.HelpBox("停止播放時按模型按鈕可在 Scene 預覽，不影響 Play 的自動切換。播放中手動切換會暫停自動切換。也可選模型根物件，使用它的預覽與本地 XYZ 檢查按鈕。", MessageType.Info);
        for (int i = 0; i < sequence.Models.Length; i++)
        {
            GameObject model = sequence.Models[i];
            if (model == null) continue;
            if (GUILayout.Button((sequence.CurrentModel == i ? "● " : Application.isPlaying ? "切換 " : "預覽 ") + model.name))
            {
                Undo.RecordObject(sequence, "Select environment model");
                foreach (var item in sequence.Models) if (item != null) Undo.RecordObject(item, "Select environment model");
                BoundaryModelPreview.Show(model, sequence.GetComponent<WalkingBoundary>(), true);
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
