using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using WalkingExperience.Production;

public static class PreviewS3Experience
{
    const string CameraName="S3_EditorPreview";
    static S3Experience Scene()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play for editor preview");
        var old=SceneManager.GetSceneByPath("Assets/Production/Scenes/World_S1S2.unity");
        if(old.IsValid()&&old.isLoaded){EditorSceneManager.SaveScene(old);EditorSceneManager.CloseScene(old,true);}
        var scene=SceneManager.GetSceneByPath("Assets/Production/Scenes/World_S3.unity");
        if(!scene.isLoaded)scene=EditorSceneManager.OpenScene("Assets/Production/Scenes/World_S3.unity",OpenSceneMode.Additive);
        SceneManager.SetActiveScene(scene);return UnityEngine.Object.FindFirstObjectByType<S3Experience>();
    }
    static Camera Camera(S3Experience s)
    {
        var go=GameObject.Find(CameraName);
        if(!go)
        {
            go=new GameObject(CameraName){hideFlags=HideFlags.HideAndDontSave};go.AddComponent<Camera>();
            var original=new GameObject("Restore_Butterfly_Pose"){hideFlags=HideFlags.HideAndDontSave};original.transform.SetParent(go.transform,false);
            original.transform.localPosition=s.butterfly.localPosition;original.transform.localRotation=s.butterfly.localRotation;
        }
        var c=go.GetComponent<Camera>();c.nearClipPlane=.03f;c.farClipPlane=40;c.fieldOfView=75;c.allowHDR=true;c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=new Color(.015f,.02f,.035f);
        var data=go.GetComponent<UniversalAdditionalCameraData>();if(!data)data=go.AddComponent<UniversalAdditionalCameraData>();data.renderPostProcessing=true;data.renderShadows=false;data.allowXRRendering=false;return c;
    }
    public static string Hall()
    {
        var s=Scene();s.ResetPose();var c=Camera(s);s.butterfly.localPosition=new Vector3(1.05f,1.3f,-.5f);
        c.transform.position=s.worldRoot.TransformPoint(new Vector3(1.05f,1.55f,-1.8f));c.transform.rotation=Quaternion.LookRotation(s.worldRoot.TransformPoint(new Vector3(1.05f,1.4f,2.6f))-c.transform.position,Vector3.up);
        s.GetComponent<S1S2Atmosphere>().Apply();return CameraName;
    }
    public static string Wall()
    {
        var s=Scene();var c=Camera(s);s.PreviewRotation(1f);
        s.butterfly.position=s.ceilingGrid.transform.TransformPoint(new Vector3(s.ceilingGrid.openingCenter.x,s.ceilingGrid.openingCenter.y,-.25f));
        c.transform.position=s.transform.TransformPoint(new Vector3(-.4f,1f,.7f));
        var target=s.ceilingGrid.transform.TransformPoint(new Vector3(s.ceilingGrid.openingCenter.x,s.ceilingGrid.openingCenter.y,0));c.transform.rotation=Quaternion.LookRotation(target-c.transform.position,Vector3.up);
        s.GetComponent<S1S2Atmosphere>().Apply();return CameraName;
    }
    public static string Finish()
    {
        var s=Scene();var go=GameObject.Find(CameraName);
        if(go){var p=go.transform.Find("Restore_Butterfly_Pose");if(p){s.butterfly.localPosition=p.localPosition;s.butterfly.localRotation=p.localRotation;}UnityEngine.Object.DestroyImmediate(go);}
        s.ResetPose();s.GetComponent<S1S2Atmosphere>().Apply();
        EditorSceneManager.MarkSceneDirty(s.gameObject.scene);EditorSceneManager.SaveScene(s.gameObject.scene);
        Selection.activeGameObject=s.gameObject;
        SceneView.lastActiveSceneView?.LookAt(new Vector3(1.05f,1.05f,.3f),Quaternion.Euler(25,135,0),5f);
        return "Removed temporary preview camera, restored butterfly pose and room transform; saved S3 and selected its Inspector.";
    }
}
