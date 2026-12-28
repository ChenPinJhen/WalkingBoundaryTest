using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using WalkingExperience.Production;
public static class InspectDoorButterflyIssues
{
    static string Path(Transform t){string p=t.name;while(t.parent){t=t.parent;p=t.name+"/"+p;}return p;}
    static object Clip(AnimationClip c)=>new{c.name,path=AssetDatabase.GetAssetPath(c),c.length,c.isLooping,loop=AnimationUtility.GetAnimationClipSettings(c).loopTime,
        curves=AnimationUtility.GetCurveBindings(c).Select(b=>{var curve=AnimationUtility.GetEditorCurve(c,b);return new{b.path,b.propertyName,keys=curve.length,start=curve.keys.First().time,end=curve.keys.Last().time,first=curve.keys.First().value,last=curve.keys.Last().value};}).ToArray()};
    public static string Read()
    {
        var s=UnityEngine.Object.FindFirstObjectByType<S1S2Interaction>();
        var animations=s.butterfly.GetComponentsInChildren<Animator>(true);
        var d4=s.gates.gates[3];
        var result=new{
            butterfly=animations.Select(a=>new{path=Path(a.transform),a.enabled,a.speed,culling=a.cullingMode.ToString(),controller=AssetDatabase.GetAssetPath(a.runtimeAnimatorController),clips=a.runtimeAnimatorController.animationClips.Distinct().Select(Clip)}),
            originalButterfly=Clip(AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/S1/Ready/Butterfly.anim")),
            doors=s.doors.Select(g=>new{path=Path(g.transform),g.guideIndex,g.openingState,g.startNormalizedTime,g.arrivalRadius,animator=g.animator?Path(g.animator.transform):null,controller=g.animator?AssetDatabase.GetAssetPath(g.animator.runtimeAnimatorController):null,
                clip=g.openingClip?new{name=g.openingClip.name,g.openingClip.length,path=AssetDatabase.GetAssetPath(g.openingClip),bindings=AnimationUtility.GetCurveBindings(g.openingClip).Select(x=>new{x.path,x.propertyName,found=x.path==""||g.animator.transform.Find(x.path)!=null}).Distinct()}:null}),
            d4Children=d4.GetComponentsInChildren<Renderer>(true).Select(r=>new{path=Path(r.transform),r.enabled,position=r.transform.localPosition.ToString("F3"),scale=r.transform.localScale.ToString("F3"),bounds=r.bounds.ToString("F3"),mesh=r is SkinnedMeshRenderer sk?AssetDatabase.GetAssetPath(sk.sharedMesh):r.GetComponent<MeshFilter>()?AssetDatabase.GetAssetPath(r.GetComponent<MeshFilter>().sharedMesh):null,mats=r.sharedMaterials.Select(m=>new{m.name,shader=m.shader.name,mode=m.HasProperty("_Mode")?m.GetFloat("_Mode"):-1})}),
            anchors=new{d4=d4.position.ToString("F3"),d4Rot=d4.eulerAngles.ToString("F1"),d5=s.GetComponent<S2S3Handoff>().doorAnchor.position.ToString("F3"),bounds=s.GetComponent<S2S3Handoff>().entryArea.ToString("F3")},
            audio=s.transform.root.GetComponentsInChildren<AudioSource>(true).Select(a=>new{path=Path(a.transform),a.playOnAwake,a.loop,a.spatialBlend,clip=a.clip?a.clip.name:null,mixer=a.outputAudioMixerGroup?AssetDatabase.GetAssetPath(a.outputAudioMixerGroup):null,group=a.outputAudioMixerGroup?a.outputAudioMixerGroup.name:null})
        };
        return Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented);
    }
}
