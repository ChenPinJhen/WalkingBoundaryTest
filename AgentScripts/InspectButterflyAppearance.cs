using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class InspectButterflyAppearance
{
    static string Path(Transform t){string p=t.name;while(t.parent){t=t.parent;p=t.name+"/"+p;}return p;}
    public static string Read()
    {
        var original=SceneManager.GetActiveScene();
        var source=SceneManager.GetSceneByPath("Assets/Scenes/ImportTest.unity");bool opened=!source.isLoaded;
        if(opened)source=EditorSceneManager.OpenScene("Assets/Scenes/ImportTest.unity",OpenSceneMode.Additive);
        try
        {
            var renderers=source.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Renderer>(true)).Where(r=>Path(r.transform).IndexOf("Butterfly",StringComparison.OrdinalIgnoreCase)>=0||Path(r.transform).Contains("蝴蝶")).ToArray();
            var result=renderers.Select(r=>new {path=Path(r.transform),mesh=r is SkinnedMeshRenderer sk?AssetDatabase.GetAssetPath(sk.sharedMesh):r.GetComponent<MeshFilter>()?AssetDatabase.GetAssetPath(r.GetComponent<MeshFilter>().sharedMesh):null,
                materials=r.sharedMaterials.Select(m=>new{name=m.name,path=AssetDatabase.GetAssetPath(m),shader=m.shader.name,texture=m.mainTexture?AssetDatabase.GetAssetPath(m.mainTexture):null,color=m.HasProperty("_Color")?m.GetColor("_Color").ToString():m.HasProperty("_BaseColor")?m.GetColor("_BaseColor").ToString():null,cut=m.HasProperty("_Cut")?m.GetFloat("_Cut"):m.HasProperty("_Cutoff")?m.GetFloat("_Cutoff"):-1,emission=m.HasProperty("_EmissionColor")?m.GetColor("_EmissionColor").ToString():null}).ToArray()}).ToArray();
            return Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented);
        }
        finally{if(opened)EditorSceneManager.CloseScene(source,true);if(original.IsValid()&&original.isLoaded)SceneManager.SetActiveScene(original);}
    }
}
