using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using WalkingExperience.Production;

public static class VerifyProductionExperience
{
    static int checks;
    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); checks++; }
    public static string Geometry()
    {
        checks = 0;
        var go = EditorUtility.CreateGameObjectWithHideFlags("Boundary verification", HideFlags.HideAndDontSave, typeof(EditableBoundary));
        try
        {
            var b = go.GetComponent<EditableBoundary>();
            var w = new EditableBoundary.Wall { a = new Vector3(-1, 0, 0), b = new Vector3(1, 0, 0), height = 2.5f };
            b.walls.Add(w);
            Check(b.DistanceToSolid(w, new Vector3(0,1.6f,-0.29f),0) < 0.3f,"0.29m must reveal");
            Check(b.DistanceToSolid(w, new Vector3(0,1.6f,-0.31f),0) > 0.3f,"0.31m must remain hidden");
            Check(b.DistanceToSolid(w, new Vector3(2,1.6f,-0.1f),0) > 0.3f,"Finite endpoints must be respected");
            var door = new EditableBoundary.Opening { center = 1f, width = 0.8f, height = 2.1f };
            w.openings.Add(door);
            Check(b.IsOpening(w,1f,1.6f),"Door interior must be open");
            Check(b.DistanceToSolid(w,new Vector3(0,1.6f,-0.1f),0) > 0.3f,"Door center must not reveal an invisible full wall");
            Check(b.DistanceToSolid(w,new Vector3(0.8f,1.6f,-0.1f),0) < 0.3f,"Solid wall next to opening must reveal");
            foreach(var stroke in b.Lines(w,0))
            { var p=(stroke.a+stroke.b)*0.5f-w.a; Check(!b.IsOpening(w,Vector3.Dot(p,w.Along),p.y),"Grid line crosses doorway"); }
            door.enabled=false;
            Check(b.DistanceToSolid(w,new Vector3(0,1.6f,-0.1f),0) < 0.3f,"Closed door must restore solid grid");
            door.enabled=true;
            b.steps.Add(new EditableBoundary.ShrinkStep {wallId=w.id,distance=0.15f});
            b.steps.Add(new EditableBoundary.ShrinkStep {wallId=w.id,distance=0.15f});
            Check(Mathf.Abs(b.Offset(w,1)-0.15f)<0.0001f,"First 0.15m step");
            Check(Mathf.Abs(b.Offset(w,1,0.5f)-0.225f)<0.0001f,"Halfway cumulative preview");
            Check(Mathf.Abs(b.Offset(w,2)-0.3f)<0.0001f,"Cumulative shrink");
            Check(w.a==new Vector3(-1,0,0),"Preview mutated authored geometry");
            var rotated=new EditableBoundary.Wall{a=Vector3.zero,b=new Vector3(1,0,1),flipInward=true};
            b.steps.Add(new EditableBoundary.ShrinkStep{wallId=rotated.id,distance=0.15f});
            Check(Mathf.Abs((b.Origin(rotated,3)-rotated.a).magnitude-0.15f)<0.0001f,"Diagonal wall perpendicular offset");
            Check(b.CompleteNextStep() && b.CompletedSteps==1,"Runtime event step");
            b.ResetSteps(); Check(b.CompletedSteps==0,"Reset");
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/S1/Ready/S1_VR.prefab");
            var saved=asset.GetComponent<EditableBoundary>();
            Check(saved && saved.walls.Count==6 && saved.steps.Count==4,"Prefab configuration must persist");
            Check(saved.gridMaterial && saved.walls.SelectMany(x=>x.openings).Count(x=>x.enabled)==2,"Prefab openings/material");
            Check(saved.steps.All(s=>saved.walls.Any(x=>x.id==s.wallId)),"Stable step references");
            return $"PASS {checks} geometry/prefab checks: finite proximity, open/closed doors, clipped grid strokes, 0.15m cumulative/diagonal offsets, non-mutating preview and serialized prefab.";
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }
    static async Task Until(Func<bool> predicate, string label)
    {
        double end=EditorApplication.timeSinceStartup+45;
        while(!predicate()) { if(EditorApplication.timeSinceStartup>end) throw new Exception("Timed out: "+label); await Task.Delay(40); }
    }
    public static async Task<string> Play()
    {
        checks=0;
        Check(Application.isPlaying,"Play mode required");
        var flow=UnityEngine.Object.FindFirstObjectByType<ProductionSceneFlow>(); Check(flow,"Flow missing");
        int frame=Time.frameCount;
        await Until(()=>Time.frameCount>frame+5,"advancing frames");
        await Until(()=>flow.CurrentIndex==0&&!flow.Busy&&flow.ReadyNextIndex==1,"S1/S2 and pink preloaded");
        Check(UnityEngine.Object.FindObjectsByType<OVRCameraRig>(FindObjectsSortMode.None).Length==1,"One XR rig");
        Vector3 trackedHead=flow.headset.position;
        var report=new System.Collections.Generic.List<string>();
        GameObject probe=new GameObject("Temporary crossing probe");
        try
        {
            var b=UnityEngine.Object.FindObjectsByType<EditableBoundary>(FindObjectsSortMode.None).First(x=>x.isActiveAndEnabled);
            var w=b.walls.First(x=>x.openings.Any(d=>d.nextScene)); var door=w.openings.First(d=>d.nextScene);
            Vector3 center=b.Origin(w,b.CompletedSteps)+w.Along*door.center+Vector3.up*1.6f;
            b.headset=probe.transform; probe.transform.position=b.transform.TransformPoint(center+w.Inward*0.12f);
            frame=Time.frameCount; await Until(()=>Time.frameCount>frame+2,"door entry sample");
            probe.transform.position=b.transform.TransformPoint(center-w.Inward*0.12f);
            await Until(()=>flow.CurrentIndex==1&&!flow.Busy,"D5 crossing switches to pink");
            Check(flow.LastSwitchWasPreloaded,"Pink must use preload");
            Check(Vector3.Distance(flow.headset.position,trackedHead)<0.01f,"Scene switch moved tracked headset");
            report.Add($"S1/S2 → Pink: preloaded={flow.LastSwitchWasPreloaded}, activation={flow.LastActivationMilliseconds:F2}ms, transition={flow.LastTransitionSeconds:F2}s");
            await Until(()=>flow.ReadyNextIndex==2,"Building preloaded");
            Check(flow.GoTo(2),"Manual building switch");
            Check(!flow.GoTo(0),"Concurrent transition request must be rejected");
            await Until(()=>flow.CurrentIndex==2&&!flow.Busy,"building visible");
            Check(flow.LastSwitchWasPreloaded,"Building must use preload");
            Check(UnityEngine.Object.FindObjectsByType<OVRCameraRig>(FindObjectsSortMode.None).Length==1,"Rig duplicated across stages");
            Check(Vector3.Distance(flow.headset.position,trackedHead)<0.01f,"Building switch moved tracked headset");
            Check(!flow.fadeScreen.enabled,"Fade must be completely released");
            report.Add($"Pink → Building: preloaded={flow.LastSwitchWasPreloaded}, activation={flow.LastActivationMilliseconds:F2}ms, transition={flow.LastTransitionSeconds:F2}s");
            Check(flow.GoTo(0),"Return to S1");
            await Until(()=>flow.CurrentIndex==0&&!flow.Busy,"return to S1");
            Check(UnityEngine.Object.FindObjectsByType<OVRCameraRig>(FindObjectsSortMode.None).Length==1,"Return duplicates rig");
            report.Add($"PASS {checks} Play checks; frames advance; real D5 crossing signal; preload, guarded requests, persistent tracking and return verified.");
            return string.Join("\n",report);
        }
        finally { if(probe) UnityEngine.Object.Destroy(probe); }
    }
}
