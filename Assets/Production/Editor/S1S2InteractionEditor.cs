using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WalkingExperience.Production;

[CustomEditor(typeof(S1S2Interaction))]
public sealed class S1S2InteractionEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var guide=(S1S2Interaction)target;
        EditorGUILayout.HelpBox("在 Scene 拖曳飛舞點，可放到網格外。D1～D3 依網格觸發前進，不需要觀眾走到蝴蝶位置。D4 點等待穿門，再前往 TV。",MessageType.Info);
        EditorGUILayout.LabelField("進度",$"S1 已觸發 {guide.Contacts}/3　S2：{guide.InCorridor}　TV：{guide.TVTriggered}");
        EditorGUILayout.LabelField("限縮狀態",guide.boundary && guide.boundary.HiddenStepPending ? "等待網格隱藏後內縮" : "沒有待套用限縮");
        var b=guide.boundary;
        if(b && guide.contactWallIds.Length>1)
        {
            var wall=b.walls.Find(w=>w.id==guide.contactWallIds[1]);
            if(wall!=null)
            {
                EditorGUILayout.LabelField("D2 觸發面", $"{wall.name} ／ {wall.Length:F2} m");
                if(Application.isPlaying && b.headset)
                    EditorGUILayout.LabelField("D2 底邊距離", $"{b.DistanceToSolid(wall,b.transform.InverseTransformPoint(b.headset.position),b.CompletedSteps):F2} m ／ 觸發 {b.revealDistance:F2} m");
            }
        }
        if(Application.isPlaying)
        {
            EditorGUILayout.LabelField("目前門燈",guide.LitDoor==0?"全部啟用":$"D{guide.LitDoor}");
            Repaint();
        }
        serializedObject.Update(); DrawPropertiesExcluding(serializedObject,"m_Script","contactWallIds","explorationWallIds","corridorWallIds","d4OpeningId","tvWallId"); serializedObject.ApplyModifiedProperties();
    }
    void OnSceneGUI()
    {
        var guide=(S1S2Interaction)target;
        Handles.color=new Color(0.4f,1f,0.65f);
        for(int i=0;i<guide.flightStops.Length;i++)
        {
            var point=guide.flightStops[i];Vector3 world=guide.transform.TransformPoint(point.position);
            Handles.Label(world+Vector3.up*0.1f,point.name);
            if(i>0)Handles.DrawDottedLine(guide.transform.TransformPoint(guide.flightStops[i-1].position),world,5f);
            if(Application.isPlaying)continue;
            EditorGUI.BeginChangeCheck();Vector3 moved=Handles.PositionHandle(world,guide.transform.rotation);
            if(EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(guide,"Move S1 S2 butterfly waypoint");point.position=guide.transform.InverseTransformPoint(moved);
                EditorUtility.SetDirty(guide);PrefabUtility.RecordPrefabInstancePropertyModifications(guide);
                if(guide.gameObject.scene.IsValid())EditorSceneManager.MarkSceneDirty(guide.gameObject.scene);
            }
        }
    }
}
