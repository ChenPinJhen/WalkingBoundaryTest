using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using WalkingExperience.Production;
public static class ConfigureThumbstickSpawnAudio
{
    public static string Apply()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play before scene edits.");
        var rig=UnityEngine.Object.FindFirstObjectByType<OVRCameraRig>();
        var flow=UnityEngine.Object.FindFirstObjectByType<ProductionSceneFlow>();
        if(!rig||!flow)throw new Exception("Open ProductionCore first");
        var move=rig.GetComponent<ProductionThumbstickMove>();if(!move)move=Undo.AddComponent<ProductionThumbstickMove>(rig.gameObject);
        Undo.RecordObject(move,"Configure thumbstick movement");
        move.headset=rig.centerEyeAnchor;move.flow=flow;move.movementEnabled=true;move.hand=ProductionThumbstickMove.StickHand.Left;move.speed=.8f;move.deadZone=.15f;
        EditorUtility.SetDirty(move);EditorSceneManager.MarkSceneDirty(rig.gameObject.scene);EditorSceneManager.SaveScene(rig.gameObject.scene);
        var scene=SceneManager.GetSceneByPath("Assets/Production/Scenes/World_S1S2.unity");
        if(!scene.isLoaded)scene=EditorSceneManager.OpenScene("Assets/Production/Scenes/World_S1S2.unity",OpenSceneMode.Additive);
        var stage=scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<ProductionStage>(true)).Single();
        var boundary=stage.GetComponentInChildren<EditableBoundary>(true);
        Undo.RecordObject(stage.entry,"Move S1 entry to open lower-left area");
        stage.entry.position=boundary.transform.TransformPoint(new Vector3(-2.36f,0f,-2f));EditorUtility.SetDirty(stage.entry);
        var d4=boundary.transform.Find("D4");
        var source=boundary.GetComponentsInChildren<AudioSource>(true).Single(a=>a.name=="D4Sound");
        Vector3 offset=d4.InverseTransformPoint(source.transform.position);
        Vector3 rotation=(Quaternion.Inverse(d4.rotation)*source.transform.rotation).eulerAngles;
        var audioRoot=boundary.transform.Find("門聲（不隨門模型隱藏）");
        if(!audioRoot){var root=new GameObject("門聲（不隨門模型隱藏）");Undo.RegisterCreatedObjectUndo(root,"Create independent door ambience root");root.transform.SetParent(boundary.transform,false);audioRoot=root.transform;}
        Undo.SetTransformParent(source.transform,audioRoot,"Keep D4 sound audible while D4 is hidden");
        Undo.RecordObject(source,"Use 3D D4 spatial sound");source.spatialBlend=1f;
        var anchor=source.GetComponent<DoorSoundAnchor>();if(!anchor)anchor=Undo.AddComponent<DoorSoundAnchor>(source.gameObject);
        anchor.door=d4;anchor.localOffset=offset;anchor.localEulerAngles=rotation;anchor.FollowDoor();
        EditorUtility.SetDirty(source);EditorUtility.SetDirty(anchor);
        if(PrefabUtility.IsPartOfPrefabInstance(source))PrefabUtility.RecordPrefabInstancePropertyModifications(source);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        Selection.activeGameObject=rig.gameObject;SceneView.RepaintAll();
        return "Core: left thumbstick, head-relative XZ movement 0.8m/s, dead zone .15, pauses during transitions. S1 EntryAnchor=(−2.36,0,−2), .5m inside west/south boundary and .81m left of D4. D4Sound SpatialBlend=1; moved to active ambience root, follows original D4 pose, existing clip/mixer/loop/playOnAwake/gain preserved.";
    }
}
