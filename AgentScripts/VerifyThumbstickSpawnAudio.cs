using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using WalkingExperience.Production;
public static class VerifyThumbstickSpawnAudio
{
    static int checks;
    static void Check(bool ok,string label){if(!ok)throw new Exception(label);checks++;}
    static async Task Until(Func<bool> f,string label){double end=EditorApplication.timeSinceStartup+40;while(!f()){if(EditorApplication.timeSinceStartup>end)throw new Exception(label);await Task.Delay(30);}}
    static AudioSource Audio(ProductionStage stage,string name)=>stage.GetComponentsInChildren<AudioSource>(true).Single(a=>a.name==name);
    static void Source(AudioSource a,string clip,bool background=false)
    {
        Check(a&&a.enabled&&a.clip&&a.clip.name==clip,"Missing enabled clip: "+clip);
        Check(a.spatialize&&a.spatialBlend==(background?0f:1f),"Unexpected spatial blend: "+a.name);
        Check(a.outputAudioMixerGroup&&a.outputAudioMixerGroup.name==(background?"Background":"Door"),"Audio mixer: "+a.name);
        Check(a.playOnAwake!=background&&a.loop&&!a.mute,"Ambience playback flags: "+a.name);
        Check(a.GetComponents<Component>().Any(c=>c&&c.GetType().Name=="MetaXRAudioSource"),"Meta spatial component: "+a.name);
    }
    public static async Task<string> Play()
    {
        checks=0;var flow=UnityEngine.Object.FindFirstObjectByType<ProductionSceneFlow>();
        await Until(()=>flow.CurrentIndex==0&&!flow.Busy&&flow.ReadyNextIndex==1,"S1 startup / S3 preload");
        var move=UnityEngine.Object.FindFirstObjectByType<ProductionThumbstickMove>();var stage=flow.ActiveStage;
        var b=stage.GetComponentInChildren<EditableBoundary>();var rig=move.transform;
        Vector3 spawn=b.transform.InverseTransformPoint(flow.headset.position);
        Check(Mathf.Abs(spawn.x+2.36f)<.02f&&Mathf.Abs(spawn.z+2f)<.02f,"Incorrect S1 head spawn");
        Check(spawn.x<b.transform.Find("D4").localPosition.x-.5f,"Spawn still inside S2 corridor");
        Check(!flow.GetComponent<BoundaryOutsideView>().Outside,"S1 spawn starts outside / blue");
        var d2=Audio(stage,"D2Sound");var d4=Audio(stage,"D4Sound");Source(d2,"S1 Escalator Door");Source(d4,"S1 Exit wuth Aisle",true);
        Check(!b.transform.Find("D4").gameObject.activeInHierarchy,"D4 should initially be hidden");
        Check(d2.isPlaying&&!d4.isPlaying,"D2 ambience / D4 background startup");
        var anchor=d4.GetComponent<DoorSoundAnchor>();
        Check(anchor&&anchor.door==b.transform.Find("D4"),"D4 spatial anchor lost");
        Check(Vector3.Distance(d4.transform.position,anchor.door.TransformPoint(anchor.localOffset))<.001f,"D4 source lost authored position");
        var hiddenS3=UnityEngine.Object.FindObjectsByType<S3Experience>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single();
        Check(!hiddenS3.gameObject.activeInHierarchy&&!hiddenS3.GetComponentsInChildren<AudioSource>(true).Single(a=>a.name=="D7Sound").isPlaying,"Preloaded D7 started early");
        Vector3 originalRigPosition=rig.position;Transform originalBasis=move.headset;var basis=new GameObject("Temporary movement heading");SceneManager.MoveGameObjectToScene(basis,flow.gameObject.scene);
        Vector3 trackingLocal=flow.headset.localPosition;Quaternion trackingRotation=flow.headset.localRotation;
        Vector3 worldPosition=stage.transform.position;Quaternion worldRotation=stage.transform.rotation;
        bool originalEnabled=move.movementEnabled;
        try{
            move.headset=basis.transform;basis.transform.rotation=Quaternion.identity;
            Vector3 start=rig.position;move.Move(Vector2.zero,.05f);move.Move(new Vector2(.01f,0),.05f);
            Check(rig.position==start,"Stick neutral/dead zone drift");
            move.Move(Vector2.up,.05f);Vector3 delta=rig.position-start;
            Check(Mathf.Abs(delta.z-move.speed*.05f)<.0001f&&Mathf.Abs(delta.x)<.0001f,"Forward stick displacement");
            Check(Mathf.Abs(delta.y)<.0001f,"Stick moved physical height");
            basis.transform.rotation=Quaternion.Euler(0,90,0);start=rig.position;move.Move(Vector2.up,.05f);
            Check(Mathf.Abs((rig.position-start).x-move.speed*.05f)<.0001f,"Movement did not follow horizontal gaze");
            Check(flow.headset.localPosition==trackingLocal&&flow.headset.localRotation==trackingRotation,"Changed tracked headset local pose");
            Check(stage.transform.position==worldPosition&&stage.transform.rotation==worldRotation,"Stick moved the world instead of the rig");
            start=rig.position;move.movementEnabled=false;move.Move(Vector2.up,.05f);Check(rig.position==start,"Movement toggle ignored");move.movementEnabled=true;
            Check(flow.GoTo(1),"S3 transition rejected");start=rig.position;move.Move(Vector2.up,.05f);Check(rig.position==start,"Stick moved during transition");
            await Until(()=>flow.CurrentIndex==1&&!flow.Busy,"S3 activation");
            var d7=Audio(flow.ActiveStage,"D7Sound");Source(d7,"S3 knock the door");Check(d7.isPlaying,"D7 ambience did not start on S3 activation");
            Check(d7.transform.IsChildOf(flow.ActiveStage.GetComponentInChildren<S3Experience>().worldRoot),"D7 sound will not rotate with S3");
            Check(UnityEngine.Object.FindObjectsByType<OVRCameraRig>(FindObjectsSortMode.None).Length==1,"Duplicated XR rig");
            Check(UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(x=>x.isActiveAndEnabled)==1,"Audio listener count");
            rig.position=originalRigPosition;move.headset=originalBasis;
            Check(flow.GoTo(0),"Return S1 transition rejected");await Until(()=>flow.CurrentIndex==0&&!flow.Busy,"Return S1");
            Check(!Audio(flow.ActiveStage,"D4Sound").isPlaying,"D4 background restarted before opening on chapter return");
            return $"PASS {checks} checks: lower-left spawn outside corridor, stick dead zone / head-relative horizontal move / tracking preserved / transition pause, D2 D4 D7 spatial setup and runtime ambience, one XR rig and listener. Physical controller feel and headphones still require headset confirmation.";
        }finally{rig.position=originalRigPosition;move.headset=originalBasis;move.movementEnabled=originalEnabled;UnityEngine.Object.Destroy(basis);}
    }
}
