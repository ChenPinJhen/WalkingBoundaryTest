using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using WalkingExperience.Production;

public static class ConfigureS1S2
{
    public static string Build()
    {
        var sourceScene=EditorSceneManager.OpenScene("Assets/Scenes/TestData.unity",OpenSceneMode.Additive);
        var old=sourceScene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ButterflyGuide>(true)).First();
        var visual=(Transform)new SerializedObject(old).FindProperty("butterfly").objectReferenceValue;
        var copy=UnityEngine.Object.Instantiate(visual.gameObject);copy.name="S1S2 蝴蝶飛行（TestData 外觀）";
        foreach(var legacy in copy.GetComponentsInChildren<ButterflyGuide>(true))UnityEngine.Object.DestroyImmediate(legacy);
        var root=PrefabUtility.LoadPrefabContents("Assets/S1/Ready/S1_VR.prefab");
        try
        {
            SceneManager.MoveGameObjectToScene(copy,root.scene);copy.transform.SetParent(root.transform,false);
            copy.transform.localPosition=Vector3.zero;copy.transform.localRotation=Quaternion.identity;
            var existing=root.transform.Find("Butterfly");if(existing)existing.gameObject.SetActive(false);
            var b=root.GetComponent<EditableBoundary>();b.walls.Clear();b.steps.Clear();b.automaticShrinkOnApproach=false;
            var g=root.GetComponent<S1Gates>();
            EditableBoundary.Wall Wall(string name,Vector3 a,Vector3 end)
            {var w=new EditableBoundary.Wall{name=name,a=a,b=end};b.walls.Add(w);return w;}
            const float left=-2.86f,top=3.1f,right=4f,s1Right=3.14f,bottom=-2.5f,notch=1.94f,zNotch=0.1f;
            b.gridMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Production/Materials/S1S2LocalGrid.mat");
            var s1=new[]{
                Wall("S1 D1 完整北側",new(left,0,top),new(notch,0,top)),
                Wall("S1 右上直邊",new(notch,0,top),new(notch,0,zNotch)),
                Wall("S1 缺角橫邊",new(notch,0,zNotch),new(s1Right,0,zNotch)),
                Wall("S1 右下直邊",new(s1Right,0,zNotch),new(s1Right,0,bottom)),
                Wall("S1 D2 完整南側",new(s1Right,0,bottom),new(left,0,bottom)),
                Wall("S1 D3 完整西側",new(left,0,bottom),new(left,0,top))};
            var contacts=new[]{s1[0],s1[4],s1[5]};
            foreach(var w in contacts)b.steps.Add(new EditableBoundary.ShrinkStep{name=w.name+" 隱藏後內縮 0.15m",wallId=w.id});
            Vector3 entry=g.gates[3].position;entry.y=0;
            var d4=Wall("D4 穿門判定",new(entry.x,0,-2.45f),new(entry.x,0,-0.65f));
            d4.flipInward=true;
            var opening=new EditableBoundary.Opening{name="D4 進入 S2",center=0.89f,width=0.906f,height=2.11f,enabled=true,nextScene=false};d4.openings.Add(opening);
            var s2=new[]{
                Wall("S2 走廊內側北牆",new(entry.x,0,-0.68f),new(1.8f,0,-0.68f)),
                Wall("S2 走廊內側南牆",new(1.8f,0,-2.42f),new(entry.x,0,-2.42f)),
                Wall("S2 小房間內側北牆",new(1.8f,0,0.07f),new(right,0,0.07f)),
                Wall("S2 小房間內側南牆",new(right,0,-2.47f),new(1.8f,0,-2.47f)),
                Wall("S2 TV 底部",new(right,0,0.07f),new(right,0,-2.47f)),
                Wall("S2 後端（S1 初始最左側）",new(left,0,-2.42f),new(left,0,-0.68f)),
                Wall("S2 小房間入口北側接縫",new(1.8f,0,-0.68f),new(1.8f,0,0.07f)),
                Wall("S2 小房間入口南側接縫",new(1.8f,0,-2.47f),new(1.8f,0,-2.42f))};
            foreach(var w in s2)w.active=false;
            b.steps.Add(new EditableBoundary.ShrinkStep{name="S2 TV 網格 隱藏後再內縮 0.15m",wallId=s2[4].id});
            var interaction=root.GetComponent<S1S2Interaction>();if(!interaction)interaction=root.AddComponent<S1S2Interaction>();
            interaction.boundary=b;interaction.gates=g;interaction.butterfly=copy.transform;
            interaction.contactWallIds=contacts.Select(w=>w.id).ToArray();interaction.explorationWallIds=s1.Select(w=>w.id).Concat(new[]{d4.id}).ToArray();
            interaction.corridorWallIds=s2.Select(w=>w.id).ToArray();interaction.d4OpeningId=opening.id;interaction.tvWallId=s2[4].id;
            interaction.flightStops=new[]{
                new S1S2Interaction.Stop{name="D1 門後／觸發北側網格後前進",position=new(-1.85f,1.3f,top+0.45f)},
                new S1S2Interaction.Stop{name="D2 右側路點（自行對位門模型）",position=new(notch+0.45f,1.3f,0.6f)},
                new S1S2Interaction.Stop{name="D3 門後／觸發西側網格後前進",position=new(left-0.45f,1.3f,-1.62f)},
                new S1S2Interaction.Stop{name="D4 門內／等待穿門",position=new(entry.x+0.6f,1.3f,-1.56f)},
                new S1S2Interaction.Stop{name="S2 TV 前",position=new(right-0.2f,1.3f,-1.4f)}};
            g.gates[0].gameObject.SetActive(true);g.gates[1].gameObject.SetActive(true);g.gates[2].gameObject.SetActive(true);g.gates[3].gameObject.SetActive(false);g.Apply();
            PrefabUtility.SaveAsPrefabAsset(root,"Assets/S1/Ready/S1_VR.prefab");
        }
        finally{PrefabUtility.UnloadPrefabContents(root);EditorSceneManager.CloseScene(sourceScene,true);}
        AssetDatabase.SaveAssets();
        var boundary=UnityEngine.Object.FindFirstObjectByType<EditableBoundary>();Selection.activeObject=boundary;
        return "Configured S1 polygon, hidden shrink, TestData butterfly visuals and five editable stops, D4 gating and S2 model-inner grids. Door transforms unchanged.";
    }
}
