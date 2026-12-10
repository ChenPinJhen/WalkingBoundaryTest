using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[CustomEditor(typeof(BoundaryModelScaler))]
public sealed class BoundaryModelScalerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var scaler = (BoundaryModelScaler)target;
        var boundary = serializedObject.FindProperty("boundary").objectReferenceValue as WalkingBoundary;
        EditorGUILayout.LabelField("Scene 模型預覽", EditorStyles.boldLabel);
        if (GUILayout.Button("預覽此模型並聚焦行走範圍"))
            BoundaryModelPreview.Show(scaler.gameObject, boundary, true);
        if (GUILayout.Button("從行走區內部查看"))
        {
            BoundaryModelPreview.Show(scaler.gameObject, boundary, false);
            BoundaryModelPreview.LookInside(boundary);
        }
        if (GUILayout.Button("聚焦整個模型"))
            BoundaryModelPreview.FrameModel(scaler.gameObject);
        if (scaler.transform.childCount > 0)
        {
            Transform content = scaler.transform.GetChild(0);
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.Vector3Field("內容初始縮放", content.localScale);
                EditorGUILayout.Vector3Field("內容初始旋轉", content.localEulerAngles);
            }
            if (GUILayout.Button("選取模型內容，檢查初始縮放與本地 XYZ"))
            {
                Selection.activeGameObject = content.gameObject;
                Tools.pivotRotation = PivotRotation.Local;
            }
        }
        EditorGUILayout.Space();
        DrawDefaultInspector();
        EditorGUILayout.HelpBox("上方可直接預覽停用中的模型。根物件的 XYZ 是行走範圍座標；匯入內容可有不同旋轉與初始縮放。編輯模式預覽不會關閉自動切換。", MessageType.Info);
    }
}

internal static class BoundaryModelPreview
{
    internal static void Show(GameObject model, WalkingBoundary boundary, bool frameWalkArea)
    {
        if (boundary == null) return;
        var sequence = boundary.GetComponent<BoundarySceneSequence>();
        if (sequence == null) return;
        int index = System.Array.IndexOf(sequence.Models, model);
        if (index < 0) return;
        Undo.RecordObject(sequence, "Preview environment model");
        foreach (var item in sequence.Models)
            if (item != null) Undo.RecordObject(item, "Preview environment model");
        if (Application.isPlaying) sequence.SelectModel(index);
        else sequence.PreviewModel(index);
        EditorUtility.SetDirty(sequence);
        foreach (var item in sequence.Models) if (item != null) EditorUtility.SetDirty(item);
        if (!Application.isPlaying) EditorSceneManager.MarkSceneDirty(model.scene);
        Selection.activeGameObject = model;
        var view = SceneView.lastActiveSceneView;
        if (view != null && frameWalkArea)
        {
            Vector3 center = boundary.transform.TransformPoint(Vector3.up * 1.2f);
            view.Frame(new Bounds(center, new Vector3(7f, 4f, 8f)), false);
        }
        SceneView.RepaintAll();
    }
    internal static void LookInside(WalkingBoundary boundary)
    {
        var view = SceneView.lastActiveSceneView;
        if (view == null || boundary == null) return;
        Quaternion rotation = boundary.transform.rotation * boundary.DiagonalRotation;
        Vector3 target = boundary.transform.TransformPoint(Vector3.up * 1.6f) + rotation * Vector3.forward * 2f;
        view.LookAt(target, rotation, 1.2f, false);
        SceneView.RepaintAll();
    }
    internal static void FrameModel(GameObject model)
    {
        var renderers = model.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0 || SceneView.lastActiveSceneView == null) return;
        Bounds bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        SceneView.lastActiveSceneView.Frame(bounds, false);
        SceneView.RepaintAll();
    }
}
