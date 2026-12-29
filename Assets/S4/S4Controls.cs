using UnityEngine;
using System;
namespace S4Room {
[DisallowMultipleComponent]
public sealed class S4Controls : MonoBehaviour {
 [Serializable] public sealed class Part {
  public string id;
  public AnimationClip clip;
  public int firstFrame, lastFrame;
  public Renderer water;
  public AnimationCurve opacity;
  [NonSerialized] public float time, speed;
  public float Duration => (lastFrame-firstFrame)/24f;
 }
 public Part[] parts;
 public event Action<string> Completed;
 MaterialPropertyBlock block;
 Part Find(string id) {
  foreach(var p in parts) if(p.id==id)return p;
  throw new ArgumentException("Unknown S4 ID "+id);
 }
 void Awake(){ResetAll();}
 public void ResetAll(){foreach(var p in parts){p.time=p.speed=0;Apply(p);}}
 public void Play(string id){var p=Find(id);p.time=0;p.speed=1;Apply(p);}
 public void Pause(string id){Find(id).speed=0;}
 public void Resume(string id){Find(id).speed=1;}
 public void Reverse(string id){Find(id).speed=-1;}
 public void Rewind(string id){Seek(id,0f);}
 public void Seek(string id,float normalized){var p=Find(id);p.speed=0;p.time=Mathf.Clamp01(normalized)*p.Duration;Apply(p);}
 public void PreviewAll(){foreach(var p in parts){p.time=(1-p.firstFrame)/24f;p.speed=1;Apply(p);}}
 public bool CanEnter(string id){var p=Find(id);return p.water!=null && p.time>=p.Duration;}
 public static bool IsExit(string id)=>id=="M02"||id=="M03"||id=="M04";
 void Update(){
  foreach(var p in parts){
   if(p.speed==0) continue;
   p.time+=Time.deltaTime*p.speed;
   bool end=p.speed>0 && p.time>=p.Duration;
   if(end || (p.speed<0 && p.time<=0)){p.speed=0;p.time=end?p.Duration:0;}
   if(p.time>=0)Apply(p);
   if(end)Completed?.Invoke(p.id);
  }
 }
 void Apply(Part p){
  p.clip.SampleAnimation(gameObject,Mathf.Clamp(p.time,0,p.Duration));
  if(!p.water)return;
  float alpha=Mathf.Clamp01(p.opacity.Evaluate(Mathf.Max(0,p.time)));
  if(block==null)block=new MaterialPropertyBlock();
  p.water.GetPropertyBlock(block);
  var c=p.water.sharedMaterial.color;c.a=alpha;
  block.SetColor("_BaseColor",c);block.SetColor("_Color",c);
  p.water.SetPropertyBlock(block);
  p.water.enabled=p.time<p.Duration;
 }
}
}
