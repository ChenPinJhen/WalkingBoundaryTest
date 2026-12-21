using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using WalkingExperience.Production;

public static class VerifyS1S2
{
    static int count;
    static void Check(bool value,string message){if(!value)throw new Exception(message);count++;}
    static async Task Frames(int n=3){int f=Time.frameCount;double end=EditorApplication.timeSinceStartup+15;while(Time.frameCount<f+n){if(EditorApplication.timeSinceStartup>end)throw new Exception("Frames stalled");await Task.Delay(25);}}
    public static async Task<string> Play()
    {
        count=0;var flow=UnityEngine.Object.FindFirstObjectByType<ProductionSceneFlow>();
        double end=EditorApplication.timeSinceStartup+30;
        while(flow.CurrentIndex!=0||flow.Busy){if(EditorApplication.timeSinceStartup>end)throw new Exception("Initial stage timeout");await Task.Delay(30);}
        var interaction=UnityEngine.Object.FindFirstObjectByType<S1S2Interaction>();Check(interaction,"Missing interaction");
        var b=interaction.boundary;var original=b.headset;var probe=new GameObject("Temporary S1 S2 probe");b.headset=probe.transform;
        try
        {
            Check(!interaction.gates.gates[3].gameObject.activeSelf,"D4 initially hidden");
            Check(b.walls.Find(w=>w.id==interaction.contactWallIds[0]).Length>4,"D1 full edge");
            Check(b.walls.Find(w=>w.id==interaction.contactWallIds[2]).Length>4,"D3 full edge");
            for(int i=0;i<3;i++)
            {
                var w=b.walls.Find(w=>w.id==interaction.contactWallIds[i]);
                Vector3 point=b.Origin(w,b.CompletedSteps)+w.Along*w.Length*0.5f+Vector3.up*1.6f;
                probe.transform.position=b.transform.TransformPoint(point+w.Inward*0.29f);await Frames();
                Check(interaction.Contacts==i+1,"Expected contact "+i);
                Check(interaction.GuideIndex==i+1,"Butterfly must advance without reaching outside waypoint");
                Check(b.CompletedSteps==i&&b.HiddenStepPending,"Visible grid must not move");
                await Frames();Check(b.CompletedSteps==i,"Standing near grid must not apply shrink");
                if(i<2)Check(!interaction.gates.gates[3].gameObject.activeSelf,"D4 appeared early");
                else {Check(interaction.gates.gates[3].gameObject.activeSelf,"D4 must appear at D3 contact");Check(!interaction.gates.gates[0].gameObject.activeSelf&&!interaction.gates.gates[1].gameObject.activeSelf,"D1/D2 must disappear");}
                probe.transform.position=b.transform.TransformPoint(point+w.Inward*0.7f);await Frames();
                Check(b.CompletedSteps==i+1&&!b.HiddenStepPending,"Retreated grid must apply pending shrink");
                Check(Mathf.Abs(b.Offset(w,b.CompletedSteps)-0.15f)<0.0001f,"Shrink exactly 0.15m");
            }
            var d4=b.walls.First(w=>w.openings.Any(d=>d.id==interaction.d4OpeningId));var door=d4.openings.First();
            Vector3 crossing=b.Origin(d4,b.CompletedSteps)+d4.Along*door.center+Vector3.up*1.6f;
            probe.transform.position=b.transform.TransformPoint(crossing+d4.Inward*0.12f);await Frames();
            probe.transform.position=b.transform.TransformPoint(crossing-d4.Inward*0.12f);await Frames();
            Check(interaction.InCorridor,"D4 must enter S2");Check(flow.CurrentIndex==0,"D4 must not load pink scene");
            Check(interaction.explorationWallIds.All(id=>!b.walls.Find(w=>w.id==id).active),"S1 grids disabled in S2");
            Check(interaction.corridorWallIds.All(id=>b.walls.Find(w=>w.id==id).active),"S2 grids enabled");
            var tv=b.walls.Find(w=>w.id==interaction.tvWallId);Check(Mathf.Abs(tv.a.x-4f)<0.001f,"S2 end must use original S1 boundary");
            Vector3 tvPoint=b.Origin(tv,b.CompletedSteps)+tv.Along*tv.Length*0.5f+Vector3.up*1.6f;
            probe.transform.position=b.transform.TransformPoint(tvPoint+tv.Inward*0.29f);await Frames();
            Check(interaction.TVTriggered&&b.CompletedSteps==3,"TV queues hidden shrink");
            probe.transform.position=b.transform.TransformPoint(tvPoint+tv.Inward*0.7f);await Frames();
            Check(b.CompletedSteps==4,"TV hidden shrink applied");
            Check(interaction.butterfly.GetComponentsInChildren<WalkingBoundary>(true).Length==0,"Legacy controller copied");
            Check(interaction.butterfly.GetComponentsInChildren<Animator>(true).Length>0,"TestData flight animation missing");
            return $"PASS {count} S1/S2 checks: full edges, ordered contacts, no visible shrink, guide advances, D4 gating/disappearance, D4 enters S2 in same scene, corridor grids, original end boundary, TV shrink and source butterfly animation.";
        }
        finally {if(b)b.headset=original;UnityEngine.Object.Destroy(probe);}
    }
}
