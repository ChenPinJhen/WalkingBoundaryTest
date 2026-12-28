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
                player.Play();
                while(!complete){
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
    void Finish(VideoPlayer vp){complete=true;}
    void Fail(VideoPlayer vp,string error){Debug.LogWarning(error);complete=true;}
    void ResetVideo(){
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
