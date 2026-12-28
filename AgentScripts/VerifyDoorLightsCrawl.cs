using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEditor;
using UnityEngine.SceneManagement;
using WalkingExperience.Production;
public static class VerifyDoorLightsCrawl
{
    static int checks;
    static void Check(bool value,string text){if(!value)throw new Exception(text);checks++;}
    static async Task Until(Func<bool> f,string text){double end=EditorApplication.timeSinceStartup+40;while(!f()){if(EditorApplication.timeSinceStartup>end)throw new Exception(text);await Task.Delay(25);}}
    static async Task Frames(int count=4){int f=Time.frameCount;await Until(()=>Time.frameCount>f+count,"Frame loop stopped");}
    public static async Task<string> Play()
    {
        checks=0;var flow=UnityEngine.Object.FindFirstObjectByType<ProductionSceneFlow>();await Until(()=>flow.CurrentIndex==0&&!flow.Busy&&flow.ReadyNextIndex==1,"Initial stage");
        var a=flow.ActiveStage.GetComponentInChildren<S1S2Atmosphere>();
        Check(a.doorLights.GroupBy(d=>d.slot).All(g=>g.Count()<=4)&&a.doorLights.All(d=>d.anchor&&d.intensity>0&&d.range>0)&&a.doorLights.Select(d=>d.slot).Distinct().Count()==5,"door configuration");
        Check(a.worldBrightness<.02f&&a.mainLight.intensity==0,"Dark environment/main light not applied");
        Check(a.fogStart==1.2f&&a.fogEnd==4.5f&&RenderSettings.fog,"Near-black distance fog not applied");
        Check(a.butterflyLight.isActiveAndEnabled&&a.butterflyLight.intensity>1,"Butterfly light disabled");
        foreach(string shader in new[]{"Walking Experience/S1S2 Atmosphere Door","Walking Experience/S3 Atmosphere Surface"})Check(!ShaderUtil.ShaderHasError(Shader.Find(shader)),"Shader compilation: "+shader);
        var originalKeyboard=Keyboard.current;Keyboard keyboard=null;bool keyboardTested=false;
        try{
            if(!XRSettings.isDeviceActive)
            {
                keyboardTested=true;
                var sim=UnityEngine.Object.FindFirstObjectByType<ProductionRigSimulator>();var rig=sim.GetComponent<OVRCameraRig>();
                float y=rig.trackingSpace.localPosition.y;var root=sim.transform.position;var rotation=rig.trackingSpace.localRotation;
                keyboard=InputSystem.AddDevice<Keyboard>();InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.C));await Frames();
                Check(Mathf.Abs(rig.trackingSpace.localPosition.y-(y-sim.editorStandingHeight+sim.editorCrouchHeight))<.01f,"Editor C key does not crouch");
                Check(sim.transform.position==root&&rig.trackingSpace.localRotation==rotation,"Crouching changed horizontal pose or rotation");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Frames();Check(Mathf.Abs(rig.trackingSpace.localPosition.y-y)<.01f,"Releasing C did not stand up");
                InputSystem.RemoveDevice(keyboard);keyboard=null;if(originalKeyboard!=null)originalKeyboard.MakeCurrent();
            }
            Check(flow.GoTo(1),"S3 selection");await Until(()=>flow.CurrentIndex==1&&!flow.Busy,"S3 stage");
            var s=UnityEngine.Object.FindFirstObjectByType<S3Experience>();var realHead=s.headset;var outside=flow.GetComponent<BoundaryOutsideView>();
            var probe=new GameObject("Temporary crawl alignment probe");SceneManager.MoveGameObjectToScene(probe,flow.gameObject.scene);s.headset=probe.transform;
            try{
                probe.transform.position=s.transform.TransformPoint(new Vector3(s.climbWallX+s.wallApproachDistance,1.6f,.7f));s.BeginRotation();
                probe.transform.position+=s.transform.TransformVector(Vector3.left*(s.rotationWalkDistance+s.movementDeadZone+.002f));await Frames();
                Check(s.CurrentStep==S3Experience.Step.WallWalking,"90 degree state not reached");
                Check(Mathf.Abs(Quaternion.Angle(s.worldRoot.localRotation,Quaternion.identity)-90f)<.01f,"World not rotated 90 degrees");
                foreach(var g in s.GetComponentsInChildren<S3GridPlane>(true))Check(g.transform.IsChildOf(s.worldRoot),"Grid does not rotate with room: "+g.name);
                var lights=flow.ActiveStage.GetComponentInChildren<S1S2Atmosphere>().doorLights;
                Check(lights.Select(d=>d.slot).Distinct().Count()==3,"S3 lights");
                foreach(var d in lights){
                  if(d.disabled||d.intensity<=0)continue;
                  int first=(int)Shader.GetGlobalVectorArray("_DoorGroups")[d.slot-5].x;
                  int offset=lights.TakeWhile(x=>x!=d).Count(x=>x.slot==d.slot&&!x.disabled&&x.intensity>0);
                  var pos=(Vector3)Shader.GetGlobalVectorArray("_DoorLightPos")[first+offset];
                  Check(Vector3.Distance(pos,d.anchor.TransformPoint(d.localOffset))<.002f,"light does not follow rotation "+d.name);
                }
                var hole=s.ceilingGrid;Check(Vector3.Dot(hole.transform.forward,s.transform.up)<.01f,"Ceiling grid did not become vertical");
                var center=hole.transform.TransformPoint(new Vector3(hole.openingCenter.x,hole.openingCenter.y,0));var normal=hole.transform.forward;
                Vector3 Height(float h)=>center+s.transform.up*(h-s.HeadHeight(center));
                probe.transform.position=Height(1.6f)+normal*.08f;await Frames();probe.transform.position=Height(1.6f)-normal*.08f;await Frames();
                Check(s.CurrentStep==S3Experience.Step.WallWalking&&outside.Outside,"Standing outside was incorrectly accepted");
                var edge=hole.transform.TransformPoint(new Vector3(hole.openingCenter.x,hole.openingCenter.y+hole.openingSize.y*.5f-.01f,0));
                probe.transform.position=edge+normal*.08f;await Frames();Check(hole.Visible,"Grid edge should still reveal");
                probe.transform.position=edge-normal*.08f;await Frames();Check(outside.Outside&&s.CurrentStep==S3Experience.Step.WallWalking,"Near-frame crossing bypassed margin");
                var crouch=Height(1.15f);probe.transform.position=crouch+normal*.08f;await Frames();
                Check(s.CanUseCrawlOpening(probe.transform.position),"Aligned 1.15m crouch still rejected");
                Check(!hole.Visible,"Grid covers clear opening center");Check(!outside.Outside,"Aligned crouch shows blue before opening");
                var lean=Height(s.CrawlLimit+.02f);
                probe.transform.position=lean+normal*.08f;await Frames();
                probe.transform.position=lean-normal*.12f;await Frames();
                Check(s.CurrentStep==S3Experience.Step.WallWalking&&!outside.Outside&&s.InCrawlAperture(probe.transform.position),"lean turns blue or completes too early "+s.CrawlStatus);
                probe.transform.position=Height(1.29f)-normal*.14f;await Frames();
                Check(s.CurrentStep==S3Experience.Step.TunnelEntered&&!outside.Outside,"Crouched exit did not complete / blue remains");
                Check(Camera.main.cullingMask!=0,"Scene view not restored after crouch exit");
            }finally{s.headset=realHead;UnityEngine.Object.Destroy(probe);}
            return $"PASS {checks} checks: dark light/fog settings, shader compilation, all six grids rotate 90 degrees, standing/frame rejection and door light binding and delayed 1.29m crouched passage without grid or blue view. Editor keyboard crouch exercised: {keyboardTested}; XR-active sessions intentionally keep real headset tracking.";
        }finally{if(keyboard!=null)InputSystem.RemoveDevice(keyboard);if(originalKeyboard!=null)originalKeyboard.MakeCurrent();}
    }
}
