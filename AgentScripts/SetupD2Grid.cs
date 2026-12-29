using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using WalkingExperience.Production;
class SetupD2Grid
{
    public static string Run()
    {
        var s=Object.FindFirstObjectByType<S1S2Interaction>();
        if(Application.isPlaying || !s || s.transform.Find("D2/D2 門前觸發網格")) throw new System.Exception("Check S1");
        var b=s.boundary;
        var w=b.walls;
        var shader=Shader.Find("WalkingExperience/LocalGrid");
        if(!shader || ShaderUtil.ShaderHasError(shader) || w[0].id!=s.contactWallIds[0] || w[5].id!=s.contactWallIds[2]) throw new System.Exception("Check grid");
        string path="Assets/Production/Materials/S1S2LocalGrid.mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat){
            mat=new Material(shader){color=b.gridMaterial.color};
            AssetDatabase.CreateAsset(mat,path);
        }
        Undo.RecordObjects(new Object[]{s,b},"S1 grid dimensions and D2 south");
        b.gridMaterial=mat;
        var start=w[5].a;
        Vector3 P(float x,float z)=>start+new Vector3(x,0,z);
        var pts=new[]{P(0,5.6f),P(4.8f,5.6f),P(4.8f,2.6f),P(6,2.6f),P(6,0),start};
        for(int i=0;i<6;i++){w[i].a=pts[i];w[i].b=pts[(i+1)%6];}
        w[1].name="S1 右上直邊";
        w[3].name="S1 右下直邊";
        w[4].name="S1 D2 完整南側";
        w[11].name="S2 TV 底部";
        s.contactWallIds[1]=b.steps[1].wallId=w[4].id;
        b.steps[1].name=w[4].name+" 隱藏後內縮 0.15m";
        foreach(var obj in new Object[]{s,b}){EditorUtility.SetDirty(obj);PrefabUtility.RecordPrefabInstancePropertyModifications(obj);}
        EditorSceneManager.MarkSceneDirty(s.gameObject.scene);
        return EditorSceneManager.SaveScene(s.gameObject.scene)+" "+b.revealRadius+" "+mat.color;
    }
}
