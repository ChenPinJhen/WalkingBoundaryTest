using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;
using WalkingExperience.Production;
class WhiteInspect{
public static string Run(){
string log="";
foreach(var name in new[]{"World_S1S2","World_S3"}){
var path="Assets/Production/Scenes/"+name+".unity";var sc=SceneManager.GetSceneByPath(path);bool open=!sc.isLoaded;if(open)sc=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
var root=sc.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<ProductionStage>(true)).Single();
var a=root.GetComponentInChildren<S1S2Atmosphere>(true);
log+=a.name+"\n";
var h=root.GetComponentInChildren<S2S3Handoff>(true);
var ex=root.GetComponentInChildren<S3Experience>(true);
if(h) log+="anchor "+h.doorAnchor.name+" "+h.doorAnchor.position+" "+h.doorAnchor.eulerAngles+"\\n";
if(ex)foreach(Transform t in ex.sequence.transform)log+=t.name+" "+t.childCount+"\\n";
foreach(var r in (h?h.doorAnchor:ex.sequence.transform).GetComponentsInChildren<Renderer>(true)){
if(!h&&(r.bounds.max.x<1.78||r.name.Contains("Clock")))continue;
log+=r.transform.parent.name+"/"+r.name+" "+r.enabled+" "+r.bounds.center+" "+r.bounds.size+" "+string.Join(",",r.sharedMaterials.Select(m=>m.name))+"\\n";
}
log+=string.Join(" ",a.doorLights.Select(d=>d.name+d.intensity+d.localOffset))+" ambient "+a.worldBrightness+" fog "+a.fogEnd+" grid "+a.modelGridBrightness;
if(open)EditorSceneManager.CloseScene(sc,true);}
return log;
}}
