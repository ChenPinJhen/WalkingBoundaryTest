using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using WalkingExperience.Production;

public static class RepairButterflyAppearance
{
    const string Folder="Assets/Production/Materials/Butterfly";
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
    public static string Apply()
    {
        Check(!EditorApplication.isPlaying,"Stop Play before changing materials.");
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/Production/Materials","Butterfly");
        var shader=Shader.Find("Universal Render Pipeline/Lit");
        // ImportTest's M047/M046/M048 use these same UV atlases. The additional
        // B_4 group in the TestData FBX receives the blue wing atlas variant.
        var textures=new[]{"T024","T023","T024","T025"};
        var mats=new Material[4];
        for(int i=0;i<4;i++)
        {
            string path=Folder+"/ButterflyTexturedGlow"+i+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){m=new Material(shader);AssetDatabase.CreateAsset(m,path);}
            m.shader=shader;
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/S1/Textures/"+textures[i]+".png");
            Check(texture,"Missing butterfly atlas");
            m.SetTexture("_BaseMap",texture);m.SetTexture("_MainTex",texture);
            m.SetTexture("_EmissionMap",texture);
            m.SetColor("_BaseColor",Color.white);m.SetColor("_Color",Color.white);
            m.SetColor("_EmissionColor",Color.white*4f);
            m.SetFloat("_Surface",0);m.SetFloat("_AlphaClip",1);m.SetFloat("_Cutoff",.4f);
            m.SetFloat("_Cull",0);m.SetFloat("_ZWrite",1);
            m.SetFloat("_Metallic",0);m.SetFloat("_Smoothness",0);
            m.SetFloat("_SrcBlend",1);m.SetFloat("_DstBlend",0);
            m.SetOverrideTag("RenderType","TransparentCutout");m.renderQueue=2450;
            m.EnableKeyword("_ALPHATEST_ON");m.EnableKeyword("_EMISSION");
            m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.globalIlluminationFlags=UnityEngine.MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.enableInstancing=true;EditorUtility.SetDirty(m);mats[i]=m;
        }
        var report=new List<string>();
        foreach(string sceneName in new[]{"World_S1S2","World_S3"})
        {
            string path="Assets/Production/Scenes/"+sceneName+".unity";
            var scene=SceneManager.GetSceneByPath(path);bool opened=!scene.isLoaded;
            if(opened)scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
            var atmospheres=scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<S1S2Atmosphere>(true)).ToArray();
            var enabled=atmospheres.Select(x=>x.enabled).ToArray();
            foreach(var a in atmospheres)a.enabled=false;
            int count=0;
            foreach(var r in scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<Renderer>(true)))
            {
                var slots=r.sharedMaterials;bool changed=false;
                for(int i=0;i<slots.Length;i++)
                {
                    string materialPath=AssetDatabase.GetAssetPath(slots[i]);
                    for(int k=0;k<4;k++)
                        if(materialPath=="Assets/WalkingExperience/ButterflyEmission"+k+".mat" || materialPath==Folder+"/ButterflyTexturedGlow"+k+".mat")
                        {slots[i]=mats[k];changed=true;break;}
                }
                if(changed){Undo.RecordObject(r,"Restore textured butterfly glow");r.sharedMaterials=slots;EditorUtility.SetDirty(r);count++;}
            }
            Check(count==11,sceneName+" expected 11 animated butterfly renderers; got "+count);
            for(int i=0;i<atmospheres.Length;i++)atmospheres[i].enabled=enabled[i];
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            report.Add(sceneName+": "+count+" renderers, existing animation/routes/audio/point light preserved");
            if(opened)EditorSceneManager.CloseScene(scene,true);
        }
        AssetDatabase.SaveAssets();SceneView.RepaintAll();
        foreach(var a in UnityEngine.Object.FindObjectsByType<S1S2Atmosphere>(FindObjectsSortMode.None))a.Apply();
        return string.Join("; ",report)+". Textured emission, alpha clip .4, double sided. Original ImportTest/TestData materials unchanged.";
    }
}
