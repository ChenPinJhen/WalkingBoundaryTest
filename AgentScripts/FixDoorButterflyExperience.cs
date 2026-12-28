using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using WalkingExperience.Production;
public static class FixDoorButterflyExperience
{
    const string Folder="Assets/Production/Animation";
    static void FolderReady(){if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/Production","Animation");}
    static AnimationClip Clip(string name,AnimationClip source,bool reverse,float duration)
    {
        string path=Folder+"/"+name+".anim";
        if(AssetDatabase.LoadAssetAtPath<AnimationClip>(path))throw new Exception("Already configured: "+path);
        var clip=UnityEngine.Object.Instantiate(source);clip.name=name;clip.ClearCurves();
        foreach(var b in AnimationUtility.GetCurveBindings(source))
        {
            var curve=AnimationUtility.GetEditorCurve(source,b);Keyframe[] keys;
            if(reverse)
                keys=curve.keys.Reverse().Select(k=>{
                    var n=new Keyframe(duration-k.time,k.value,-k.outTangent,-k.inTangent,k.outWeight,k.inWeight);
                    n.weightedMode=k.weightedMode==WeightedMode.In?WeightedMode.Out:k.weightedMode==WeightedMode.Out?WeightedMode.In:k.weightedMode;return n;
                }).ToArray();
            else
            {
                var list=curve.keys.Where(k=>k.time<duration-.00001f).ToList();
                list.Add(new Keyframe(duration,curve.Evaluate(duration)));keys=list.ToArray();
            }
            AnimationUtility.SetEditorCurve(clip,b,new AnimationCurve(keys));
        }
        AnimationUtility.SetAnimationEvents(clip,Array.Empty<AnimationEvent>());
        var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.startTime=0;settings.stopTime=duration;settings.loopTime=!reverse;settings.loopBlend=!reverse;
        AnimationUtility.SetAnimationClipSettings(clip,settings);clip.EnsureQuaternionContinuity();
        AssetDatabase.CreateAsset(clip,path);return clip;
    }
    static AnimatorController Controller(string name,AnimationClip clip)
    {
        var c=AnimatorController.CreateAnimatorControllerAtPath(Folder+"/"+name+".controller");
        var state=c.layers[0].stateMachine.AddState(name);state.motion=clip;c.layers[0].stateMachine.defaultState=state;return c;
    }
    public static string Apply()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play before editing");FolderReady();
        var wing=Clip("ButterflyWingLoop",AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/WalkingExperience/ButterflyFlight.anim"),false,91f/24f);
        var wingController=Controller("ButterflyWingLoop",wing);
        var originalDoor=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/S1/Ready/D4.anim");
        var doorClip=Clip("D4_Open",originalDoor,true,originalDoor.length);var doorController=Controller("D4_Open",doorClip);
        var scene=SceneManager.GetSceneByPath("Assets/Production/Scenes/World_S1S2.unity");
        var s=scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<S1S2Interaction>(true)).Single();
        foreach(var a in s.butterfly.GetComponentsInChildren<Animator>(true)){a.runtimeAnimatorController=wingController;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;a.applyRootMotion=false;EditorUtility.SetDirty(a);PrefabUtility.RecordPrefabInstancePropertyModifications(a);}
        var g=s.doors[3];g.openingClip=doorClip;g.openingState="Base Layer.D4_Open";g.startNormalizedTime=0;
        g.animator.runtimeAnimatorController=doorController;g.animator.enabled=false;g.animator.applyRootMotion=false;g.animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;doorClip.SampleAnimation(g.animator.gameObject,0);
        foreach(var t in g.animator.GetComponentsInChildren<Transform>(true)){EditorUtility.SetDirty(t);PrefabUtility.RecordPrefabInstancePropertyModifications(t);}
        EditorUtility.SetDirty(g);EditorUtility.SetDirty(g.animator);PrefabUtility.RecordPrefabInstancePropertyModifications(g);PrefabUtility.RecordPrefabInstancePropertyModifications(g.animator);
        var audio=s.GetComponent<S1S2Audio>();var sources=s.transform.root.GetComponentsInChildren<AudioSource>(true);
        audio.d4Gate=g;audio.s1Background=sources.Single(a=>a.name=="S1Background");audio.s2Background=sources.Single(a=>a.name=="D4Sound");
        if(!audio.s2Background.outputAudioMixerGroup||AssetDatabase.GetAssetPath(audio.s2Background.outputAudioMixerGroup)!="Assets/Sounds/S2AudioMixer.mixer"||audio.s2Background.outputAudioMixerGroup.name!="Background")throw new Exception("Keep user's S2 Background mixer assignment before continuing");
        audio.s2Background.playOnAwake=false;audio.s2Background.Stop();EditorUtility.SetDirty(audio.s2Background);EditorUtility.SetDirty(audio);
        PrefabUtility.RecordPrefabInstancePropertyModifications(audio);PrefabUtility.RecordPrefabInstancePropertyModifications(audio.s2Background);
        var h=s.GetComponent<S2S3Handoff>();h.minimumEntryDepth=1.2f;h.entryHoldSeconds=.6f;h.reopenDistance=.9f;EditorUtility.SetDirty(h);PrefabUtility.RecordPrefabInstancePropertyModifications(h);
        var surround=new GameObject("D4 門框封邊（兩側與上方，可調尺寸）");Undo.RegisterCreatedObjectUndo(surround,"Close D4 frame-wall gaps");surround.transform.SetParent(g.transform,false);
        var material=new Material(Shader.Find("Walking Experience/S1S2 Atmosphere Door"));material.name="D4 Surround Wall";material.SetColor("_Color",new Color(.65f,.67f,.65f));material.SetFloat("_Mode",0);material.SetFloat("_ID",0);material.enableInstancing=true;
        AssetDatabase.CreateAsset(material,"Assets/Production/Materials/D4SurroundWall.mat");
        float inner=s.gates.aperture[3].x+.008f,outer=s.gates.aperture[3].w+.06f,height=2.5f,openingHeight=s.gates.aperture[3].y;
        var renderers=new System.Collections.Generic.List<Renderer>();
        void Panel(string name,Vector3 center,Vector3 size){var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(surround.transform,false);go.transform.localPosition=center;go.transform.localScale=size;UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());var r=go.GetComponent<Renderer>();r.sharedMaterial=material;renderers.Add(r);}
        Panel("左封邊",new Vector3(-(inner+outer)*.5f,height*.5f,.015f),new Vector3(outer-inner,height,.18f));
        Panel("右封邊",new Vector3((inner+outer)*.5f,height*.5f,.015f),new Vector3(outer-inner,height,.18f));
        Panel("上封邊",new Vector3(0,(openingHeight+height)*.5f,.015f),new Vector3(inner*2, height-openingHeight,.18f));
        s.gates.targets=s.gates.targets.Concat(renderers).Distinct().ToArray();s.gates.Apply();EditorUtility.SetDirty(s.gates);PrefabUtility.RecordPrefabInstancePropertyModifications(s.gates);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        var s3Scene=SceneManager.GetSceneByPath("Assets/Production/Scenes/World_S3.unity");bool opened=!s3Scene.isLoaded;
        if(opened)s3Scene=EditorSceneManager.OpenScene("Assets/Production/Scenes/World_S3.unity",OpenSceneMode.Additive);
        var s3=s3Scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<S3Experience>(true)).Single();
        foreach(var a in s3.butterfly.GetComponentsInChildren<Animator>(true)){a.runtimeAnimatorController=wingController;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;a.applyRootMotion=false;EditorUtility.SetDirty(a);PrefabUtility.RecordPrefabInstancePropertyModifications(a);}
        EditorSceneManager.MarkSceneDirty(s3Scene);EditorSceneManager.SaveScene(s3Scene);if(opened)EditorSceneManager.CloseScene(s3Scene,true);
        AssetDatabase.SaveAssets();Selection.activeGameObject=g.gameObject;SceneView.RepaintAll();
        return "Configured S1/S3 3.792s wing-only loop, reversed D4 into real 2.5s opening, S1→S2 Background only after D4 completes, D5 1.2m+0.6s entry and .9m reopen, three 18cm-deep frame surrounds preserving portal aperture. Source clips/models/mixers preserved.";
    }
}
