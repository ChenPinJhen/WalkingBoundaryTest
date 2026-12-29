using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using WalkingExperience.Production;
public static class S4Editing
{
    [MenuItem("Tools/Walking Experience/開啟 S4 第一間房編輯場景")]
    public static void Open()
    {
        if(Application.isPlaying||!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.OpenScene("Assets/Production/Scenes/ProductionCore.unity");
        var sc=EditorSceneManager.OpenScene(S4TunnelLink.ScenePath,OpenSceneMode.Additive);
        SceneManager.SetActiveScene(sc);
        var root=sc.GetRootGameObjects()[0];
        Selection.activeGameObject=root.GetComponentInChildren<S4Room.S4Controls>(true).gameObject;
        var view=SceneView.lastActiveSceneView;
        if(!view)return;
        var eye=root.GetComponent<ProductionStage>().entry.position+Vector3.up*1.36f;
        var aim=new Vector3(1.72f,1.1f,-.93f);
        var rotation=Quaternion.LookRotation(aim-eye);
        view.in2DMode=false;
        view.orthographic=false;
        view.LookAtDirect(aim,rotation,.7f);
        view.pivot=eye+rotation*Vector3.forward*view.cameraDistance;
        view.Repaint();
    }
}
