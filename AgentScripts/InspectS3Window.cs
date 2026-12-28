using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;
using WalkingExperience.Production;
class InspectS3Window{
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
var door=ts.Single(t=>t.name=="Door06");
var r=door.Find("Shell").GetComponent<MeshRenderer>(); var m=r.GetComponent<MeshFilter>().sharedMesh;
var vs=m.vertices.Select(v=>door.InverseTransformPoint(r.transform.TransformPoint(v))).ToArray();
for(int j=0;j<m.subMeshCount;j++){
var pts=m.GetIndices(j).Select(i=>vs[i]);
log+=r.sharedMaterials[j].name+" ";
foreach(int axis in new[]{0,1,2})log+=string.Join(",",pts.Select(v=>v[axis].ToString("F4")).Distinct().OrderBy(x=>x).Take(52))+" / ";
}
}finally{if(open)EditorSceneManager.CloseScene(sc,true);}
}return log;}}
