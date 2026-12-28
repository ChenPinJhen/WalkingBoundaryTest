using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using WalkingExperience.Production;
public static class ConfigureGroundGridCrawlDark
{
    public static string Apply()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play before scene edits");
        var ground=AssetDatabase.LoadAssetAtPath<Material>("Assets/Production/Materials/S1S2Atmosphere/M054.mat");
        Undo.RecordObject(ground,"Cut out transparent grass corners");ground.SetFloat("_Cut",.4f);EditorUtility.SetDirty(ground);
        var originalScene=SceneManager.GetActiveScene();
        var sourceSky=AssetDatabase.LoadAssetAtPath<Material>("Assets/Models/Sky1.mat");
        string skyPath="Assets/Production/Materials/ButterflyNightSky.mat";
        var night=AssetDatabase.LoadAssetAtPath<Material>(skyPath);
        if(!night){night=new Material(sourceSky){name="Butterfly Night Sky"};AssetDatabase.CreateAsset(night,skyPath);}
        night.SetFloat("_Exposure",.01f);EditorUtility.SetDirty(night);
        foreach(string name in new[]{"World_S1S2","World_S3"})
        {
            string path="Assets/Production/Scenes/"+name+".unity";var scene=SceneManager.GetSceneByPath(path);bool opened=!scene.isLoaded;
            if(opened)scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);SceneManager.SetActiveScene(scene);
            var stage=scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<ProductionStage>(true)).Single();
            var atmosphere=stage.GetComponentInChildren<S1S2Atmosphere>(true);Undo.RecordObject(atmosphere,"Butterfly-led dark atmosphere");
            atmosphere.worldBrightness=.012f;atmosphere.ambientTint=new Color(.3f,.4f,.62f);
            atmosphere.mainLightIntensity=0;atmosphere.backgroundBrightness=.002f;atmosphere.modelGridBrightness=.02f;
            atmosphere.fogEnabled=true;atmosphere.fogColor=new Color(.004f,.007f,.012f);atmosphere.fogStart=1.2f;atmosphere.fogEnd=4.5f;
            atmosphere.butterflyLightRange=2.3f;atmosphere.butterflyLightIntensity=1.6f;atmosphere.portalLightStrength=3f;
            atmosphere.butterflyFalloffPower=2.5f;atmosphere.butterflyLightWrap=.08f;
            atmosphere.emissionMultiplier=.3f;atmosphere.bloomIntensity=.25f;atmosphere.bloomScatter=.5f;
            Undo.RecordObject(stage,"Use dark skybox copy");stage.skybox=night;RenderSettings.skybox=night;
            EditorUtility.SetDirty(stage);EditorUtility.SetDirty(atmosphere);if(PrefabUtility.IsPartOfPrefabInstance(atmosphere))PrefabUtility.RecordPrefabInstancePropertyModifications(atmosphere);
            if(name=="World_S3")
            {
                var s=stage.GetComponentInChildren<S3Experience>(true);s.crouchHeadHeight=1.2f;s.openingMargin=.03f;EditorUtility.SetDirty(s);
                if(PrefabUtility.IsPartOfPrefabInstance(s))PrefabUtility.RecordPrefabInstancePropertyModifications(s);
            }
            atmosphere.Apply();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            if(opened)EditorSceneManager.CloseScene(scene,true);
        }
        if(originalScene.IsValid()&&originalScene.isLoaded)SceneManager.SetActiveScene(originalScene);
        var current=UnityEngine.Object.FindObjectsByType<S1S2Atmosphere>(FindObjectsSortMode.None).FirstOrDefault(a=>a.gameObject.scene==SceneManager.GetActiveScene());if(current)current.Apply();
        AssetDatabase.SaveAssets();SceneView.RepaintAll();
        return "Grass alpha cut .4. S1/S3 near-black ambient, main light off, fog 1.2–4.5m, local butterfly range2.3m with falloff2.5 and wrap.08, dedicated sky exposure.01. S3 crouch1.2m/margin.03m; all six grids remain children of rotating world. Original textures/sky/model assets preserved.";
    }
}
