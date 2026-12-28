using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using WalkingExperience.Production;
public static class PreviewDoorFixes
{
    const string Name="DoorFix_EditorPreview";
    static ButterflyDoorGate Door()=>UnityEngine.Object.FindFirstObjectByType<S1S2Interaction>().doors[3];
    static string Setup(bool open)
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play");var g=Door();var go=GameObject.Find(Name);
        if(!go){EditorGUIUtility.PingObject(g.gameObject);SessionState.SetBool(Name+"active",g.gameObject.activeSelf);SessionState.SetString(Name+"sky",AssetDatabase.GetAssetPath(RenderSettings.skybox));go=new GameObject(Name){hideFlags=HideFlags.HideAndDontSave};go.AddComponent<Camera>();}
        g.gameObject.SetActive(true);g.animator.enabled=false;g.openingClip.SampleAnimation(g.animator.gameObject,open?g.openingClip.length:0f);g.interaction.gates.Apply();
        var camera=go.GetComponent<Camera>();camera.nearClipPlane=.03f;camera.farClipPlane=40;camera.fieldOfView=75;camera.allowHDR=true;camera.clearFlags=CameraClearFlags.Skybox;
        camera.transform.SetPositionAndRotation(g.transform.TransformPoint(new Vector3(0,1.2f,1.4f)),Quaternion.LookRotation(-g.transform.forward,Vector3.up));
        var data=go.GetComponent<UniversalAdditionalCameraData>();if(!data)data=go.AddComponent<UniversalAdditionalCameraData>();data.renderPostProcessing=true;data.allowXRRendering=false;
        var stage=g.GetComponentInParent<ProductionStage>();RenderSettings.skybox=stage.skybox;stage.atmosphere.Apply();
        return Name;
    }
    public static string Closed()=>Setup(false);
    public static string Open()=>Setup(true);
    public static string Finish()
    {
        var g=Door();g.openingClip.SampleAnimation(g.animator.gameObject,0);
        foreach(var t in g.animator.GetComponentsInChildren<Transform>(true)){EditorUtility.SetDirty(t);if(PrefabUtility.IsPartOfPrefabInstance(t))PrefabUtility.RecordPrefabInstancePropertyModifications(t);}
        var camera=GameObject.Find(Name);if(camera)UnityEngine.Object.DestroyImmediate(camera);
        g.gameObject.SetActive(SessionState.GetBool(Name+"active",false));g.interaction.gates.Apply();
        string sky=SessionState.GetString(Name+"sky","");RenderSettings.skybox=string.IsNullOrEmpty(sky)?null:AssetDatabase.LoadAssetAtPath<Material>(sky);
        SessionState.EraseBool(Name+"active");SessionState.EraseString(Name+"sky");
        EditorSceneManager.MarkSceneDirty(g.gameObject.scene);EditorSceneManager.SaveScene(g.gameObject.scene);Selection.activeGameObject=g.interaction.gameObject;SceneView.RepaintAll();
        return "Preview camera removed, D4 visibility restored and closed pose saved as scene overrides.";
    }
}
