using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using WalkingExperience.Production;
public static class VerifyDoorGates
{
    static int checks;
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);checks++;}
    static async Task Until(Func<bool> f,string label){double end=EditorApplication.timeSinceStartup+45;while(!f()){if(EditorApplication.timeSinceStartup>end)throw new Exception(label);await Task.Delay(35);}}
    static async Task Frames(){int frame=Time.frameCount;await Until(()=>Time.frameCount>frame+3,"Frames stopped");}
    public static async Task<string> Play()
    {
        checks=0;var flow=UnityEngine.Object.FindFirstObjectByType<ProductionSceneFlow>();await Until(()=>flow.CurrentIndex==0&&!flow.Busy,"Initial stage");
        var s=UnityEngine.Object.FindFirstObjectByType<S1S2Interaction>();var b=s.boundary;var original=b.headset;
        var probe=new GameObject("Temporary door probe");b.headset=probe.transform;probe.transform.position=b.transform.TransformPoint(new Vector3(-0.5f,1.6f,0));
        try
        {
            Check(s.doors.Length==5,"Five door bindings");
            for(int i=1;i<5;i++)Check(!s.doors[i].Started,"Later door opened early");
            s.maximumLead=100f;s.speed=10f;
            for(int i=0;i<5;i++)
            {
                var gate=s.doors[i];
                await Until(()=>gate.Started,"Butterfly did not reach D"+(i+1));
                Check(Vector3.Distance(s.butterfly.position,gate.approachPoint.position)<=gate.arrivalRadius+0.06f,"Door opened away from butterfly");
                for(int j=i+1;j<5;j++)Check(!s.doors[j].Started,"Later door started without butterfly");
                await Until(()=>gate.IsOpen,"Door animation did not finish");
                Check(gate.animator.GetCurrentAnimatorStateInfo(0).normalizedTime>=1f,"Animation completion state");
                if(i<3)
                {
                    var wall=b.walls.Find(w=>w.id==s.contactWallIds[i]);Vector3 p=b.Origin(wall,b.CompletedSteps)+wall.Along*wall.Length*0.5f+Vector3.up*1.6f;
                    probe.transform.position=b.transform.TransformPoint(p+wall.Inward*0.29f);await Frames();Check(s.Contacts==i+1,"Grid contact");
                    probe.transform.position=b.transform.TransformPoint(p+wall.Inward*0.7f);await Frames();
                }
                else if(i==3)
                {
                    var wall=b.walls.Find(w=>w.openings.Exists(d=>d.id==s.d4OpeningId));var door=wall.openings.Find(d=>d.id==s.d4OpeningId);
                    Vector3 p=b.Origin(wall,b.CompletedSteps)+wall.Along*door.center+Vector3.up*1.6f;
                    probe.transform.position=b.transform.TransformPoint(p+wall.Inward*0.12f);await Frames();
                    probe.transform.position=b.transform.TransformPoint(p-wall.Inward*0.12f);await Frames();Check(s.InCorridor,"D4 crossing");
                }
            }
            Check(flow.CurrentIndex==0,"Door gate changed chapter unexpectedly");
            return $"PASS {checks} checks: all five doors wait for their butterfly approach point, preserve authored animation, finish before onward flight, and keep S1/D4/S2 sequence.";
        }
        finally{if(b)b.headset=original;UnityEngine.Object.Destroy(probe);}
    }
}
