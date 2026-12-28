using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using WalkingExperience.Production;
public static class InspectGroundRoomCrawl
{
    static string Path(Transform t){string p=t.name;while(t.parent){t=t.parent;p=t.name+"/"+p;}return p;}
    static object Material(Material m)=>new{m.name,path=AssetDatabase.GetAssetPath(m),shader=m.shader.name,tex=m.mainTexture?AssetDatabase.GetAssetPath(m.mainTexture):null,
        mode=m.HasProperty("_Mode")?m.GetFloat("_Mode"):-1,grid=m.HasProperty("_Grid")?m.GetFloat("_Grid"):-1,id=m.HasProperty("_ID")?m.GetFloat("_ID"):-1,cut=m.HasProperty("_Cut")?m.GetFloat("_Cut"):-1,color=m.HasProperty("_Color")?m.GetColor("_Color").ToString():null};
    public static string Read()
    {
        var old=SceneManager.GetActiveScene();var scene=SceneManager.GetSceneByPath("Assets/Production/Scenes/World_S3.unity");bool opened=!scene.isLoaded;
        if(opened)scene=EditorSceneManager.OpenScene("Assets/Production/Scenes/World_S3.unity",OpenSceneMode.Additive);
        try{
            var stages=UnityEngine.Object.FindObjectsByType<ProductionStage>(FindObjectsInactive.Include,FindObjectsSortMode.None);
            var s3=UnityEngine.Object.FindFirstObjectByType<S3Experience>();
            var result=new{
                renderers=stages.SelectMany(x=>x.GetComponentsInChildren<Renderer>(true)).Where(r=>r.name.Contains("Ground")||r.name.StartsWith("D5_")||Path(r.transform).Contains("WhiteRoom")).Select(r=>new{path=Path(r.transform),r.enabled,pos=r.transform.localPosition.ToString("F3"),scale=r.transform.lossyScale.ToString("F3"),materials=r.sharedMaterials.Select(Material)}),
                grids=s3.GetComponentsInChildren<S3GridPlane>(true).Select(g=>new{path=Path(g.transform),rotatesWithWorld=g.transform.IsChildOf(s3.worldRoot),pos=g.transform.localPosition.ToString("F3"),rotation=g.transform.localEulerAngles.ToString("F1"),size=g.size.ToString("F3"),g.hasOpening,openingCenter=g.openingCenter.ToString("F3"),openingSize=g.openingSize.ToString("F3"),g.available}),
                crawl=new{s3.crouchHeadHeight,s3.openingMargin,s3.floorHeight,s3.minimumFloorLift,s3.rotatedRoomHeight,s3.headClearance,crawlPoint=s3.crawlPoint.localPosition.ToString("F3"),tunnelPoint=s3.tunnelPoint.localPosition.ToString("F3")},
                atmosphere=stages.Select(s=>new{scene=s.gameObject.scene.name,sky=s.skybox?AssetDatabase.GetAssetPath(s.skybox):null,exposure=s.skybox&&s.skybox.HasProperty("_Exposure")?s.skybox.GetFloat("_Exposure"):-1,settings=s.GetComponentsInChildren<S1S2Atmosphere>(true).Select(a=>new{a.worldBrightness,a.backgroundBrightness,a.modelGridBrightness,a.mainLightIntensity,a.fogStart,a.fogEnd,color=a.fogColor.ToString(),a.butterflyLightRange,a.butterflyLightIntensity})})
            };
            return Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented);
        }finally{if(opened)EditorSceneManager.CloseScene(scene,true);if(old.IsValid()&&old.isLoaded)SceneManager.SetActiveScene(old);}
    }
}
