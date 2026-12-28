using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using WalkingExperience.Production;
public static class InspectLocomotionAudio
{
    static string Path(Transform t){string p=t.name;while(t.parent){t=t.parent;p=t.name+"/"+p;}return p;}
    public static string Read()
    {
        var original=SceneManager.GetActiveScene();
        var scene=SceneManager.GetSceneByPath("Assets/Production/Scenes/World_S3.unity");bool opened=!scene.isLoaded;
        if(opened)scene=EditorSceneManager.OpenScene("Assets/Production/Scenes/World_S3.unity",OpenSceneMode.Additive);
        try{
            var stages=UnityEngine.Object.FindObjectsByType<ProductionStage>(FindObjectsInactive.Include,FindObjectsSortMode.None);
            var result=new{
                stage=stages.Select(s=>new{s.name,scene=s.gameObject.scene.name,entry=s.entry?Path(s.entry):null,position=s.entry?s.entry.position.ToString("F3"):null,rotation=s.entry?s.entry.eulerAngles.ToString("F1"):null,
                    boundary=s.GetComponentsInChildren<EditableBoundary>(true).Select(b=>new{path=Path(b.transform),entryLocal=s.entry?b.transform.InverseTransformPoint(s.entry.position).ToString("F3"):null,walls=b.walls.Select(w=>new{w.name,a=w.a.ToString("F2"),b=w.b.ToString("F2"),w.active,w.flipInward})})}),
                audio=UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include,FindObjectsSortMode.None).Select(a=>new{path=Path(a.transform),a.enabled,active=a.gameObject.activeInHierarchy,clip=a.clip?a.clip.name:null,channels=a.clip?a.clip.channels:0,length=a.clip?a.clip.length:0,a.volume,a.mute,a.loop,a.playOnAwake,a.spatialize,a.spatialBlend,a.minDistance,a.maxDistance,rolloff=a.rolloffMode.ToString(),a.dopplerLevel,mixer=a.outputAudioMixerGroup?a.outputAudioMixerGroup.name:null,position=a.transform.position.ToString("F2"),components=a.GetComponents<Component>().Select(c=>c?c.GetType().Name:"missing")}),
                rigs=UnityEngine.Object.FindObjectsByType<OVRCameraRig>(FindObjectsInactive.Include,FindObjectsSortMode.None).Select(r=>new{path=Path(r.transform),parent=r.transform.parent?Path(r.transform.parent):null,components=r.GetComponents<Component>().Select(c=>c?c.GetType().Name:"missing"),parentComponents=r.transform.parent?r.transform.parent.GetComponents<Component>().Select(c=>c?c.GetType().Name:"missing"):null})
            };
            return Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented);
        }finally{if(opened)EditorSceneManager.CloseScene(scene,true);if(original.IsValid()&&original.isLoaded)SceneManager.SetActiveScene(original);}
    }
}
