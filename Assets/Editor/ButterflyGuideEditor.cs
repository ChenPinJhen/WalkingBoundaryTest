using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[CustomEditor(typeof(ButterflyGuide))]
public sealed class ButterflyGuideEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.HelpBox("勾選 Gizmos，使用 Edit Diagonal Path 選擇編輯哪條路線，在 Scene 拖曳編號節點。X/Z 可拖出行走邊界，數值超過 ±1 表示位於邊界外；播放時也保留此位置。X/Z 隨範圍等比例限縮，Y 保持飛行高度。可在陣列中新增或刪除節點。", MessageType.Info);
        if (((ButterflyGuide)target).Boundary != null && GUILayout.Button("聚焦蝴蝶路線")) { SceneView.lastActiveSceneView?.Frame(new Bounds(((ButterflyGuide)target).Boundary.transform.position + Vector3.up, new Vector3(7f, 4f, 8f)), false); }
    }
    private void OnSceneGUI()
    {
        var guide = (ButterflyGuide)target;
        if (guide.Boundary == null) return;
        if (guide.ShowBothPaths || !guide.EditDiagonalPath) DrawPath(guide, false, !guide.EditDiagonalPath);
        if (guide.ShowBothPaths || guide.EditDiagonalPath) DrawPath(guide, true, guide.EditDiagonalPath);
    }
    private void DrawPath(ButterflyGuide guide, bool diagonal, bool editable)
    {
        var path = diagonal ? guide.DiagonalPath : guide.ExplorationPath;
        if (path == null || path.Length < 2) return;
        Handles.color = diagonal ? new Color(1f, 0.55f, 0.8f) : new Color(0.4f, 1f, 0.7f);
        Vector3[] world = new Vector3[path.Length + (diagonal ? 0 : 1)];
        for (int i = 0; i < path.Length; i++) world[i] = guide.PreviewPoint(path[i], diagonal);
        if (!diagonal) world[world.Length - 1] = world[0];
        Handles.DrawAAPolyLine(3f, world);
        for (int i = 0; i < path.Length; i++)
        {
            Handles.Label(world[i] + Vector3.up * 0.1f, (diagonal ? "斜線 " : "探索 ") + (i + 1));
            if (!editable || Application.isPlaying) continue;
            EditorGUI.BeginChangeCheck();
            Vector3 moved = Handles.PositionHandle(world[i], guide.Boundary.transform.rotation);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(guide, "Move butterfly flight waypoint");
                path[i] = guide.NormalizePreviewPoint(moved, diagonal);
                EditorUtility.SetDirty(guide); EditorSceneManager.MarkSceneDirty(guide.gameObject.scene);
            }
        }
    }
    [DrawGizmo(GizmoType.NonSelected | GizmoType.Selected)]
    private static void DrawOverview(ButterflyGuide guide, GizmoType type)
    {
        if (guide.Boundary == null || Application.isPlaying) return;
        Matrix4x4 previous = Gizmos.matrix; Gizmos.matrix = Matrix4x4.identity;
        if (guide.ShowBothPaths || !guide.EditDiagonalPath) DrawLine(guide, guide.ExplorationPath, false, Color.green);
        if (guide.ShowBothPaths || guide.EditDiagonalPath) DrawLine(guide, guide.DiagonalPath, true, Color.magenta);
        Gizmos.matrix = previous;
    }
    private static void DrawLine(ButterflyGuide guide, Vector3[] path, bool diagonal, Color color)
    {
        if (path == null || path.Length < 2) return;
        Gizmos.color = color;
        for (int i = 1; i < path.Length; i++) Gizmos.DrawLine(guide.PreviewPoint(path[i - 1], diagonal), guide.PreviewPoint(path[i], diagonal));
        if (!diagonal) Gizmos.DrawLine(guide.PreviewPoint(path[path.Length - 1], false), guide.PreviewPoint(path[0], false));
    }
}
