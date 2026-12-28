using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using WalkingExperience.Production;

public static class VerifySpatialAudio
{
    static int checks;
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);checks++;}
    static async Task Until(Func<bool> ready){double end=EditorApplication.timeSinceStartup+30;while(!ready()){if(EditorApplication.timeSinceStartup>end)throw new Exception("Audio verification timed out");await Task.Delay(35);}}
    static async Task Frames(){int frame=Time.frameCount;await Until(()=>Time.frameCount>frame+5);}
    public static async Task<string> Play()
    {
        checks=0;
        var flow=UnityEngine.Object.FindFirstObjectByType<ProductionSceneFlow>();await Until(()=>flow.CurrentIndex==0&&!flow.Busy);
        var a=UnityEngine.Object.FindFirstObjectByType<S1S2Audio>();var s=a.interaction;var b=s.boundary;
        Check(s.Contacts==0,"Grid progress already changed before audio test");
        Check(a.MetroStarted&&a.metroSource.isPlaying,"D3 must play before any grid progress");
        var d1=b.GetComponentsInChildren<AudioSource>(true).Single(x=>x.name=="D1Sound");
        Check(d1.isPlaying,"D1Sound must play at scene start");
        Check(a.boundarySource&&a.boundarySource.clip.name=="S1 Boundry","Boundary source not connected");
        Check(!a.boundarySource.playOnAwake&&!a.boundarySource.loop,"Boundary should be one shot");
        Check(a.boundarySource.spatialize&&a.metroSource.spatialize,"Spatialization lost");
        Check(a.boundarySource.outputAudioMixerGroup.name=="Boundry","Boundary mixer route changed");
        Check(a.butterflySource.transform==s.butterfly,"Butterfly sound no longer follows butterfly");
        var headset=b.headset;var probe=new GameObject("Temporary boundary audio probe");
        var flags=b.walls.ToDictionary(w=>w.id,w=>w.active);var notifications=new List<string>();
        Action<string> record=id=>notifications.Add(id);b.GridRevealed+=record;
        s.enabled=false;b.headset=probe.transform;
        Vector3 safe=b.transform.TransformPoint(new Vector3(-.5f,1.6f,0));probe.transform.position=safe;
        Vector3 Point(EditableBoundary.Wall wall)
        {
            float best=-1;Vector3 result=Vector3.zero;
            for(int k=1;k<10;k++)
            {
                float x=wall.Length*k/10f;if(b.IsOpening(wall,x,1.6f))continue;
                var p=b.Origin(wall,b.CompletedSteps)+wall.Along*x+Vector3.up*1.6f+wall.Inward*.29f;
                float clearance=b.walls.Where(w=>w.active&&w.id!=wall.id).Select(w=>b.DistanceToSolid(w,p,b.CompletedSteps)).DefaultIfEmpty(10f).Min();
                if(clearance>best){best=clearance;result=b.transform.TransformPoint(p);}
            }
            Check(best>=0,"No solid sample point on "+wall.name);return result;
        }
        try
        {
            await Frames();a.boundarySource.Stop();notifications.Clear();
            int metroSample=a.metroSource.timeSamples;await Frames();
            Check(a.metroSource.timeSamples!=metroSample,"D3 ambience restarted every frame or is not advancing");
            var wall=b.walls.Single(w=>w.id==s.contactWallIds[0]);var target=Point(wall);
            probe.transform.position=target;await Frames();
            Check(notifications.Count(id=>id==wall.id)==1,"First grid approach should raise one event");
            Check(a.boundarySource.isPlaying,"First grid reveal did not play audio");
            await Frames();Check(notifications.Count(id=>id==wall.id)==1,"Holding near grid repeatedly retriggered audio");
            b.InvalidateGeometry();await Frames();Check(notifications.Count(id=>id==wall.id)==1,"Mesh rebuild retriggered unchanged visible wall");
            probe.transform.position=safe;await Frames();a.boundarySource.Stop();
            probe.transform.position=target;await Frames();
            Check(notifications.Count(id=>id==wall.id)==2,"Leaving and returning should replay");
            Check(a.boundarySource.isPlaying,"Returning to the grid did not replay audio");
            probe.transform.position=safe;await Frames();
            foreach(var w in b.walls)w.active=false;
            var corridor=b.walls.Single(w=>w.id==s.corridorWallIds[0]);corridor.active=true;
            a.boundarySource.Stop();probe.transform.position=Point(corridor);await Frames();
            Check(notifications.Contains(corridor.id)&&a.boundarySource.isPlaying,"S2 corridor grid is not connected to audio");
            a.enabled=false;await Frames();
            Check(!a.boundarySource.isPlaying&&!a.metroSource.isPlaying&&!a.butterflySource.isPlaying,"Disable cleanup failed");
            foreach(var w in b.walls)w.active=flags[w.id];probe.transform.position=safe;await Frames();
            a.enabled=true;await Frames();Check(a.MetroStarted&&a.metroSource.isPlaying,"Door ambience did not restart when S1S2 audio re-enabled");
            s.enabled=true;s.maximumLead=100f;s.speed=3f;
            await Until(()=>s.IsTravelling&&a.butterflySource.isPlaying);
            Check(a.butterflySource.isPlaying,"Moving butterfly became silent");
            await Until(()=>!s.IsTravelling);await Task.Delay(200);await Frames();
            Check(!a.butterflySource.isPlaying,"Hovering butterfly should be silent");
            return $"PASS {checks} checks: D1/D3 start before grid progress, one-shot grid reveal, no held/rebuild repeats, re-entry replay, S2 grid sound, spatial/mixer routes, butterfly travel/hover and disable/re-enable cleanup.";
        }
        finally
        {
            b.GridRevealed-=record;if(b)b.headset=headset;
            foreach(var w in b.walls)w.active=flags[w.id];s.enabled=true;
            UnityEngine.Object.Destroy(probe);
        }
    }
}
