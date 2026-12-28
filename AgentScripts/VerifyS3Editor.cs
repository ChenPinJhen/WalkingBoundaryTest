using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using WalkingExperience.Production;

public static class VerifyS3Editor
{
    public static string Check()
    {
        if(EditorApplication.isPlaying)throw new Exception("Editor only");
        var s=UnityEngine.Object.FindFirstObjectByType<S3Experience>();
        if(!s)throw new Exception("Open S3 first");
        var originalPoints=new[]{s.whiteRoomPoint,s.hallEntryPoint,s.door06Point,s.door07Point,s.wallApproachPoint,s.wallRisePoint,s.crawlPoint,s.tunnelPoint}.Select(p=>p.localPosition).ToArray();
        s.PreviewRotation(.5f);
        if(Mathf.Abs(Quaternion.Angle(Quaternion.identity,s.worldRoot.localRotation)-45f)>.01f)throw new Exception("45-degree preview failed");
        s.PreviewRotation(1f);
        if(Mathf.Abs(Vector3.Dot(s.ceilingGrid.transform.forward,Vector3.up))>.001f)throw new Exception("Ceiling opening did not become vertical");
        EditorSceneManager.MarkSceneDirty(s.gameObject.scene);EditorSceneManager.SaveScene(s.gameObject.scene);
        if(s.previewProgress!=0||s.worldRoot.localPosition!=Vector3.zero||Quaternion.Angle(s.worldRoot.localRotation,Quaternion.identity)>.01f)throw new Exception("Saving persisted preview pose");
        var points=new[]{s.whiteRoomPoint,s.hallEntryPoint,s.door06Point,s.door07Point,s.wallApproachPoint,s.wallRisePoint,s.crawlPoint,s.tunnelPoint}.Select(p=>p.localPosition).ToArray();
        if(!points.SequenceEqual(originalPoints))throw new Exception("Preview altered authored flight points");
        if(AssetDatabase.FindAssets("t:AnimationClip",new[]{"Assets/S3_UnityVR/Animation"}).Length!=7)throw new Exception("Provided animation count changed");
        foreach(var path in new[]{"Assets/Production/Shaders/S3AtmosphereSurface.shader","Assets/Production/Shaders/S1AtmosphereDoor.shader"})
            if(ShaderUtil.ShaderHasError(AssetDatabase.LoadAssetAtPath<Shader>(path)))throw new Exception("Shader error: "+path);
        if(GameObject.Find("S3_EditorPreview"))throw new Exception("Temporary preview camera still present");
        return "PASS: 45/90 degree Scene previews, vertical crawl opening, automatic preview reset on save, unchanged local waypoints, seven imported animations, shader compilation, no leftover preview camera.";
    }
}
