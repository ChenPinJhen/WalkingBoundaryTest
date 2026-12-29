using UnityEngine;
using UnityEngine.Video;
using System.Collections;

[DisallowMultipleComponent]
public class S3Sequence : MonoBehaviour
{
    public Animator door;
    public Renderer screen;
    public VideoClip video;
    public bool playOnStart = false;
    [Min(0)] public float previewSeconds = 60;
    VideoPlayer player;
    Coroutine routine;
    Material original;
    bool complete;
    public VideoClip fallbackFor;
    public AudioClip fallbackAudio;
    public bool ManualPlayback {get;private set;}
    AudioSource audioClock;
    void Start(){if(playOnStart) BeginSequence();}
    public void BeginSequence(){
        if (!isActiveAndEnabled || routine!=null || !door || !screen) return;
        routine=StartCoroutine(Run());
    }
    public void BeginFromClosed(){
        if (!isActiveAndEnabled || routine!=null || !door || !screen) return;
        routine=StartCoroutine(Run(false));
    }
    IEnumerator Run(bool closeFirst=true){
        if(closeFirst){
        door.enabled=true;door.speed=1f;
        door.Play("Base Layer.Door05_Close",0,0);
        yield return null;
        while(!door.GetCurrentAnimatorStateInfo(0).IsName("Door05_Close") ||
              door.GetCurrentAnimatorStateInfo(0).normalizedTime<1f) yield return null;
        }
        if(video){
            complete=false;
            if(!player){
                player=gameObject.AddComponent<VideoPlayer>();
                player.playOnAwake=false; player.isLooping=false;
                player.renderMode=VideoRenderMode.APIOnly;
                player.loopPointReached+=Finish;
                player.errorReceived+=Fail;
            }
            player.clip=video;
            original=screen.sharedMaterial;
            player.Prepare();
            float deadline=Time.realtimeSinceStartup+30;
            while(!player.isPrepared && !complete && Time.realtimeSinceStartup<deadline)yield return null;
            if(player.isPrepared && !complete){
                ManualPlayback=false;
                player.Play();
                double lastChange=Time.realtimeSinceStartupAsDouble;
                long lastFrame=-1,lastRequest=-1;
                double start=lastChange;
                while(!complete){
                    double now=Time.realtimeSinceStartupAsDouble;
                    if(lastFrame!=player.frame){lastFrame=player.frame;lastChange=now;}
                    if(!ManualPlayback && now-lastChange>1.5 && player.isPrepared && video==fallbackFor && fallbackAudio){
                        // Some editor sessions stay paused after Prepare despite Play.
                        player.Pause();
                        if(!audioClock){
                            audioClock=screen.gameObject.AddComponent<AudioSource>();
                            audioClock.playOnAwake=false;
                            audioClock.spatialBlend=0;
                        }
                        audioClock.clip=fallbackAudio;
                        float pos=Mathf.Clamp((float)player.time,0,fallbackAudio.length-.05f);
                        audioClock.time=pos;
                        audioClock.Play();
                        start=now-pos;
                        ManualPlayback=true;
                    }
                    if(ManualPlayback){
                        double elapsed=audioClock.isPlaying?audioClock.timeSamples/(double)fallbackAudio.frequency:now-start;
                        if(elapsed>=video.length || now-start>video.length+1)break;
                        long wanted=(long)(elapsed*video.frameRate);
                        if(wanted>player.frame && wanted>lastRequest && wanted<(long)player.frameCount){
                            lastRequest=wanted;
                            if(player.canStep && wanted-player.frame<=3)player.StepForward();
                            else if(player.canSetTime)player.frame=wanted;
                        }
                    }else if(now-lastChange>10){
                        Debug.LogWarning("TV playback stalled, releasing Door05.");
                        break;
                    }
                    if(player.texture){
                        if(screen.sharedMaterial==original) screen.sharedMaterial=new Material(original);
                        screen.sharedMaterial.mainTexture=player.texture;
                        screen.sharedMaterial.color=Color.white;
                    }
                    yield return null;
                }
            } else Debug.LogWarning("S3: video unavailable. Opening door.");
            ResetVideo();
        } else yield return new WaitForSeconds(previewSeconds);
        OpenDoor();
    }
    void Finish(VideoPlayer vp){if(!ManualPlayback)complete=true;}
    void Fail(VideoPlayer vp,string error){Debug.LogWarning(error);complete=true;}
    void ResetVideo(){
        if(audioClock)audioClock.Stop();
        if(player)player.Stop();
        if(original && screen && screen.sharedMaterial!=original){
            var clone=screen.sharedMaterial;screen.sharedMaterial=original;Destroy(clone);
        }
        original=null;
    }
    void StopSequence(){if(routine!=null)StopCoroutine(routine);routine=null;ResetVideo();}
    public void OpenDoor(){StopSequence();if(door){door.enabled=true;door.speed=1f;door.Play("Base Layer.Door05_Open",0,0);}}
    public void CloseDoor(){StopSequence();if(door){door.enabled=true;door.speed=1f;door.Play("Base Layer.Door05_Close",0,0);}}
    void OnDisable(){StopSequence();}
}
