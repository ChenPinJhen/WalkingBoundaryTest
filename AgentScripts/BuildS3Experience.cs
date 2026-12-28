using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using WalkingExperience.Production;

public static class BuildS3Experience
{
    const string ScenePath="Assets/Production/Scenes/World_S3.unity";
    const string Materials="Assets/Production/Materials/S3";
    static void Require(bool ok,string text){if(!ok)throw new Exception(text);}
    static GameObject Child(string name,Transform parent,Vector3 position)
    {var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=position;return go;}
    static S3GridPlane Grid(string name,Transform parent,Vector3 position,Vector3 normal,Vector3 up,Vector2 size,Material mat)
    {
        var go=Child(name,parent,position);go.transform.localRotation=Quaternion.LookRotation(normal,up);
        var g=go.AddComponent<S3GridPlane>();g.size=size;g.gridMaterial=mat;g.available=false;return g;
    }
    static void CopyAtmosphereMaterials(GameObject root,Shader shader)
    {
        foreach(var r in root.GetComponentsInChildren<Renderer>(true))
        {
            var array=r.sharedMaterials;bool changed=false;
            for(int i=0;i<array.Length;i++)
            {
                var m=array[i];if(!m||m.shader.name!="S3VR/Surface")continue;
                string path=Materials+"/"+m.name+".mat";var copy=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!copy){copy=new Material(m){shader=shader};AssetDatabase.CreateAsset(copy,path);}
                array[i]=copy;changed=true;
            }
            if(changed){r.sharedMaterials=array;PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
        }
    }
    public static string Build()
    {
        Require(!EditorApplication.isPlaying,"Stop Play first");
        Require(!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath),"World_S3 already exists; refusing to replace it");
        var source=UnityEngine.Object.FindFirstObjectByType<S1S2Interaction>();Require(source,"Open S1S2 scene first");
        var flow=UnityEngine.Object.FindFirstObjectByType<ProductionSceneFlow>();Require(flow,"Open ProductionCore first");
        var sourceStage=source.GetComponentInParent<ProductionStage>();var sourceAudio=source.GetComponent<S1S2Audio>();
        if(!AssetDatabase.IsValidFolder(Materials))AssetDatabase.CreateFolder("Assets/Production/Materials","S3");
        var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Production/Shaders/S3AtmosphereSurface.shader");Require(shader&&!ShaderUtil.ShaderHasError(shader),"S3 atmosphere shader missing or invalid");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);
        var root=new GameObject("World_S3");var stage=root.AddComponent<ProductionStage>();stage.skybox=sourceStage.skybox;
        var content=Child("Content — S3互動與參數",root.transform,Vector3.zero);stage.content=content;
        var world=Child("可旋轉世界（只轉模型）",content.transform,Vector3.zero);
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/S3_UnityVR/Ready/S3_VR.prefab");Require(asset,"Provided prefab missing");
        var model=(GameObject)PrefabUtility.InstantiatePrefab(asset,scene);model.transform.SetParent(world.transform,false);model.transform.localPosition=Vector3.zero;model.transform.localRotation=Quaternion.identity;model.transform.localScale=Vector3.one;
        CopyAtmosphereMaterials(model,shader);
        var s=content.AddComponent<S3Experience>();s.worldRoot=world.transform;s.headset=flow.headset;
        s.sequence=model.GetComponent<S3Sequence>();s.sequence.playOnStart=false;s.sequence.previewSeconds=s.whiteRoomWaitSeconds;
        s.doorCloseClip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/S3_UnityVR/Animation/Door05_Close.anim");
        s.door06Animator=model.transform.Find("Door06").GetComponent<Animator>();s.door07Animator=model.transform.Find("Door07").GetComponent<Animator>();
        s.clocksGroup=model.transform.Find("Clocks").gameObject;s.clocksAnimator=s.clocksGroup.GetComponent<Animator>();s.tunnelAnimator=model.transform.Find("Tunnel08").GetComponent<Animator>();
        foreach(var a in new[]{s.door06Animator,s.door07Animator,s.clocksAnimator,s.tunnelAnimator}){a.enabled=false;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;PrefabUtility.RecordPrefabInstancePropertyModifications(a);}
        s.sequence.door.enabled=false;s.sequence.door.cullingMode=AnimatorCullingMode.AlwaysAnimate;PrefabUtility.RecordPrefabInstancePropertyModifications(s.sequence.door);PrefabUtility.RecordPrefabInstancePropertyModifications(s.sequence);
        var entry=Child("EntryAnchor（單獨測試出生點）",root.transform,new Vector3(2.8f,.055f,-1.2f));entry.transform.localRotation=Quaternion.Euler(0,270,0);stage.entry=entry.transform;
        var anchor=Child("Door05交接定位（不跟著房間旋轉）",root.transform,new Vector3(1.8f,.055f,-1.521f));anchor.transform.localRotation=Quaternion.Euler(0,90,0);stage.transitionAnchor=anchor.transform;
        var points=Child("蝴蝶飛行路點（選Content可全部拖曳）",world.transform,Vector3.zero).transform;
        s.whiteRoomPoint=Child("白房等待",points,new Vector3(3.25f,1.3f,-1.2f)).transform;
        s.hallEntryPoint=Child("出門進入粉色走廊",points,new Vector3(1.05f,1.3f,-1.52f)).transform;
        s.door06Point=Child("06門後（觸發網格即換目標）",points,new Vector3(1.05f,1.3f,3.35f)).transform;
        s.door07Point=Child("07門後（觸發網格即換目標）",points,new Vector3(1.05f,1.3f,-2.75f)).transform;
        s.wallApproachPoint=Child("走牆起點",points,new Vector3(1f,1.25f,.7f)).transform;
        s.wallRisePoint=Child("蝴蝶飛上牆",points,new Vector3(.38f,1.8f,.7f)).transform;
        s.crawlPoint=Child("蹲下洞口後方",points,new Vector3(1.05f,2.35f,.7f)).transform;
        s.tunnelPoint=Child("洞穴內部／S3結束",points,new Vector3(1.05f,2.85f,.7f)).transform;
        var butterfly=UnityEngine.Object.Instantiate(source.butterfly.gameObject,world.transform);butterfly.name="S3 蝴蝶引導（延續S1S2）";
        butterfly.transform.localPosition=s.whiteRoomPoint.localPosition;butterfly.transform.localRotation=Quaternion.identity;s.butterfly=butterfly.transform;
        s.butterflySource=butterfly.GetComponent<AudioSource>();s.butterflySource.playOnAwake=false;
        var sound=UnityEngine.Object.Instantiate(sourceAudio.boundarySource.gameObject,world.transform);sound.name="Boundry（S3網格音效）";sound.transform.localPosition=new Vector3(1.05f,1f,.3f);
        s.boundarySource=sound.GetComponent<AudioSource>();s.boundarySource.playOnAwake=false;s.boundarySource.loop=false;
        var gridRoot=Child("S3 可編輯網格（局部XY，可旋轉）",world.transform,Vector3.zero).transform;var mat=source.boundary.gridMaterial;
        s.door06Grid=Grid("06門完整網格",gridRoot,new Vector3(1.05f,1.055f,3.06f),Vector3.back,Vector3.up,new Vector2(1.4f,2f),mat);
        s.door07Grid=Grid("07門完整網格",gridRoot,new Vector3(1.05f,1.055f,-2.46f),Vector3.forward,Vector3.up,new Vector2(1.4f,2f),mat);
        s.climbWallGrid=Grid("走牆面（引導走牆後停用）",gridRoot,new Vector3(.35f,1.055f,.3f),Vector3.right,Vector3.up,new Vector2(5.6f,2f),mat);
        s.oppositeWallGrid=Grid("另一側牆與返回門網格",gridRoot,new Vector3(1.75f,1.055f,.3f),Vector3.left,Vector3.up,new Vector2(5.6f,2f),mat);
        s.originalFloorGrid=Grid("原地板（轉牆後成為後方）",gridRoot,new Vector3(1.05f,.055f,.3f),Vector3.up,Vector3.forward,new Vector2(1.4f,5.6f),mat);
        s.ceilingGrid=Grid("天花板／唯一蹲行洞口",gridRoot,new Vector3(1.05f,2.055f,.3f),Vector3.down,Vector3.forward,new Vector2(1.4f,5.6f),mat);
        s.ceilingGrid.hasOpening=true;s.ceilingGrid.openingCenter=new Vector2(0,.4f);s.ceilingGrid.openingSize=new Vector2(1.2f,1f);
        foreach(var g in content.GetComponentsInChildren<S3GridPlane>())g.headset=flow.headset;
        var light=Child("S3底光",world.transform,Vector3.zero).AddComponent<Light>();light.type=LightType.Directional;light.shadows=LightShadows.None;light.transform.localRotation=Quaternion.Euler(45,-30,0);
        var volume=Child("S3蝴蝶光暈（由亮度元件控制）",content.transform,Vector3.zero).AddComponent<Volume>();volume.isGlobal=true;volume.priority=10;
        volume.sharedProfile=AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Production/Materials/S1S2Atmosphere/Bloom.asset");
        var atmosphere=content.AddComponent<S1S2Atmosphere>();atmosphere.worldBrightness=.7f;atmosphere.ambientTint=new Color(.85f,.85f,.95f);atmosphere.mainLight=light;
        atmosphere.butterflyLight=butterfly.GetComponentInChildren<Light>(true);atmosphere.butterflyRenderers=butterfly.GetComponentsInChildren<Renderer>(true);atmosphere.glowVolume=volume;stage.atmosphere=atmosphere;atmosphere.Apply();
        // Replace only the S2 door leaf. Keep the original room shell and portal masks.
        SceneManager.SetActiveScene(source.gameObject.scene);
        var gate=source.doors[4];Require(!source.GetComponent<S2S3Handoff>(),"Handoff already configured");
        if(gate.animator)gate.animator.enabled=false;
        foreach(var r in gate.transform.GetComponentsInChildren<Renderer>(true).Where(r=>r.name=="D5_WhiteDoor_CloseWaitOpen")){r.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
        var doorAsset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/S3_UnityVR/Ready/Door05.prefab");
        var sourceDoor=(GameObject)PrefabUtility.InstantiatePrefab(doorAsset,source.gameObject.scene);sourceDoor.name="Door05_可分開開關（S2接續）";
        sourceDoor.transform.SetParent(gate.transform,false);sourceDoor.transform.SetPositionAndRotation(gate.transform.position,source.transform.rotation);sourceDoor.transform.localScale=Vector3.one;
        foreach(var r in sourceDoor.GetComponentsInChildren<Renderer>(true))
        {
            if(r.name!="Leaf"){r.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(r);continue;}
            var array=r.sharedMaterials;
            for(int i=0;i<array.Length;i++)
            {
                var m=new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/Production/Shaders/S1AtmosphereDoor.shader"));
                m.mainTexture=array[i].mainTexture;m.color=array[i].color;m.SetFloat("_Mode",5f);
                string path=Materials+"/S2DoorLeaf"+i+".mat";AssetDatabase.CreateAsset(m,path);array[i]=m;
            }
            r.sharedMaterials=array;PrefabUtility.RecordPrefabInstancePropertyModifications(r);
        }
        gate.animator=sourceDoor.GetComponent<Animator>();gate.animator.enabled=false;gate.animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        gate.openingClip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/S3_UnityVR/Animation/Door05_Open.anim");gate.openingState="Base Layer.Door05_Open";gate.startNormalizedTime=0;
        gate.openingClip.SampleAnimation(sourceDoor,0f);PrefabUtility.RecordPrefabInstancePropertyModifications(gate);PrefabUtility.RecordPrefabInstancePropertyModifications(gate.animator);
        source.gates.targets=source.gates.targets.Concat(sourceDoor.GetComponentsInChildren<Renderer>(true).Where(r=>r.name=="Leaf")).Distinct().ToArray();source.gates.Apply();PrefabUtility.RecordPrefabInstancePropertyModifications(source.gates);
        var handoff=source.gameObject.AddComponent<S2S3Handoff>();handoff.interaction=source;handoff.doorGate=gate;handoff.doorAnimator=gate.animator;handoff.doorAnchor=gate.transform;
        flow.chapters[1].name="S3 粉色時鐘走廊／走牆";flow.chapters[1].scenePath=ScenePath;EditorUtility.SetDirty(flow);
        var build=EditorBuildSettings.scenes.ToList();int oldIndex=build.FindIndex(x=>x.path=="Assets/Production/Scenes/World_PinkRoom.unity");
        if(oldIndex>=0)build[oldIndex]=new EditorBuildSettingsScene(ScenePath,true);else build.Add(new EditorBuildSettingsScene(ScenePath,true));EditorBuildSettings.scenes=build.ToArray();
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(source.gameObject.scene);EditorSceneManager.SaveScene(source.gameObject.scene);
        EditorSceneManager.MarkSceneDirty(flow.gameObject.scene);EditorSceneManager.SaveScene(flow.gameObject.scene);
        EditorSceneManager.SaveScene(scene,ScenePath);EditorSceneManager.CloseScene(scene,true);
        Selection.activeGameObject=handoff.gameObject;
        return "Built S3 scene at authored scale, 8 draggable flight points, 6 3D grid planes with measured ceiling opening (1.2m X / 1m Z), 90-degree locomotion, crouch crossing, and S2 closed-door handoff. No GitHub backup requested or made.";
    }
}
