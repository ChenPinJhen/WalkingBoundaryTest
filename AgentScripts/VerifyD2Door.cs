using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using WalkingExperience.Production;

public static class VerifyD2Door
{
    static int checks;
    static void Check(bool condition,string message){if(!condition)throw new Exception(message);checks++;}
    static async Task Until(Func<bool> f,string label)
    {double end=EditorApplication.timeSinceStartup+45;while(!f()){if(EditorApplication.timeSinceStartup>end)throw new Exception(label);await Task.Delay(30);}}
    static async Task Frames(int count=5){int f=Time.frameCount;await Until(()=>Time.frameCount>f+count,"Frames stopped");}
    public static async Task<string> Play()
    {
        checks=0;var flow=UnityEngine.Object.FindFirstObjectByType<ProductionSceneFlow>();await Until(()=>flow.CurrentIndex==0&&!flow.Busy,"S1 startup");
        await Until(()=>flow.ReadyNextIndex==1,"S3 preloading");
        var s1=UnityEngine.Object.FindFirstObjectByType<S1S2Interaction>();var handoff=s1.GetComponent<S2S3Handoff>();var boundary=s1.boundary;
        var outside=flow.GetComponent<BoundaryOutsideView>();Check(outside,"Blue outside view missing");
        var s3=UnityEngine.Object.FindObjectsByType<S3Experience>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single();
        Check(!s3.gameObject.activeInHierarchy,"Preloaded S3 should stay hidden");
        s3.whiteRoomWaitSeconds=.35f;s3.flightSpeed=8f;s3.maximumLead=100f;s3.hoverAmplitude=0f;
        var realHead=flow.headset;var rig=realHead.GetComponentInParent<OVRCameraRig>().transform;
        Vector3 rigPosition=rig.position;Quaternion rigRotation=rig.rotation;
        var probe=new GameObject("Temporary S3 walkthrough probe");SceneManager.MoveGameObjectToScene(probe,flow.gameObject.scene);
        flow.headset=s3.headset=boundary.headset=probe.transform;
        probe.transform.position=boundary.transform.TransformPoint(new Vector3(-.5f,1.6f,0));
        try{
            var g=s1.d2DoorGrid;
            Check(g&&g.transform.parent==s1.gates.gates[1],"D2 grid missing");
            int reveals=0;g.Revealed+=x=>reveals++;
            var stop=s1.transform.TransformPoint(s1.flightStops[1].position);
            var w=boundary.walls.Single(x=>x.id==s1.contactWallIds[1]);
            Vector3 Eye(Vector3 pos){pos.y=1.6f;return pos;}
            var a=Eye(s1.doors[0].approachPoint.position);
            probe.transform.position=a;await Until(()=>s1.doors[0].IsOpen,"D1 open");
            Check(s1.Contacts==0,"D1 advanced early");
            probe.transform.position=Eye(s1.gates.gates[0].position)-s1.gates.gates[0].forward*.25f;await Frames();
            Check(s1.Contacts==1,"D1 contact");
            probe.transform.position=Eye(s1.doors[1].approachPoint.position);
            await Until(()=>s1.doors[1].IsOpen,"D2 animation");
            Check(s1.Contacts==1&&!g.Visible,"D2 fired from approach");
            Check(boundary.DistanceToSolid(w,boundary.transform.InverseTransformPoint(stop),1)>.9f,"old wall unexpectedly near");
            probe.transform.position=Eye(stop);await Frames();
            Check(s1.Contacts==2&&s1.GuideIndex==2&&g.Visible,"D2 trigger");
            Check(!outside.Outside&&reveals==1,"blue or wrong count");
            await Frames(15);Check(reveals==1&&s1.Contacts==2,"held retrigger");
            Check(s1.IsTravelling,"not moving towards D3");
            probe.transform.position=Eye(s1.doors[2].approachPoint.position);
            await Until(()=>s1.doors[2].IsOpen,"D3 animation");
            Check(!g.Visible&&boundary.CompletedSteps==2,"grid or shrink");
            return $"PASS {checks} D2 stop, D1 to D3, real speed/lead, grid, single reveal and original shrink";
        }
        finally
        {
            flow.headset=realHead;if(s3)s3.headset=realHead;if(boundary)boundary.headset=realHead;
            UnityEngine.Object.Destroy(probe);
        }
    }
}


