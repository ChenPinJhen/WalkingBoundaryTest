using UnityEditor;
using UnityEngine;
using WalkingExperience.Production;
using System.Linq;

[CustomEditor(typeof(S1S2Atmosphere))]
public sealed class DoorLightingEditor : Editor
{
    S1S2Atmosphere Stage => (S1S2Atmosphere)target;
    int selected=-1;
    bool showAll;
    readonly bool[] expanded=new bool[8];
    void OnEnable()
    {
        if(Stage.doorLights.Length>0)expanded[Stage.doorLights[0].slot]=true;
    }
    void Refresh()
    {
        Stage.Apply();
        SceneView.RepaintAll();
        Repaint();
    }
    void Save()
    {
        if(serializedObject.ApplyModifiedProperties())Refresh();
    }
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject,"doorLights","m_Script");
        Save();
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Door Lights  每扇門最多 4 盞",EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("點「定位」選燈並移到 Scene 中心。拖箭頭移動，拖球面上的控制點改半徑。衰減越大，光越集中。最後一盞可取消勾選。",MessageType.Info);
        EditorGUI.BeginChangeCheck();
        showAll=EditorGUILayout.ToggleLeft("顯示全部燈光範圍",showAll);
        if(EditorGUI.EndChangeCheck())SceneView.RepaintAll();
        var lights=Stage.doorLights;
        var array=serializedObject.FindProperty("doorLights");
        for(int slot=0;slot<8;slot++)
        {
            var ids=Enumerable.Range(0,lights.Length).Where(i=>lights[i].slot==slot).ToArray();
            if(ids.Length==0)continue;
            int number=slot<5?slot+1:slot;
            expanded[slot]=EditorGUILayout.Foldout(expanded[slot],$"D{number}     {ids.Length}/4",true);
            if(!expanded[slot])continue;
            foreach(int i in ids)
            {
                var item=array.GetArrayElementAtIndex(i);
                SerializedProperty P(string key)=>item.FindPropertyRelative(key);
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.BeginHorizontal();
                var off=P("disabled");
                off.boolValue=!EditorGUILayout.Toggle(!off.boolValue,GUILayout.Width(18));
                item.isExpanded=EditorGUILayout.Foldout(item.isExpanded,P("name").stringValue,true);
                if(GUILayout.Button(selected==i?"編輯中":"定位",GUILayout.Width(60)))
                {
                    selected=i;
                    item.isExpanded=true;
                    var d=lights[i];
                    if(d.anchor && SceneView.lastActiveSceneView)
                        SceneView.lastActiveSceneView.Frame(new Bounds(d.anchor.TransformPoint(d.localOffset),Vector3.one*Mathf.Clamp(d.range,1,4)),false);
                    SceneView.RepaintAll();
                }
                EditorGUILayout.EndHorizontal();
                if(item.isExpanded)
                {
                    EditorGUILayout.PropertyField(P("name"));
                    using(new EditorGUI.DisabledScope(true))EditorGUILayout.PropertyField(P("anchor"));
                    EditorGUILayout.PropertyField(P("localOffset"));
                    EditorGUILayout.PropertyField(P("color"));
                    EditorGUILayout.PropertyField(P("intensity"));
                    EditorGUILayout.PropertyField(P("range"));
                    EditorGUILayout.PropertyField(P("falloff"),new GUIContent("Falloff 衰減"));
                    if(slot>=6)EditorGUILayout.PropertyField(P("seamGlow"));
                    using(new EditorGUI.DisabledScope(ids.Length<=1))
                    if(GUILayout.Button("移除此燈"))
                    {
                        array.DeleteArrayElementAtIndex(i);
                        selected=-1;
                        Save();
                        GUIUtility.ExitGUI();
                    }
                }
                EditorGUILayout.EndVertical();
            }
            using(new EditorGUI.DisabledScope(ids.Length>=S1S2Atmosphere.LightsPerDoor))
            if(GUILayout.Button($"+ 新增 D{number} 燈光"))
            {
                Save();
                Undo.RecordObject(Stage,"新增門燈");
                var d=new S1S2Atmosphere.DoorLight{slot=slot,anchor=lights[ids[0]].anchor,name=$"D{number} 補光 {ids.Length+1}",seamGlow=0};
                if(slot==5)d.localOffset=new Vector3(.38f,1,0);
                else if(slot==7)d.localOffset.z=-.38f;
                selected=lights.Length;
                Stage.doorLights=lights.Append(d).ToArray();
                PrefabUtility.RecordPrefabInstancePropertyModifications(Stage);
                EditorUtility.SetDirty(Stage);
                serializedObject.Update();
                serializedObject.FindProperty("doorLights").GetArrayElementAtIndex(selected).isExpanded=true;
                Refresh();
                GUIUtility.ExitGUI();
            }
        }
        Save();
    }
    void OnSceneGUI()
    {
        var lights=Stage.doorLights;
        for(int i=0;i<lights.Length;i++)
        {
            var d=lights[i];
            if(!d.anchor)continue;
            var p=d.anchor.TransformPoint(d.localOffset);
            var size=HandleUtility.GetHandleSize(p)*.09f;
            using(new Handles.DrawingScope(d.disabled?Color.gray:d.color))
            {
                if(i!=selected)
                {
                    if(Handles.Button(p,Quaternion.identity,size,size*1.4f,Handles.SphereHandleCap))
                    {selected=i;expanded[d.slot]=true;Repaint();}
                    if(!showAll)continue;
                    Handles.DrawWireDisc(p,Vector3.up,d.range);
                    Handles.DrawWireDisc(p,Vector3.right,d.range);
                    Handles.DrawWireDisc(p,Vector3.forward,d.range);
                }
                Handles.Label(p+Vector3.up*size*2,$"{d.name}  {d.range:F2} m");
                if(i!=selected)continue;
                EditorGUI.BeginChangeCheck();
                var pos=Handles.PositionHandle(p,d.anchor.rotation);
                var radius=Handles.RadiusHandle(Quaternion.identity,p,d.range);
                if(EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(Stage,"移動門燈或調整範圍");
                    d.localOffset=d.anchor.InverseTransformPoint(pos);
                    d.range=Mathf.Clamp(radius,.1f,5);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(Stage);
                    EditorUtility.SetDirty(Stage);
                    Refresh();
                }
            }
        }
    }
}
