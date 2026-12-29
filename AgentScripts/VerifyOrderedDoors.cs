using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using WalkingExperience.Production;
public static class VerifyOrderedDoors
{
    static int checks;
    static void Check(bool value,string label){if(!value)throw new Exception(label);checks++;}
    static async Task Until(Func<bool> f,string label){double end=EditorApplication.timeSinceStartup+40;while(!f()){if(EditorApplication.timeSinceStartup>end)throw new Exception(label);await Task.Delay(25);}}
    static async Task Frames(int n=3){int f=Time.frameCount;await Until(()=>Time.frameCount>f+n,"Frame loop stalled");}
    static async Task Seconds(float seconds){float start=Time.time;await Until(()=>Time.time-start>=seconds,"Game time stalled");}
    static void Wings(Transform visual)
    {
        var a=visual.GetComponentInChildren<Animator>();var clip=a.runtimeAnimatorController.animationClips.Single();
        Check(clip.isLooping&&clip.length>3f&&clip.length<4f,"Wing loop still contains frozen tail");
        var transforms=a.GetComponentsInChildren<Transform>(true);
        foreach(float cycle in new[]{2.15f,3.15f,5.15f}){
            a.Play("ButterflyWingLoop",0,cycle);a.Update(0);
            var before=transforms.Select(t=>t.localRotation).ToArray();a.Update(.13f);
            Check(transforms.Select((t,i)=>Quaternion.Angle(t.localRotation,before[i])).Sum()>10f,"Wings stopped after multiple cycles");
        }
    }
    public static async Task<string> Play()
    {
        checks=0;var flow=UnityEngine.Object.FindFirstObjectByType<ProductionSceneFlow>();await Until(()=>flow.CurrentIndex==0&&!flow.Busy&&flow.ReadyNextIndex==1,"Initial S1 stage");
        var s=UnityEngine.Object.FindFirstObjectByType<S1S2Interaction>();var b=s.boundary;var audio=s.GetComponent<S1S2Audio>();var d4=s.doors[3];var handoff=s.GetComponent<S2S3Handoff>();
        var realHead=flow.headset;var probe=new GameObject("Temporary door repair walkthrough");SceneManager.MoveGameObjectToScene(probe,flow.gameObject.scene);flow.headset=b.headset=probe.transform;
        s.speed=10;s.maximumLead=100;probe.transform.position=b.transform.TransformPoint(new Vector3(-.5f,1.6f,0));
        try{
            var a=flow.ActiveStage.GetComponentInChildren<S1S2Atmosphere>();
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
                    System.IO.File.WriteAllBytes("Temp/Check-"+name+".png",tex.EncodeToPNG());
                }finally{c.targetTexture=null;RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(tex);UnityEngine.Object.Destroy(go);}
            }
            void Lights(int id){
                var gr=Shader.GetGlobalVectorArray("_DoorGroups");
                int n=a.doorLights.Count(d=>d.slot==id-1&&!d.disabled&&d.intensity>0);
                Check(n>0&&Shader.GetGlobalInt("_DoorLightCount")==n,"incorrect count D"+id);
                Check(Shader.GetGlobalFloat("_GuideDoor")==id,"wrong guide "+id);
                for(int j=0;j<5;j++)Check(gr[j].y-gr[j].x==(j==id-1?n:0),"spill from "+j+" at D"+id);
            }
            var m=UnityEngine.Object.FindFirstObjectByType<ProductionThumbstickMove>();
            Check(m.hand==ProductionThumbstickMove.StickHand.Both,"hand setting");
            var rig=m.transform;var start=rig.position;var basis=m.headset;
            try{
                m.headset=probe.transform;
                void Test(Vector2 l,Vector2 r,Vector3 expected){
                    rig.position=start;m.MoveSticks(l,r,.05f);
                    Check(Vector3.Distance(rig.position,start+expected*m.speed*.05f)<.0001f,"stick mismatch "+l+r);
                }
                Test(Vector2.up,Vector2.zero,Vector3.forward);
                Test(Vector2.zero,Vector2.right,Vector3.right);
                Test(Vector2.up,Vector2.up,Vector3.forward);
                Test(Vector2.up*.3f,Vector2.left,Vector3.left);
                Test(Vector2.zero,Vector2.up*.05f,Vector3.zero);
            }finally{rig.position=start;m.headset=basis;}
            Lights(1);
            var ahead=b.walls.Single(w=>w.id==s.contactWallIds[1]);
            probe.transform.position=b.transform.TransformPoint(ahead.a+ahead.Along*ahead.Length*.5f+ahead.Inward*.2f+Vector3.up*1.6f);
            await Frames(); Lights(1);
            probe.transform.position=b.transform.TransformPoint(new Vector3(-.5f,1.6f,0));
            Wings(s.butterfly);
            Check(audio.s1Background.isPlaying&&!audio.s2Background.isPlaying&&!audio.S2BackgroundStarted,"S2 background started before D4");
            Check(!audio.s2Background.playOnAwake&&audio.s2Background.outputAudioMixerGroup.name=="Background"&&AssetDatabase.GetAssetPath(audio.s2Background.outputAudioMixerGroup)=="Assets/Sounds/S2AudioMixer.mixer","User's S2 mixer routing lost");
            var surround=d4.transform.Find("D4 門框封邊（兩側與上方，可調尺寸）");Check(surround&&surround.childCount==3,"D4 surrounds missing");
            bool Solid(Vector3 p)=>surround.Cast<Transform>().Any(t=>{Vector3 local=t.InverseTransformPoint(d4.transform.TransformPoint(p));return Mathf.Abs(local.x)<=.5f&&Mathf.Abs(local.y)<=.5f&&Mathf.Abs(local.z)<=.5f;});
            Check(Solid(new Vector3(-.7f,1,0))&&Solid(new Vector3(.7f,1,0))&&Solid(new Vector3(0,2.3f,0)),"Frame-wall side/header gaps remain");
            Check(!Solid(new Vector3(0,1.3f,0)),"Surround blocks portal opening");
            foreach(var r in surround.GetComponentsInChildren<Renderer>())Check(r.sharedMaterial.GetFloat("_Mode")==0,"Surround clipped away outside portal");
            var leaf=d4.animator.transform.Find("MOVE_FireExit/Exit_Frame/Door_900x2100");
            for(int i=0;i<3;i++){
                await Until(()=>s.doors[i].IsOpen,"D"+(i+1)+" opening");
                var wall=b.walls.Single(w=>w.id==s.contactWallIds[i]);var p=b.Origin(wall,b.CompletedSteps)+wall.Along*wall.Length*.5f+Vector3.up*1.6f;
                if(i==1){
                    var anchor=s.gates.gates[1];
                    Vector3 View(float z)=>anchor.TransformPoint(new Vector3(0,1.46f,z));
                    Capture("D2inside",View(1.1f),View(-2)-Vector3.up*.8f);
                    Capture("D2out",View(-.05f),View(-2)-Vector3.up*.8f);
                    Check(!s.gates.gates[1].Find("D2 門前觸發網格"),"duplicate grid");
                    float[] lens={4.8f,3,1.2f,2.6f,6,5.6f};
                    for(int k=0;k<6;k++){
                        var side=b.walls[k];
                        Check(Mathf.Abs(b.transform.TransformVector(side.b-side.a).magnitude-lens[k])<.001f && side.b==b.walls[(k+1)%6].a,"wall "+k);
                    }
                    Check(wall==b.walls[4] && b.steps[1].wallId==wall.id,"D2 binding");
                    foreach(var pos in new[]{new Vector3(1.8f,1.6f,1f),s.flightStops[1].position,new Vector3(.87f,1.6f,-1.2f),new Vector3(.87f,1.6f,-2.19f)}){
                        probe.transform.position=b.transform.TransformPoint(pos);await Frames();Check(s.Contacts==1,"early D2 "+pos);
                    }
                    p.x=.87f;
                }
                probe.transform.position=b.transform.TransformPoint(p+wall.Inward*.29f);await Frames();Check(s.Contacts==i+1,"S1 contact "+i);Lights(i+2);
                if(i==1){
                    var r=b.transform.Find("網格_"+wall.name).GetComponent<MeshRenderer>();
                    var block=new MaterialPropertyBlock();
                    for(int k=0;k<2;k++){
                        r.GetPropertyBlock(block);
                        Check(r.gameObject.activeSelf && r.sharedMaterial.shader.isSupported && !ShaderUtil.ShaderHasError(r.sharedMaterial.shader),"renderer");
                        Check(Vector3.Distance(block.GetVector("_GridCenter"),b.transform.TransformPoint(p))<.001f,"center");
                        Check(Vector4.Distance(block.GetVector("_GridFade"),new Vector4(.6f,.9f,0,0))<.001f,"feather");
                        p.x-=.4f;probe.transform.position=b.transform.TransformPoint(p+wall.Inward*.21f);await Frames();
                    }
                    Check(b.HiddenStepPending && b.CompletedSteps==1,"premature shrink");
                }
                probe.transform.position=b.transform.TransformPoint(p+wall.Inward*.7f);await Frames();
            }
            Check(Mathf.Abs(b.Origin(b.walls[4],b.CompletedSteps).z+2.35f)<.001f,"D2 shrink");
            await Until(()=>d4.gameObject.activeInHierarchy,"D4 visibility");
            Check(Quaternion.Angle(leaf.localRotation,Quaternion.identity)<5,"D4 does not start closed");
            await Until(()=>d4.Started,"Butterfly reaches D4");
            await Until(()=>d4.animator.GetCurrentAnimatorStateInfo(0).normalizedTime>.4f,"D4 mid animation");
            Check(Quaternion.Angle(leaf.localRotation,Quaternion.identity)>15,"D4 time advances but leaf does not open");
            Check(audio.s1Background.isPlaying&&!audio.s2Background.isPlaying,"Background changed before door completion");
            var wall4=b.walls.Single(w=>w.openings.Any(o=>o.id==s.d4OpeningId));var opening=wall4.openings.Single(o=>o.id==s.d4OpeningId);
            var crossing=b.Origin(wall4,b.CompletedSteps)+wall4.Along*opening.center+Vector3.up*1.6f;
            probe.transform.position=b.transform.TransformPoint(crossing+wall4.Inward*.08f);await Frames(1);
            probe.transform.position=b.transform.TransformPoint(crossing-wall4.Inward*.08f);await Frames(1);Check(!s.InCorridor,"Crossed D4 before it opened");
            probe.transform.position=b.transform.TransformPoint(crossing+wall4.Inward*.25f);await Frames(1);
            await Until(()=>d4.IsOpen,"D4 open completion");
            Check(Quaternion.Angle(leaf.localRotation,Quaternion.Euler(0,0,90))<2,"D4 final pose is not open");
            Check(!audio.s1Background.isPlaying&&audio.s2Background.isPlaying&&audio.S2BackgroundStarted,"S1→S2 background switch failed");
            probe.transform.position=b.transform.TransformPoint(crossing+wall4.Inward*.08f);await Frames(1);probe.transform.position=b.transform.TransformPoint(crossing-wall4.Inward*.08f);await Frames();
            Check(s.InCorridor,"Open D4 crossing did not enter S2");Lights(5);
            await Until(()=>s.doors[4].IsOpen,"D5 opening");
            var seq=UnityEngine.Object.FindObjectsByType<S3Experience>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single().sequence;
            await Until(()=>seq.Player && seq.Player.texture && seq.Player.time>2,"no early playback");
            var player=seq.Player;
            Check(player.isLooping && !handoff.Started && !seq.isActiveAndEnabled,"early TV missing");
            var t0=player.time;
            Vector3 At(float depth)=>handoff.doorAnchor.TransformPoint(new Vector3(-.32f,1.6f,depth));
            Capture("entrance",At(.08f),seq.screen.bounds.center);
            probe.transform.position=At(.45f);await Seconds(.9f);Check(!handoff.Started,"D5 closes when only head is through doorway");
            probe.transform.position=At(.85f);await Seconds(.25f);Check(!handoff.Started,"D5 ignores entry dwell time");
            probe.transform.position=At(.45f);await Frames();Check(handoff.EntryHoldProgress<.05f,"Leaving entry did not reset dwell");
            probe.transform.position=At(.85f);await Until(()=>handoff.Started,"Deep-entry close start");
            await Frames(1);probe.transform.position=At(.5f);await Until(()=>!handoff.Started&&s.doors[4].IsOpen,"Retreat did not reopen D5");
            Check(s.enabled&&s.InCorridor&&s.Contacts==3,"Reopening D5 reset S1/S2 interaction");
            Check(flow.CurrentIndex==0,"Retreat incorrectly switched chapter");Lights(5);
            probe.transform.position=At(.84f);await Until(()=>flow.CurrentIndex==1&&!flow.Busy,"Safe D5 close and S3 handoff");
            Check(!audio,"Previous S1/S2 content was not unloaded");
            var s3=UnityEngine.Object.FindFirstObjectByType<S3Experience>();Wings(s3.butterfly);
            Check(UnityEngine.Object.FindObjectsByType<OVRCameraRig>(FindObjectsSortMode.None).Length==1,"Duplicated tracked rig");
            Check(Shader.GetGlobalFloat("_GuideDoor")==0,"S3 lights filtered");
            Check(seq.Player==player && player.time>=t0,"TV reset");
            Capture("room",probe.transform.position,seq.screen.bounds.center);
            var loopStart=Time.realtimeSinceStartup;
            while(seq.Loops==0 && Time.realtimeSinceStartup-loopStart<85)await Task.Delay(120);
            Check(seq.Loops==1,"No loop");
            await Until(()=>s3.CurrentStep==S3Experience.Step.EnterPinkHall,"D5 reopen");
            Check(player && player.time<15 && player.time>0 && seq.screen.sharedMaterial.mainTexture==player.texture,"loop stopped");
            return $"PASS at {player.time} manual={seq.ManualPlayback}  {checks} checks: dual stick, D1-D5 group gating, S3 lighting reset, flap motion after repeated cycles in S1 and S3; actual closed→open D4 leaf motion, no early crossing, side/header surrounds, background switches only after opening, D5 depth/dwell/retreat reopening without reset, safe S3 handoff.";
        }finally{flow.headset=realHead;if(b)b.headset=realHead;foreach(var x in UnityEngine.Object.FindObjectsByType<S3Experience>(FindObjectsInactive.Include,FindObjectsSortMode.None))x.headset=realHead;UnityEngine.Object.Destroy(probe);}
    }
}
