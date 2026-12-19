using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[CustomEditor(typeof(WalkingModelEffect))]
public sealed class WalkingModelEffectEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var effect = (WalkingModelEffect)target;
        if (GUILayout.Button("預覽此模型並聚焦")) BoundaryModelPreview.Show(effect.gameObject, effect.Boundary, true);
        DrawDefaultInspector();
        if (effect.Mode == WalkingModelEffect.EffectMode.CurvedWalking)
            EditorGUILayout.HelpBox("以頭顯的水平前進距離計算旋轉，預設 8.9 度／公尺。負值可反轉方向。蝴蝶可一起跟著世界旋轉。", MessageType.Info);
        else
            EditorGUILayout.HelpBox("先站在綠色地板框內，再向任一邊緣走出。跨出後繼續前進會繞該邊翻轉，預設 1 公尺到 90 度；往回走會逐步回復。地板框可以用下方中心／尺寸或 Scene 控制柄校正。", MessageType.Info);
        if (Application.isPlaying)
        {
            EditorGUILayout.LabelField("累積旋轉", effect.CurrentAngle.ToString("F2") + "°");
            EditorGUILayout.LabelField("有效行走距離", effect.WalkedDistance.ToString("F2") + " m");
            if (effect.Mode == WalkingModelEffect.EffectMode.FloorToWall) EditorGUILayout.LabelField("邊緣狀態", effect.WallStarted ? "翻轉中／已上牆" : "等待跨出地板邊緣");
            if (GUILayout.Button("重設本次旋轉效果")) effect.ResetEffect();
            Repaint();
        }
    }
    private void OnSceneGUI()
    {
        var effect = (WalkingModelEffect)target;
        if (effect.Mode != WalkingModelEffect.EffectMode.FloorToWall || Application.isPlaying) return;
        serializedObject.Update();
        var center = serializedObject.FindProperty("floorCenter");
        var size = serializedObject.FindProperty("floorSize");
        EditorGUI.BeginChangeCheck();
        Vector3 moved = Handles.PositionHandle(effect.transform.TransformPoint(center.vector3Value), effect.transform.rotation);
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(effect, "Move wall-walk floor area");
            center.vector3Value = effect.transform.InverseTransformPoint(moved);
            serializedObject.ApplyModifiedProperties(); EditorSceneManager.MarkSceneDirty(effect.gameObject.scene);
        }
        Vector3[] corners = {new(-0.5f,0f,-0.5f),new(0.5f,0f,-0.5f),new(0.5f,0f,0.5f),new(-0.5f,0f,0.5f)};
        Handles.color = Color.green;
        for (int i=0;i<4;i++)
        {
            Vector3 local = center.vector3Value + new Vector3(corners[i].x*size.vector2Value.x,0f,corners[i].z*size.vector2Value.y);
            Handles.Label(effect.transform.TransformPoint(local), "地板邊緣 " + (i+1));
        }
    }
}
