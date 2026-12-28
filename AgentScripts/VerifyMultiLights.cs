using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;
using WalkingExperience.Production;
class VerifyMultiLights{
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
var cam=go.AddComponent<Camera>();cam.nearClipPlane=.015f;cam.fieldOfView=72;go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().allowXRRendering=false;
var rt=RenderTexture.GetTemporary(400,520,24);var old=RenderTexture.active;
var tex=new Texture2D(400,520,TextureFormat.RGB24,false);
var original=a.doorLights;
var d=original.First(x=>x.slot==(pink?6:0));
var ed=Editor.CreateEditor(a);
log+=ed.GetType().Name;
Object.DestroyImmediate(ed);
try{
a.Apply();
foreach(var light in original)log+=light.name+" "+light.localOffset+" "+light.intensity+" falloff="+light.falloff+" / ";
long last=-1;
for(int n=1;n<=5;n++){
a.doorLights=Enumerable.Range(0,n).Select(j=>new S1S2Atmosphere.DoorLight{slot=d.slot,anchor=d.anchor,intensity=.18f,localOffset=new Vector3(.05f*j,1,.24f),range=2.5f,seamGlow=.1f}).ToArray();
a.Apply();
if(Shader.GetGlobalInt("_DoorLightCount")!=Mathf.Min(4,n))throw new System.Exception("count");

var dir=d.anchor.forward*(d.anchor.name=="Door07"?-1:1);
go.transform.position=d.anchor.position+Vector3.up*1.01f-dir*1.58f;
go.transform.rotation=Quaternion.LookRotation(dir);
cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,400,520),0,0);tex.Apply();
long sum=tex.GetPixels32().Sum(c=>(long)c.r+c.g+c.b);
log+=" "+sum;
if(n<=4?sum<=last:sum!=last)throw new System.Exception("render "+log);
last=sum;
}
a.doorLights[0].disabled=true;
a.doorLights[4].disabled=true;
a.Apply();
if(Shader.GetGlobalInt("_DoorLightCount")!=3)throw new System.Exception("toggle");
if(ShaderUtil.ShaderHasError(Shader.Find(pink?"Walking Experience/S3 Atmosphere Surface":"Walking Experience/S1S2 Atmosphere Door")))throw new System.Exception("shader");
}finally{a.doorLights=original;a.Apply();cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);Object.DestroyImmediate(go);}
if(open)EditorSceneManager.CloseScene(sc,true);}
Object.FindFirstObjectByType<S1S2Atmosphere>().Apply();return log;
}}
