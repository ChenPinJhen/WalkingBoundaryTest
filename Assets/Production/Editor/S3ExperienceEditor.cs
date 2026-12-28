using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WalkingExperience.Production;

[CustomEditor(typeof(S3Experience))]
public sealed class S3ExperienceEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var s=(S3Experience)target;
        EditorGUILayout.HelpBox("白房等待 → 兩端門網格 → 蝴蝶上牆 → 行走帶動 90° → 蹲下穿洞。Scene 可拖蝴蝶路點；選取各個 S3GridPlane 可調網格與開口。",MessageType.Info);
        if(Application.isPlaying)
        {
            EditorGUILayout.LabelField("階段",s.CurrentStep.ToString());
            EditorGUILayout.LabelField("門的嘗試",$"06：{s.Door06Visited}　07：{s.Door07Visited}");
            EditorGUILayout.LabelField("旋轉／頭部高度",$"{s.RotationProgress*90f:F1}°　{(s.headset?s.HeadHeight(s.headset.position):0):F2}m　蹲下：{s.IsCrouching}");
            EditorGUILayout.HelpBox("洞口："+s.CrawlStatus,MessageType.None);
            if(GUILayout.Button("測試：直接進粉色走廊引導"))s.SetStep(S3Experience.Step.GuideDoor06);
            if(GUILayout.Button("測試：蝴蝶上牆階段"))s.SetStep(S3Experience.Step.ButterflyUpWall);
            if(GUILayout.Button("測試：開始依行走旋轉"))s.BeginRotation();
            if(GUILayout.Button("測試：直接預覽 90° 走牆／蹲洞"))s.PreviewWallWalkingInPlay();
            Repaint();
        }
        else
        {
            EditorGUI.BeginChangeCheck();float t=EditorGUILayout.Slider("Scene 旋轉預覽",s.previewProgress,0,1);
            if(EditorGUI.EndChangeCheck()){s.PreviewRotation(t);SceneView.RepaintAll();}
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button("原始房間")){s.ResetPose();SceneView.RepaintAll();}
                if(GUILayout.Button("90° 與洞口")){s.PreviewRotation(1);SceneView.RepaintAll();}
            }
            EditorGUILayout.HelpBox("預覽時可選其他物件編輯。儲存場景或開始 Play 前會自動還原模型姿勢，避免把測試角度存成出生狀態。",MessageType.None);
        }
        DrawDefaultInspector();
    }
    void OnSceneGUI()
    {
        var s=(S3Experience)target;
        var points=new[]{s.whiteRoomPoint,s.hallEntryPoint,s.door06Point,s.door07Point,s.wallApproachPoint,s.wallRisePoint,s.crawlPoint,s.tunnelPoint};
        Handles.color=new Color(.3f,1f,.75f);
        Transform previous=null;
        foreach(var point in points)
        {
            if(!point)continue;Handles.Label(point.position+Vector3.up*.08f,point.name);
            if(previous)Handles.DrawDottedLine(previous.position,point.position,5f);previous=point;
            if(Application.isPlaying)continue;
            EditorGUI.BeginChangeCheck();Vector3 p=Handles.PositionHandle(point.position,s.worldRoot?s.worldRoot.rotation:Quaternion.identity);
            if(EditorGUI.EndChangeCheck()){Undo.RecordObject(point,"Move S3 butterfly point");point.position=p;EditorUtility.SetDirty(point);EditorSceneManager.MarkSceneDirty(point.gameObject.scene);}
        }
        Handles.color=new Color(.2f,.6f,1f);using(new Handles.DrawingScope(s.transform.localToWorldMatrix))Handles.DrawWireCube(new Vector3(0,s.floorHeight,0),new Vector3(5,.01f,6));
    }
    [MenuItem("Tools/Walking Experience/開啟 S3 與旋轉預覽")]
    public static void OpenS3()
    {
        if(Application.isPlaying)return;
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.OpenScene("Assets/Production/Scenes/ProductionCore.unity");
        var scene=EditorSceneManager.OpenScene("Assets/Production/Scenes/World_S3.unity",OpenSceneMode.Additive);
        UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
        var s=Object.FindFirstObjectByType<S3Experience>();if(s)Selection.activeGameObject=s.gameObject;
    }
}

[InitializeOnLoad]
public static class S3PreviewLifecycle
{
    static S3PreviewLifecycle()
    {
        EditorSceneManager.sceneSaving+=(scene,path)=>Reset();
        EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.ExitingEditMode)Reset();};
        AssemblyReloadEvents.beforeAssemblyReload+=Reset;
    }
    static void Reset()
    {
        if(Application.isPlaying)return;
        foreach(var s in Object.FindObjectsByType<S3Experience>(FindObjectsInactive.Include,FindObjectsSortMode.None))if(s.previewProgress!=0)s.ResetPose();
    }
}
