using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using WalkingExperience.Production;

public static class VerifyTunnelLink
{
    static int checks;
    static void Check(bool condition,string message){if(!condition)throw new Exception(message);checks++;}
    static async Task Until(Func<bool> f,string label)
    {double end=EditorApplication.timeSinceStartup+110;while(!f()){if(EditorApplication.timeSinceStartup>end)throw new Exception(label);await Task.Delay(30);}}
    static async Task Frames(int count=5){int f=Time.frameCount;await Until(()=>Time.frameCount>f+count,"Frames stopped");}
    public static async Task<string> Play()
    {
        checks=0;var flow=UnityEngine.Object.FindFirstObjectByType<ProductionSceneFlow>();        var outside=flow.GetComponent<BoundaryOutsideView>();Check(outside,"Blue outside view missing");
        var s3=UnityEngine.Object.FindObjectsByType<S3Experience>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single();
        var realHead=flow.headset;var rig=realHead.GetComponentInParent<OVRCameraRig>().transform;
        Vector3 rigPosition=rig.position;Quaternion rigRotation=rig.rotation;
        var probe=new GameObject("Temporary S3 walkthrough probe");SceneManager.MoveGameObjectToScene(probe,flow.gameObject.scene);
        flow.headset=s3.headset=probe.transform;
        try {
        var stage=s3.GetComponentInParent<ProductionStage>();
        probe.transform.position=s3.transform.TransformPoint(new Vector3(1,1.6f,.7f));
        s3.BeginRotation();
        probe.transform.position+=s3.transform.TransformVector(Vector3.left*(s3.rotationWalkDistance+s3.movementDeadZone+.002f));
        await Frames();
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
            return $"PASS {checks} checks: floor seam and tunnel retained, movement-only 90° roll, standing/solid rejection, crouched aperture crossing, single completion and fixed XR rig.";
        }
        finally
        {
            flow.headset=realHead;if(s3)s3.headset=realHead;
            UnityEngine.Object.Destroy(probe);
        }
    }
}




