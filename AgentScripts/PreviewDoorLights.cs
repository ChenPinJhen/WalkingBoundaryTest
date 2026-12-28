using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;
using WalkingExperience.Production;
class PreviewDoorLights{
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
var go=new GameObject("DoorPreview"){hideFlags=HideFlags.HideAndDontSave};
var cam=go.AddComponent<Camera>();cam.nearClipPlane=.015f;cam.fieldOfView=72;cam.stereoTargetEye=StereoTargetEyeMask.None;
var rt=RenderTexture.GetTemporary(400,520,24);var old=RenderTexture.active;
var tex=new Texture2D(400,520,TextureFormat.RGB24,false);
try{
a.Apply();
foreach(var d in a.doorLights){
if(d.anchor.name=="Door05"||!d.anchor.gameObject.activeInHierarchy)continue;
var dir=d.anchor.forward*(d.anchor.name=="Door07"?-1:1);
go.transform.position=d.anchor.position+Vector3.up*1.01f-dir*1.58f;
go.transform.rotation=Quaternion.LookRotation(dir);
cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,400,520),0,0);tex.Apply();
System.IO.File.WriteAllBytes("Docs/images/Light-"+d.anchor.name+".png",tex.EncodeToPNG());log+=d.name;
}
}finally{cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);Object.DestroyImmediate(go);}
if(open)EditorSceneManager.CloseScene(sc,true);}
return log;
}}
