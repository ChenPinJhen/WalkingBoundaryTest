using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;
using WalkingExperience.Production;
class SetupDoorLights{
public static string Run(){
string log="";
foreach(var name in new[]{"World_S1S2","World_S3"}){
var path="Assets/Production/Scenes/"+name+".unity";var sc=SceneManager.GetSceneByPath(path);bool open=!sc.isLoaded;if(open)sc=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
var root=sc.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<ProductionStage>(true)).Single();
var a=root.GetComponentInChildren<S1S2Atmosphere>(true);
log+=a.name+"\n";
bool pink=name=="World_S3";
var ids=pink?new[]{"Door05","Door06","Door07"}:new[]{"D1","D2","D3","D4","D5"};
var ts=root.GetComponentsInChildren<Transform>(true);
if(a.doorLights.All(d=>d.slot==0)){
Undo.RecordObject(a,"Configure door lights");
a.doorLights=ids.Select(id=>new S1S2Atmosphere.DoorLight{
slot=System.Array.IndexOf(ids,id)+(pink?5:0),name=id+" 門後光",anchor=ts.Single(t=>t.name==id),
localOffset=id=="Door05"?new Vector3(.38f,1,0):new Vector3(0,1,id=="Door07"?-.38f:.38f),
color=id=="D2"||id=="Door06"?new Color(.48f,.82f,1):id=="D5"||id=="Door05"?new Color(.85f,.91f,1):new Color(1,.68f,.4f)
}).ToArray();
EditorUtility.SetDirty(a);
if(PrefabUtility.IsPartOfPrefabInstance(a))PrefabUtility.RecordPrefabInstancePropertyModifications(a);
EditorSceneManager.MarkSceneDirty(sc);
if(!EditorSceneManager.SaveScene(sc))throw new System.Exception("Save failed");
}
a.Apply();log+=string.Join(",",a.doorLights.Select(d=>d.anchor.name))+"\\n";
if(open)EditorSceneManager.CloseScene(sc,true);}
return log;
}}
