using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;
using WalkingExperience.Production;
class S3WindowPreset{
public static string Run(){
string log="";
foreach(var name in new[]{"World_S3"}){
var path="Assets/Production/Scenes/"+name+".unity";var sc=SceneManager.GetSceneByPath(path);bool open=!sc.isLoaded;if(open)sc=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
var root=sc.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<ProductionStage>(true)).Single();
var a=root.GetComponentInChildren<S1S2Atmosphere>(true);
log+=a.name+"\n";
bool pink=name=="World_S3";
var ids=pink?new[]{"Door05","Door06","Door07"}:new[]{"D1","D2","D3","D4","D5"};
var ts=root.GetComponentsInChildren<Transform>(true);
try{
Undo.RecordObject(a,"Warm S3 hall");
foreach(var d in a.doorLights){
if(d.slot==6){
 d.color=new Color(1,.79f,.71f);d.intensity=1.24f;d.range=2.9f;d.seamGlow=2.5f;
}
if(d.slot==7){
 d.color=new Color(1,.70f,.46f);d.intensity=.65f;d.range=2.5f;d.seamGlow=4f;
}}
EditorUtility.SetDirty(a);EditorSceneManager.MarkSceneDirty(sc);EditorSceneManager.SaveScene(sc);
}finally{if(open)EditorSceneManager.CloseScene(sc,true);}
}return log;}}
