using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;
using WalkingExperience.Production;
class DoorsInfo{
public static string Run(){
string log="";
foreach(var name in new[]{"World_S3"}){
var path="Assets/Production/Scenes/"+name+".unity";var sc=SceneManager.GetSceneByPath(path);bool open=!sc.isLoaded;if(open)sc=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
var root=sc.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<ProductionStage>(true)).Single();
var a=root.GetComponentInChildren<S1S2Atmosphere>(true);
log+=a.name+"\n";
foreach(var t in root.GetComponentsInChildren<Transform>(true)){
if(System.Text.RegularExpressions.Regex.IsMatch(t.name,@"(?i)door0?[1-7]|^D[1-7]|peephole|貓眼|^Gate")){
log+=t.parent.name+"/"+t.name+" "+t.position.ToString("F3")+" "+t.eulerAngles+"\n";
if(t.name=="Door06"||t.name=="Door07")foreach(var r in t.GetComponentsInChildren<Renderer>(true).Take(20)){
var mesh=r.GetComponent<MeshFilter>()?.sharedMesh;if(!mesh)continue;
for(int i=0;i<mesh.subMeshCount;i++){var b=mesh.GetSubMesh(i).bounds;log+=r.sharedMaterials[i].name+" "+r.transform.TransformPoint(b.center).ToString("F4")+" "+r.transform.TransformVector(b.size).ToString("F4")+"\\n";}
}
}}
if(open)EditorSceneManager.CloseScene(sc,true);}
return log;
}}
