using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WalkingExperience.Production;

[CustomEditor(typeof(ProductionSceneFlow))]
public sealed class ProductionSceneFlowEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var flow = (ProductionSceneFlow)target;
        EditorGUILayout.LabelField("製作版換場控制", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Play 後按下方章節按鈕。下一場會先預載，換場以短淡出交接，頭顯 Rig 持續存在。S2→S3 使用關門定位交接；S3 可走牆與蹲下穿洞，鑽出洞穴後進入 S4 第一間。", MessageType.Info);
        EditorGUILayout.LabelField("目前章節", flow.CurrentIndex >= 0 ? flow.chapters[flow.CurrentIndex].name : "準備中");
        EditorGUILayout.LabelField("下一場已預載", flow.ReadyNextIndex >= 0 ? flow.chapters[flow.ReadyNextIndex].name : "尚未完成／最後一場");
        EditorGUILayout.LabelField("換場中", flow.Busy ? "是" : "否");
        if (!string.IsNullOrEmpty(flow.LastError)) EditorGUILayout.HelpBox(flow.LastError, MessageType.Error);
        using (new EditorGUI.DisabledScope(!Application.isPlaying || flow.Busy))
            for (int i = 0; i < flow.chapters.Length; i++) if (GUILayout.Button("切換至 " + flow.chapters[i].name)) flow.GoTo(i);
        EditorGUILayout.LabelField("上次使用預載", flow.LastSwitchWasPreloaded ? "是" : "否");
        EditorGUILayout.LabelField("內容啟用耗時", $"{flow.LastActivationMilliseconds:F2} ms");
        EditorGUILayout.LabelField("整段轉場（含淡出入）", $"{flow.LastTransitionSeconds:F2} s");
        DrawDefaultInspector();
        if (Application.isPlaying) Repaint();
    }
    [MenuItem("Tools/Walking Experience/開啟製作版與 S1S2 編輯場景")]
    public static void OpenProduction()
    {
        if (Application.isPlaying) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene("Assets/Production/Scenes/ProductionCore.unity");
        var world = EditorSceneManager.OpenScene("Assets/Production/Scenes/World_S1S2.unity", OpenSceneMode.Additive);
        UnityEngine.SceneManagement.SceneManager.SetActiveScene(world);
        foreach (var root in world.GetRootGameObjects())
        { var b = root.GetComponentInChildren<EditableBoundary>(true); if (b) { Selection.activeGameObject = b.gameObject; break; } }
    }
}
