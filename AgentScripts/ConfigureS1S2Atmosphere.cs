using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using WalkingExperience.Production;

public static class ConfigureS1S2Atmosphere
{
    public static string Apply()
    {
        if (EditorApplication.isPlaying) throw new Exception("Stop Play Mode first.");
        var stage = UnityEngine.Object.FindObjectsByType<ProductionStage>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(s => s.gameObject.scene.name == "World_S1S2");
        var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Production/Shaders/S1AtmosphereDoor.shader");
        if (!shader || ShaderUtil.ShaderHasError(shader)) throw new Exception("Atmosphere shader failed import.");
        if (!AssetDatabase.IsValidFolder("Assets/Production/Materials/S1S2Atmosphere")) AssetDatabase.CreateFolder("Assets/Production/Materials", "S1S2Atmosphere");
        int replaced = 0;
        foreach (var r in stage.content.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials; bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i]; if (!m || m.shader.name != "S1/VR Door") continue;
                string path = "Assets/Production/Materials/S1S2Atmosphere/" + m.name + ".mat";
                var copy = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!copy) { copy = new Material(m); copy.shader = shader; AssetDatabase.CreateAsset(copy, path); }
                mats[i] = copy; changed = true; replaced++;
            }
            if (changed) { Undo.RecordObject(r, "S1S2 atmosphere material"); r.sharedMaterials = mats; PrefabUtility.RecordPrefabInstancePropertyModifications(r); }
        }
        var a = stage.content.GetComponent<S1S2Atmosphere>();
        if (!a) a = Undo.AddComponent<S1S2Atmosphere>(stage.content);
        Undo.RecordObject(a, "Configure S1S2 lighting and fog");
        var s = stage.content.GetComponentInChildren<S1S2Interaction>(true);
        a.butterflyLight = s.butterfly.GetComponentInChildren<Light>(true);
        a.butterflyRenderers = s.butterfly.GetComponentsInChildren<Renderer>(true);
        a.worldBrightness = 0.3f; a.ambientTint = new Color(0.7f, 0.78f, 0.9f); a.bloomThreshold = 0.8f;
        a.mainLight = stage.content.GetComponentsInChildren<Light>(true).Single(l => l.type == LightType.Directional);
        var volumeObject = stage.content.transform.Find("S1S2 蝴蝶光暈（由 Atmosphere 控制）");
        if (!volumeObject)
        {
            var go = new GameObject("S1S2 蝴蝶光暈（由 Atmosphere 控制）"); Undo.RegisterCreatedObjectUndo(go, "Create butterfly bloom");
            go.transform.SetParent(stage.content.transform, false); volumeObject = go.transform;
        }
        a.glowVolume = volumeObject.GetComponent<Volume>();
        if (!a.glowVolume) a.glowVolume = Undo.AddComponent<Volume>(volumeObject.gameObject);
        a.glowVolume.isGlobal = true; a.glowVolume.priority = 10f; a.glowVolume.weight = 1f;
        string profilePath = "Assets/Production/Materials/S1S2Atmosphere/Bloom.asset";
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
        if (!profile)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, profilePath);
            var bloom = profile.Add<Bloom>(true); bloom.intensity.value = a.bloomIntensity; bloom.threshold.value = a.bloomThreshold; bloom.scatter.value = a.bloomScatter;
            bloom.highQualityFiltering.value = false; bloom.downscale.value = BloomDownscaleMode.Quarter; bloom.maxIterations.value = 4;
            AssetDatabase.AddObjectToAsset(bloom, profile);
        }
        a.glowVolume.sharedProfile = profile;
        Undo.RecordObject(stage, "Use chapter atmosphere"); stage.atmosphere = a;
        a.Apply();
        EditorUtility.SetDirty(a); EditorUtility.SetDirty(stage); EditorUtility.SetDirty(a.mainLight); EditorUtility.SetDirty(a.butterflyLight);
        PrefabUtility.RecordPrefabInstancePropertyModifications(a.mainLight); PrefabUtility.RecordPrefabInstancePropertyModifications(a.butterflyLight);
        EditorSceneManager.SetActiveScene(stage.gameObject.scene);
        EditorSceneManager.MarkSceneDirty(stage.gameObject.scene); AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(stage.gameObject.scene);
        Selection.activeGameObject = a.gameObject;
        return $"Configured S1S2 atmosphere; {replaced} material slots use isolated portal-preserving shader; original S1 materials unchanged.";
    }
}
