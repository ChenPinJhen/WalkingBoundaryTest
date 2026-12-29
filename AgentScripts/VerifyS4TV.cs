using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using WalkingExperience.Production;

public static class VerifyS4TV
{
    static int checks;
    static void Check(bool condition,string message){if(!condition)throw new Exception(message);checks++;}
    static async Task Until(Func<bool> f,string label)
    {double end=EditorApplication.timeSinceStartup+110;while(!f()){if(EditorApplication.timeSinceStartup>end)throw new Exception(label);await Task.Delay(30);}}
    static async Task Frames(int count=5){int f=Time.frameCount;await Until(()=>Time.frameCount>f+count,"Frames stopped");}
    public static async Task<string> Play()
    {
        checks=0;var flow=UnityEngine.Object.FindFirstObjectByType<ProductionSceneFlow>();await Until(()=>flow.CurrentIndex==0&&!flow.Busy,"S1 startup");
        await Until(()=>flow.ReadyNextIndex==1,"S3 preloading");
        var s1=UnityEngine.Object.FindFirstObjectByType<S1S2Interaction>();var handoff=s1.GetComponent<S2S3Handoff>();var boundary=s1.boundary;
        var outside=flow.GetComponent<BoundaryOutsideView>();Check(outside,"Blue outside view missing");
        var s3=UnityEngine.Object.FindObjectsByType<S3Experience>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single();
        Check(!s3.gameObject.activeInHierarchy,"Preloaded S3 should stay hidden");
        s3.whiteRoomWaitSeconds=2f;s3.flightSpeed=8f;s3.maximumLead=100f;s3.hoverAmplitude=0f;
        var realHead=flow.headset;var rig=realHead.GetComponentInParent<OVRCameraRig>().transform;
        Vector3 rigPosition=rig.position;Quaternion rigRotation=rig.rotation;
        var probe=new GameObject("Temporary S3 walkthrough probe");SceneManager.MoveGameObjectToScene(probe,flow.gameObject.scene);
        flow.headset=s3.headset=boundary.headset=probe.transform;
        probe.transform.position=boundary.transform.TransformPoint(new Vector3(-.5f,1.6f,0));
        s1.maximumLead=100f;s1.speed=10f;
        try
        {
            for(int i=0;i<3;i++)
            {
                var w=boundary.walls.Single(x=>x.id==s1.contactWallIds[i]);var p=boundary.Origin(w,boundary.CompletedSteps)+w.Along*w.Length*.5f+Vector3.up*1.6f;
                probe.transform.position=boundary.transform.TransformPoint(p+w.Inward*.29f);await Frames();Check(s1.Contacts==i+1,"S1 grid contact");
                if(i==0)
                {
                    probe.transform.position=boundary.transform.TransformPoint(p-w.Inward*.05f);await Frames();
                    Check(outside.Outside&&Camera.main.cullingMask==0&&Camera.main.backgroundColor==Color.blue,"S1 crossed grid did not show solid blue");
                    probe.transform.position=boundary.transform.TransformPoint(p+w.Inward*.29f);await Frames();Check(!outside.Outside&&Camera.main.cullingMask!=0,"S1 return did not restore camera");
                }
                probe.transform.position=boundary.transform.TransformPoint(p+w.Inward*.7f);await Frames();
            }
            var d4=boundary.walls.Single(w=>w.openings.Any(o=>o.id==s1.d4OpeningId));var o4=d4.openings.Single(o=>o.id==s1.d4OpeningId);
            await Until(()=>s1.doors[3].IsOpen,"D4 must open before crossing");
            var p4=boundary.Origin(d4,boundary.CompletedSteps)+d4.Along*o4.center+Vector3.up*1.6f;
            probe.transform.position=boundary.transform.TransformPoint(p4+d4.Inward*.12f);await Frames();
            probe.transform.position=boundary.transform.TransformPoint(p4-d4.Inward*.12f);await Frames();Check(s1.InCorridor,"D4 into S2");
            await Until(()=>s1.doors[4].IsOpen,"D5 butterfly opening");
            Check(!handoff.Started,"Door closed before entering white room");
            var doorPosition=handoff.doorAnchor.position;var doorRotation=handoff.doorAnchor.rotation;
            var tv=s3.sequence.screen;
            Check(handoff.ShowingS3Room&&tv.gameObject.activeInHierarchy,"S3 TV missing before threshold");
            Check(!s3.gameObject.activeInHierarchy,"Sequence started early");
            Check(handoff.doorAnchor.GetComponentsInChildren<Renderer>(true).All(r=>r.forceRenderingOff),"Duplicate S2 geometry");
            var tvCenter=tv.bounds.center;
            var look=doorPosition+doorRotation*new Vector3(-.25f,1.5f,.32f);
            void Capture(string name,Vector3 eye,Vector3 aim)
            {
                var go=new GameObject("Room probe");
                var c=go.AddComponent<Camera>();c.fieldOfView=84;c.nearClipPlane=.02f;
                go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().allowXRRendering=false;
                var rt=RenderTexture.GetTemporary(640,440,24);
                var prev=RenderTexture.active;
                var tex=new Texture2D(640,440,TextureFormat.RGB24,false);
                try{
                    go.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye));
                    c.targetTexture=rt;c.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,640,440),0,0);tex.Apply();
                    System.IO.File.WriteAllBytes("Docs/images/Room-"+name+".png",tex.EncodeToPNG());
                }finally{c.targetTexture=null;RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(tex);UnityEngine.Object.Destroy(go);}
            }
            probe.transform.position=handoff.doorAnchor.TransformPoint(new Vector3(handoff.entryArea.center.x,1.6f,handoff.entryArea.center.z));
            await Until(()=>handoff.Started,"White room entry did not close door");
            Check(flow.CurrentIndex==0,"Chapter changed before closing door");
            await Until(()=>flow.CurrentIndex==1&&!flow.Busy,"S2 closed-door handoff");
            Check(s3.CurrentStep==S3Experience.Step.WhiteRoomWaiting,"S3 did not begin at closed-door waiting");
            Check(s3.sequence.screen==tv&&tv.gameObject.activeInHierarchy&&Vector3.Distance(tv.bounds.center,tvCenter)<.001f,"TV swapped or moved");
            var stage=s3.GetComponentInParent<ProductionStage>();
            Check(Vector3.Distance(stage.transitionAnchor.position,doorPosition)<.002f,"Door anchor position jumped");
            Check(Quaternion.Angle(stage.transitionAnchor.rotation,doorRotation)<.1f,"Door anchor orientation jumped");
            Check(!SceneManager.GetSceneByPath("Assets/Production/Scenes/World_S1S2.unity").isLoaded,"Old world not unloaded");
            Check(Vector3.Distance(rig.position,rigPosition)<.001f&&Quaternion.Angle(rig.rotation,rigRotation)<.1f,"Physical rig moved during handoff");
            var vp=s3.sequence.GetComponent<UnityEngine.Video.VideoPlayer>();
            Check(vp&&vp.clip==s3.video&&vp.clip.audioTrackCount==1,"Video missing");
            await Until(()=>(vp.isPlaying||s3.sequence.ManualPlayback)&&vp.texture&&vp.time>3,"TV playback");
            Check(tv.sharedMaterial.mainTexture==vp.texture&&tv.sharedMaterial.shader.name=="Walking Experience/CRT Video","Screen texture");
            var tvEye=tv.bounds.center-s3.sequence.transform.right*.54f;
            Capture("TV",tvEye,tv.bounds.center);
            Debug.Log("TV verification at "+vp.time+" manual="+s3.sequence.ManualPlayback);
            double began=Time.realtimeSinceStartupAsDouble-vp.time;
            async Task Watch(double target){
                while(Time.realtimeSinceStartupAsDouble-began<target){
                  if(s3.sequence.door.enabled)throw new Exception("Early D5 at "+(Time.realtimeSinceStartupAsDouble-began));
                  await Task.Delay(100);
                }
                var src=tv.GetComponent<AudioSource>();
                System.IO.File.AppendAllText("Temp/TVTest.txt",$"wall {Time.realtimeSinceStartupAsDouble-began:F2} video {vp.time:F2} frame {vp.frame} audio {(src?src.time:0):F2}\\n");
            }
            for(int n=5;n<=30;n+=5)await Watch(n);
            await Watch(34);Capture("TVmid",tvEye,tv.bounds.center);
            Check(s3.CurrentStep==S3Experience.Step.WhiteRoomWaiting,"Early D5 opening");
            for(int n=40;n<=60;n+=5)await Watch(n);
            await Watch(64);Check(vp.time>62,"video stalled "+vp.time);
            Check(!s3.sequence.door.enabled,"Door opened before end");
            await Until(()=>s3.CurrentStep==S3Experience.Step.EnterPinkHall,"Wait seconds and open animation");
            Check(s3.sequence.door.GetCurrentAnimatorStateInfo(0).normalizedTime>=1f,"Door not fully open");
            probe.transform.position=s3.worldRoot.TransformPoint(new Vector3(1.05f,1.6f,-1.52f));await Frames();
            Check(s3.CurrentStep==S3Experience.Step.GuideDoor06,"Entering pink hall did not start guidance");
            Check(s3.clocksAnimator.enabled&&s3.door06Animator.enabled&&s3.door07Animator.enabled,"Hall animations not activated");
            int grid6=0;Action<S3GridPlane> note=g=>grid6++;s3.door06Grid.Revealed+=note;
            probe.transform.position=s3.door06Grid.transform.TransformPoint(new Vector3(0,.5f,.29f));await Frames();
            Check(s3.Door06Visited&&s3.CurrentStep==S3Experience.Step.GuideDoor07,"Door06 grid did not advance butterfly");
            Check(s3.boundarySource.isPlaying,"S3 grid sound missing");
            probe.transform.position=s3.door06Grid.transform.TransformPoint(new Vector3(0,.5f,-.05f));await Frames();
            Check(outside.Outside&&Camera.main.cullingMask==0,"S3 door grid crossing did not show blue");
            probe.transform.position=s3.door06Grid.transform.TransformPoint(new Vector3(0,.5f,.29f));await Frames();Check(!outside.Outside,"S3 return did not restore view");
            await Frames();Check(grid6==1,"Held grid retriggered");s3.door06Grid.Revealed-=note;
            probe.transform.position=s3.worldRoot.TransformPoint(new Vector3(1.05f,1.6f,.3f));await Frames();
            probe.transform.position=s3.door07Grid.transform.TransformPoint(new Vector3(0,.5f,.29f));await Frames();
            Check(s3.Door07Visited&&s3.CurrentStep>=S3Experience.Step.ApproachWall,"Door07 grid did not advance to wall");
            probe.transform.position=s3.transform.TransformPoint(new Vector3(s3.climbWallX+s3.wallApproachDistance,1.6f,.7f));
            await Until(()=>s3.CurrentStep==S3Experience.Step.RotatingRoom,"Butterfly did not fly up wall and start rotation");
            float held=s3.RotationProgress;await Frames(12);Check(Mathf.Abs(s3.RotationProgress-held)<.0001f,"Standing still rotated world");
            Vector3 start=s3.transform.InverseTransformPoint(probe.transform.position);
            probe.transform.position=s3.transform.TransformPoint(new Vector3(start.x,1f,start.z));await Frames();
            Check(s3.RotationProgress<.001f,"Crouching advanced rotation");
            probe.transform.position=s3.transform.TransformPoint(start);await Frames();
            for(int i=1;i<=10;i++)
            {probe.transform.position=s3.transform.TransformPoint(start+Vector3.left*((s3.rotationWalkDistance+s3.movementDeadZone+.001f)*i/10));await Frames(2);}
            await Until(()=>s3.CurrentStep==S3Experience.Step.WallWalking,"Rotation did not finish at 90 degrees");
            Check(Mathf.Abs(Quaternion.Angle(Quaternion.identity,s3.worldRoot.localRotation)-90f)<.01f,"Room is not exactly 90 degrees");
            Check(Vector3.Dot(s3.worldRoot.TransformDirection(Vector3.right),s3.transform.up)>.999f,"Climb wall did not become upward-facing floor");
            Check(!outside.Outside,"Legal wall-walking pose incorrectly shows blue");
            Check(s3.tunnelAnimator.enabled,"Tunnel animation not activated");
            var ceiling=s3.ceilingGrid;Vector3 center=ceiling.transform.TransformPoint(new Vector3(ceiling.openingCenter.x,ceiling.openingCenter.y,0));Vector3 normal=ceiling.transform.forward;
            Vector3 standing=center+s3.transform.up*(1.6f-s3.HeadHeight(center));
            probe.transform.position=standing+normal*.18f;await Frames();probe.transform.position=standing-normal*.18f;await Frames();
            Check(s3.CurrentStep==S3Experience.Step.WallWalking,"Standing crossing incorrectly completed S3");
            Check(outside.Outside,"Standing outside aperture did not show blue");
            Vector3 solid=ceiling.transform.TransformPoint(new Vector3(ceiling.openingCenter.x,ceiling.openingCenter.y+ceiling.openingSize.y*.5f+.15f,0));
            probe.transform.position=solid+normal*.18f;await Frames();probe.transform.position=solid-normal*.18f;await Frames();
            Check(s3.CurrentStep==S3Experience.Step.WallWalking,"Crossing solid ceiling incorrectly completed S3");
            Check(outside.Outside,"Solid ceiling crossing did not show blue");
            int exits=0;s3.TunnelEntered+=()=>exits++;
            Check(s3.HeadHeight(center)<=s3.crouchHeadHeight,"Opening center does not fit configured crouch height");
            probe.transform.position=center+normal*.18f;await Frames();probe.transform.position=center-normal*.18f;await Frames();
            Check(s3.CurrentStep==S3Experience.Step.TunnelEntered&&exits==1,"Valid crouch opening crossing did not finish");
            Check(!outside.Outside&&Camera.main.cullingMask!=0,"Valid crouched opening was blocked by blue view");
            await Frames();Check(exits==1,"Tunnel exit fired repeatedly");
            Check(!s3.clocksGroup.activeSelf,"Hidden clocks still running after tunnel entry");
            Check(flow.CurrentIndex==1,"S3 unexpectedly skipped to next unfinished chapter");
            Check(Vector3.Distance(rig.position,rigPosition)<.001f&&Quaternion.Angle(rig.rotation,rigRotation)<.1f,"World rotation altered physical rig");
            var link=s3.GetComponent<S4TunnelLink>();
            Check(link.RoomVisible,"Room not revealed");
            var room=UnityEngine.Object.FindFirstObjectByType<S4Room.S4Controls>();Check(room,"S4 not active");
            var t=link.tunnel;var model=s3.sequence.transform;
            var sill=model.TransformPoint(link.sill); var face=-model.forward;
            var floor=room.GetComponentsInChildren<Renderer>(true).Single(r=>r.name=="S4_Floor");
            Check(Mathf.Abs(floor.bounds.max.y-sill.y)<.005f,"Floor seam "+floor.bounds.max.y+" "+sill.y);
            Check(Quaternion.Angle(room.GetComponentInParent<ProductionStage>().transform.rotation,model.rotation)<.01f,"orientation");
            probe.transform.position=sill+Vector3.up*.7f-face*.65f;await Frames();
            Capture("Tunnel",probe.transform.position,sill+Vector3.up*.6f+face);
            probe.transform.position=sill+Vector3.up*.7f+face*.16f;
            await Until(()=>flow.CurrentIndex==2&&!flow.Busy,"enter S4");
            Check(t&&t.gameObject.activeInHierarchy&&t.gameObject.scene==flow.ActiveStage.gameObject.scene,"tunnel lost");
            Check(Vector3.Distance(rig.position,rigPosition)<.001f&&!outside.Outside,"rig shift");
            Capture("S4",sill+Vector3.up*1.36f+face*.54f,floor.bounds.center+Vector3.up*1.12f);
            return $"PASS {checks} checks: S4 TV continuity, floor seam, tunnel retained. S1→S2→closed D5→aligned S3 handoff, timed opening, both door grids/audio, butterfly ascent, movement-only 90° roll, standing/solid rejection, crouched aperture crossing, single completion and fixed XR rig.";
        }
        finally
        {
            flow.headset=realHead;if(s3)s3.headset=realHead;if(boundary)boundary.headset=realHead;
            UnityEngine.Object.Destroy(probe);
        }
    }
}




