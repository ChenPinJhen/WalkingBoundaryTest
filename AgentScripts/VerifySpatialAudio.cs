using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using WalkingExperience.Production;
public static class VerifySpatialAudio
{
    static int checks;
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);checks++;}
    static async Task Until(Func<bool> ready){double end=EditorApplication.timeSinceStartup+30;while(!ready()){if(EditorApplication.timeSinceStartup>end)throw new Exception("Audio verification timed out");await Task.Delay(30);}}
    static async Task Frames(){int frame=Time.frameCount;await Until(()=>Time.frameCount>frame+3);}
    public static async Task<string> Play()
    {
        checks=0;var flow=UnityEngine.Object.FindFirstObjectByType<ProductionSceneFlow>();await Until(()=>flow.CurrentIndex==0&&!flow.Busy);
        var audio=UnityEngine.Object.FindFirstObjectByType<S1S2Audio>();Check(audio,"Audio component missing");
        var s=audio.interaction;var b=s.boundary;var original=b.headset;var probe=new GameObject("Temporary audio probe");
        b.headset=probe.transform;probe.transform.position=b.transform.TransformPoint(new Vector3(-0.5f,1.6f,0));
        try
        {
            Check(!audio.metroSource.isPlaying&&!audio.MetroStarted,"Metro played before D2");
            Check(audio.butterflySource.transform==s.butterfly,"Butterfly sound does not follow butterfly");
            Check(audio.butterflySource.spatialize&&audio.metroSource.spatialize,"Spatialization disabled");
            Check(!audio.butterflySource.playOnAwake&&!audio.metroSource.playOnAwake,"Unconditional playback still enabled");
            s.maximumLead=100f;s.speed=3f;await Until(()=>s.IsTravelling&&audio.butterflySource.isPlaying);
            Check(audio.butterflySource.isPlaying,"Flight sound not playing during travel");
            await Until(()=>!s.IsTravelling);await Task.Delay(200);await Frames();
            Check(!audio.butterflySource.isPlaying,"Stationary hovering must be silent");
            for(int i=0;i<2;i++)
            {
                var w=b.walls.Find(w=>w.id==s.contactWallIds[i]);var p=b.Origin(w,b.CompletedSteps)+w.Along*w.Length*0.5f+Vector3.up*1.6f;
                probe.transform.position=b.transform.TransformPoint(p+w.Inward*0.29f);await Frames();
                Check(s.Contacts==i+1,"Expected contact not reached");
                if(i==0)Check(!audio.metroSource.isPlaying,"Metro played at D1");
                else Check(audio.MetroStarted&&audio.metroSource.isPlaying,"Metro did not start at D2");
                probe.transform.position=b.transform.TransformPoint(p+w.Inward*0.7f);await Frames();
            }
            int sample=audio.metroSource.timeSamples;await Task.Delay(150);await Frames();Check(audio.metroSource.timeSamples>sample,"Metro continuously restarted");
            audio.enabled=false;await Frames();Check(!audio.metroSource.isPlaying&&!audio.butterflySource.isPlaying,"Playback not stopped when disabled");
            return $"PASS {checks} audio checks: travel/hover gating, following source, D2 trigger, no early/repeated metro playback, spatialization and disable cleanup.";
        }
        finally{if(b)b.headset=original;UnityEngine.Object.Destroy(probe);}
    }
}
