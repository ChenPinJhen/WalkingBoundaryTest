using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering.Universal;
using WalkingExperience.Production;
public static class PreviewGroundGridDark
{
    const string Name="GroundGridDark_EditorPreview";
    static S1S2Interaction Stage()=>UnityEngine.Object.FindFirstObjectByType<S1S2Interaction>();
    static Camera Setup()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play for material preview");
        var s=Stage();var go=GameObject.Find(Name);
        if(!go){go=new GameObject(Name){hideFlags=HideFlags.HideAndDontSave};go.AddComponent<Camera>();SessionState.SetBool(Name+"d4",s.doors[3].gameObject.activeSelf);SessionState.SetBool(Name+"atmos",s.GetComponentInParent<S1S2Atmosphere>()?s.GetComponentInParent<S1S2Atmosphere>().enabled:true);var restore=new GameObject("ButterflyPose"){hideFlags=HideFlags.HideAndDontSave};restore.transform.SetParent(go.transform,false);restore.transform.localPosition=s.butterfly.localPosition;restore.transform.localRotation=s.butterfly.localRotation;}
        var c=go.GetComponent<Camera>();c.nearClipPlane=.02f;c.farClipPlane=200;c.allowHDR=true;c.cullingMask=~0;
        var data=go.GetComponent<UniversalAdditionalCameraData>();if(!data)data=go.AddComponent<UniversalAdditionalCameraData>();data.allowXRRendering=false;data.renderPostProcessing=true;
        var proxy=GameObject.Find(Name+"Mesh");if(proxy)UnityEngine.Object.DestroyImmediate(proxy);return c;
    }
    public static string Grass()
    {
        var c=Setup();var s=Stage();s.GetComponentInParent<S1S2Atmosphere>().enabled=false;Shader.SetGlobalFloat("_S1AtmosphereActive",0);
        var source=s.GetComponentsInChildren<Renderer>(true).Single(r=>r.name=="pPlane1_Ground_0.001");
        var proxy=new GameObject(Name+"Mesh"){hideFlags=HideFlags.HideAndDontSave,layer=31};proxy.AddComponent<MeshFilter>().sharedMesh=source.GetComponent<MeshFilter>().sharedMesh;var r=proxy.AddComponent<MeshRenderer>();r.sharedMaterials=source.sharedMaterials;
        proxy.transform.SetPositionAndRotation(new Vector3(100,100,100),source.transform.rotation);proxy.transform.localScale=source.transform.lossyScale;
        var bounds=r.bounds;c.orthographic=true;c.orthographicSize=Mathf.Max(bounds.extents.x,bounds.extents.z)*1.12f;c.cullingMask=1<<31;c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=new Color(.9f,.05f,.7f);
        c.transform.SetPositionAndRotation(bounds.center+Vector3.up*20,Quaternion.LookRotation(Vector3.down,Vector3.forward));return Name;
    }
    public static string WhiteRoom()
    {
        var c=Setup();var s=Stage();s.GetComponentInParent<S1S2Atmosphere>().enabled=false;Shader.SetGlobalFloat("_S1AtmosphereActive",0);s.doors[3].gameObject.SetActive(true);s.gates.Apply();
        c.orthographic=false;c.fieldOfView=90;c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=Color.black;
        var p=s.transform.TransformPoint(new Vector3(2.9f,1.4f,-1.2f));var target=s.transform.TransformPoint(new Vector3(3.85f,1.25f,-2.35f));c.transform.SetPositionAndRotation(p,Quaternion.LookRotation(target-p,Vector3.up));return Name;
    }
    public static string Dark()
    {
        var c=Setup();var s=Stage();s.doors[3].gameObject.SetActive(SessionState.GetBool(Name+"d4",false));s.gates.Apply();
        var a=s.GetComponentInParent<S1S2Atmosphere>();a.enabled=true;s.butterfly.position=s.transform.TransformPoint(new Vector3(-1.85f,1.3f,-.55f));a.Apply();
        c.orthographic=false;c.fieldOfView=80;c.clearFlags=CameraClearFlags.Skybox;RenderSettings.skybox=s.GetComponentInParent<ProductionStage>().skybox;
        var p=s.transform.TransformPoint(new Vector3(-2.36f,1.6f,-2));c.transform.SetPositionAndRotation(p,Quaternion.LookRotation(s.butterfly.position-p,Vector3.up));return Name;
    }
    public static string Finish()
    {
        var s=Stage();var go=GameObject.Find(Name);if(go){var restore=go.transform.Find("ButterflyPose");if(restore){s.butterfly.localPosition=restore.localPosition;s.butterfly.localRotation=restore.localRotation;}UnityEngine.Object.DestroyImmediate(go);}
        var proxy=GameObject.Find(Name+"Mesh");if(proxy)UnityEngine.Object.DestroyImmediate(proxy);
        s.doors[3].gameObject.SetActive(SessionState.GetBool(Name+"d4",false));var a=s.GetComponentInParent<S1S2Atmosphere>();a.enabled=SessionState.GetBool(Name+"atmos",true);a.Apply();s.gates.Apply();
        SessionState.EraseBool(Name+"d4");SessionState.EraseBool(Name+"atmos");Selection.activeGameObject=a.gameObject;return "Preview camera/proxy removed; atmosphere, D4 and butterfly pose restored.";
    }
}
