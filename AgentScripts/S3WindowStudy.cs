using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;
using WalkingExperience.Production;
class S3WindowStudy{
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
var go=new GameObject("DoorPreview"){hideFlags=HideFlags.HideAndDontSave};
var cam=go.AddComponent<Camera>();cam.nearClipPlane=.015f;cam.fieldOfView=62;go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().allowXRRendering=false;
var rt=RenderTexture.GetTemporary(720,480,24);var old=RenderTexture.active;
var tex=new Texture2D(720,480,TextureFormat.RGB24,false);
var hide=Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r=>r.gameObject.scene!=sc&&!r.forceRenderingOff).ToArray();
try{
foreach(var r in hide)r.forceRenderingOff=true;
a.Apply();
if(ShaderUtil.ShaderHasError(Shader.Find("Walking Experience/S3 Atmosphere Surface")))throw new System.Exception("shader error");
foreach(var d in a.doorLights){
if(!d.anchor.gameObject.activeInHierarchy)continue;
bool hall=d.slot==5;
var dir=d.anchor.forward*(d.anchor.name=="Door07"?-1:1);
go.transform.position=d.anchor.position+Vector3.up*1.01f-dir*1.58f;
go.transform.rotation=Quaternion.LookRotation(dir);
if(hall){go.transform.position=new Vector3(1.05f,1.21f,-1.61f);go.transform.rotation=Quaternion.LookRotation(new Vector3(0,-.04f,1));cam.fieldOfView=48;}
else{cam.fieldOfView=62;go.transform.position-=dir*.22f;}
cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,720,480),0,0);tex.Apply();
System.IO.File.WriteAllBytes("Docs/images/S3-"+(hall?"Hall":d.anchor.name)+".png",tex.EncodeToPNG());log+=d.name;
}
}finally{foreach(var r in hide)if(r)r.forceRenderingOff=false;cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);Object.DestroyImmediate(go);}
if(open)EditorSceneManager.CloseScene(sc,true);}
var current=Object.FindFirstObjectByType<S1S2Atmosphere>();if(current)current.Apply();return log;
}}
