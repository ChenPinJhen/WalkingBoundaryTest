using UnityEngine;
using UnityEditor;
using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine.Rendering;
using S4Room;
[CustomEditor(typeof(S4Controls))]
public class S4Inspector: Editor {
 public override void OnInspectorGUI(){
  var room=(S4Controls)target;
  EditorGUILayout.HelpBox("Play Mode • M02 / M03 / M04 = exits. Other IDs are decoys or props.",MessageType.Info);
  using(new EditorGUI.DisabledScope(!Application.isPlaying)){
   GUILayout.BeginHorizontal();
   if(GUILayout.Button("Preview all"))room.PreviewAll();
   if(GUILayout.Button("Reset all"))room.ResetAll();
   GUILayout.EndHorizontal();
   if(room.parts!=null)foreach(var p in room.parts){
    GUILayout.BeginHorizontal();
    GUILayout.Label(p.id,GUILayout.Width(38));
    if(GUILayout.Button("Play",GUILayout.Width(46)))room.Play(p.id);
    if(GUILayout.Button("II",GUILayout.Width(24)))room.Pause(p.id);
    if(GUILayout.Button(">",GUILayout.Width(24)))room.Resume(p.id);
    if(GUILayout.Button("<",GUILayout.Width(24)))room.Reverse(p.id);
    EditorGUI.BeginChangeCheck();
    float v=GUILayout.HorizontalSlider(Mathf.Clamp01(p.time/p.Duration),0,1);
    if(EditorGUI.EndChangeCheck())room.Seek(p.id,v);
    GUILayout.EndHorizontal();
   }
  }
  if(Application.isPlaying) Repaint();
 }
}
public static class S4Build {
 const string root="Assets/S4/", output=root+"Generated/";
 [Serializable] public class Track {public string node,id;public string[] shapes;public int[] axes;public float[] samples;}
 [Serializable] public class Data {public Track[] tracks;}
 static string[] fields={"localPosition.x","localPosition.y","localPosition.z","localRotation.x","localRotation.y","localRotation.z","localRotation.w","localScale.x","localScale.y","localScale.z"};
 static void Check(bool ok,string detail){if(!ok)throw new Exception("S4FAIL "+detail);}
 static Material Rose(bool fade){
  string path=output+(fade?"Water":"Rose")+".mat";
  var rp=GraphicsSettings.currentRenderPipeline;
  string name=rp==null?"Standard":rp.GetType().Name.Contains("Universal")?"Universal Render Pipeline/Lit":"HDRP/Lit";
  var shader=Shader.Find(name);Check(shader!=null,"Missing shader "+name);
  var m=new Material(shader);
  m.color=new Color(224f/255f,63f/255f,111f/255f,1);m.DisableKeyword("_EMISSION");
  if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.28f);
  if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",.28f);
  if(fade){
   m.SetOverrideTag("RenderType","Transparent");m.renderQueue=3000;
   if(name=="Standard"){m.SetFloat("_Mode",2);m.EnableKeyword("_ALPHABLEND_ON");}
   else {if(m.HasProperty("_Surface"))m.SetFloat("_Surface",1);if(m.HasProperty("_SurfaceType"))m.SetFloat("_SurfaceType",1);m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");}
   m.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);m.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
   m.SetInt("_ZWrite",0);m.SetShaderPassEnabled("ShadowCaster",false);
  }
  m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.EmissiveIsBlack;
  return Save(m,path);
 }
 static T Save<T>(T item,string path) where T:UnityEngine.Object{
  var old=AssetDatabase.LoadAssetAtPath<T>(path);
  if(!old){AssetDatabase.CreateAsset(item,path);return item;}
  item.name=old.name;EditorUtility.CopySerialized(item,old);EditorUtility.SetDirty(old);UnityEngine.Object.DestroyImmediate(item);return old;
 }
 static int[] Range(string id){
  switch(id){
   case "M01":return new[]{5,116};case "M02":return new[]{9,151};case "M03":return new[]{9,139};case "M04":return new[]{9,105};case "M05":return new[]{31,161};
   case "H01":return new[]{43,62};case "H02":return new[]{62,81};case "H03":return new[]{51,70};case "H04":return new[]{76,95};case "H05":return new[]{95,114};
   case "F01":return new[]{5,111};case "F02":return new[]{14,120};case "F03":return new[]{23,129};case "C01":return new[]{19,123};
  }
  int n=int.Parse(id.Substring(1));int a=id[0]=='D'?8+((n-1)*17)%65:new[]{12,114,54,89,32}[n-1];return new[]{a,a+(id[0]=='D'?55:52)};
 }
 static AnimationCurve Curve(int start,int end,Func<int,float> value,bool stepped,bool full=false){
  var keys=new Keyframe[end-start+1];
  for(int f=start;f<=end;f++){
   float v=value(f),left=f==start?0:(v-value(f-1))*24,right=f==end?0:(value(f+1)-v)*24;
   keys[f-start]=new Keyframe((f-start)/24f,v,stepped?float.PositiveInfinity:left,stepped?float.PositiveInfinity:right);
  }
  var kept=new List<Keyframe>();for(int i=0;i<keys.Length;i++){
   if(!full&&i!=0 && i!=keys.Length-1 && keys[i-1].value==keys[i].value && keys[i+1].value==keys[i].value) continue;
   kept.Add(keys[i]);
  }
  return new AnimationCurve(kept.ToArray());
 }
 [MenuItem("Tools/S4/Build or refresh S4 prefab")]
 public static void Build(){BuildOne(false);BuildOne(true);}
 static void BuildOne(bool complete){
 string key=complete?"Full":"S4";string roomName=complete?"S4_Complete":"S4_Room";
  var importer=(ModelImporter)AssetImporter.GetAtPath(root+key+".fbx");
  Check(importer!=null,"Keep Assets/S4 at the original path");
  importer.importBlendShapes=true;importer.importLights=false;importer.importCameras=false;importer.animationCompression=ModelImporterAnimationCompression.Off;
  importer.importAnimation=true;importer.animationType=ModelImporterAnimationType.Generic;importer.optimizeGameObjects=false;importer.weldVertices=false;
  importer.SaveAndReimport();
  if(!AssetDatabase.IsValidFolder(root+"Generated"))AssetDatabase.CreateFolder(root.TrimEnd('/'),"Generated");
  var model=AssetDatabase.LoadAssetAtPath<GameObject>(root+key+".fbx");
  var go=new GameObject(roomName);var body=UnityEngine.Object.Instantiate(model);body.name="RoomGeometry";body.transform.SetParent(go.transform,false);
  try{
   var ts=go.GetComponentsInChildren<Transform>(true).ToDictionary(t=>t.name);
   foreach(var a in go.GetComponentsInChildren<Animator>(true)) UnityEngine.Object.DestroyImmediate(a);
   foreach(var id in new[]{"M02","M03","M04"}){
    var plane=ts[id+"_Plane"];
    var mark=new GameObject("Exit_"+id).transform;mark.SetParent(go.transform,false);
    mark.position=plane.position;
    mark.rotation=Quaternion.LookRotation(id=="M02"?Vector3.right:Vector3.back,Vector3.up);
    if(id=="M04") { mark.position=new Vector3(-3.48f,.45f,1.50f);mark.rotation=Quaternion.LookRotation(Vector3.left,Vector3.up); }
   }
   var pink=Rose(false);var water=Rose(true);
   foreach(var rend in go.GetComponentsInChildren<Renderer>(true)){
    bool wave=rend.name.EndsWith("_Plane");rend.sharedMaterial=wave?water:pink;
    if(wave)rend.shadowCastingMode=ShadowCastingMode.Off;
    if(rend is SkinnedMeshRenderer sk){sk.updateWhenOffscreen=true;}
   }
   var data=JsonUtility.FromJson<Data>(AssetDatabase.LoadAssetAtPath<TextAsset>(root+key+"_Motion.json").text);
   var ctl=go.AddComponent<S4Controls>();var list=new List<S4Controls.Part>();
   foreach(var group in data.tracks.GroupBy(x=>x.id).OrderBy(x=>x.Key)){
    string id=group.Key;int[] range=Range(id);int a=range[0],z=range[1];
    var clip=new AnimationClip{name=id,frameRate=24,wrapMode=WrapMode.ClampForever};
    var part=new S4Controls.Part{id=id,firstFrame=a,lastFrame=z};
    foreach(var t in group){
     Check(ts.ContainsKey(t.node),t.node);
     Transform node=ts[t.node];string path=AnimationUtility.CalculateTransformPath(node,go.transform);
     for(int j=0;j<t.axes.Length;j++){
      int axis=t.axes[j];bool shape=axis>=10;
      string prop=shape?"blendShape."+t.shapes[axis-10]:fields[axis];
      if(shape)Check(node.GetComponent<SkinnedMeshRenderer>().sharedMesh.GetBlendShapeIndex(t.shapes[axis-10])>=0,prop);
      bool step=axis>=7 && axis<10 && (id.StartsWith("H")||t.node.EndsWith("_Plane"));
      var binding=EditorCurveBinding.FloatCurve(path,shape?typeof(SkinnedMeshRenderer):typeof(Transform),prop);
      AnimationUtility.SetEditorCurve(clip,binding,Curve(a,z,f=>t.samples[(f-1)*t.axes.Length+j],step,axis>=3 && axis<=6));
     }
    }

    if(S4Controls.IsExit(id)){
     part.water=ts[id+"_Plane"].GetComponent<Renderer>();
     part.opacity=Curve(a,z,f=>1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(z-96,z,f)),false);
    }
    part.clip=Save(clip,output+(complete?"Full_":"")+id+".anim");list.Add(part);
   }
   ctl.parts=list.ToArray();ctl.ResetAll();
   Check(list.Count==26,"parts "+list.Count);
   Check(go.GetComponentsInChildren<Light>(true).Length==0,"lights");
   Check(go.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length==85,"shape count");
   var floor=ts["S4_Floor"].GetComponent<Renderer>().bounds.size;
   Debug.Log("S4TEST floor="+floor+" M02="+ts["M02_Wardrobe"].position+" M03="+ts["M03_Bookshelf"].position+" M04="+ts["M04_Table"].position);
   Check(Mathf.Abs(floor.x-5)<.01f && Mathf.Abs(floor.z-4.65f)<.01f,"floor size");
   foreach(var p in list){
    Check(Mathf.Abs(p.clip.length-p.Duration)<.001f,"duration "+p.id);
    ctl.Seek(p.id,.5f);ctl.Seek(p.id,1);
    if(p.water) Check(!p.water.enabled&&ctl.CanEnter(p.id),"water "+p.id);
    ctl.Rewind(p.id);
   }
   ctl.ResetAll();
   PrefabUtility.SaveAsPrefabAsset(go,output+roomName+".prefab");AssetDatabase.SaveAssets();
   Debug.Log("S4TEST Built "+list.Count+" clips, 85 morph renderers, zero lights.");
  }finally{UnityEngine.Object.DestroyImmediate(go);}
 }
}

