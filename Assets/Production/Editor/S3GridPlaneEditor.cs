using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WalkingExperience.Production;

[CustomEditor(typeof(S3GridPlane))]
public sealed class S3GridPlaneEditor : Editor
{
    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox("網格在此物件的局部 XY 平面。用 Unity 移動／旋轉工具調整整面；Scene 的方塊與開口控制柄可調尺寸，天花板也適用。",MessageType.Info);
        DrawDefaultInspector();
        var g=(S3GridPlane)target;if(g.headset)EditorGUILayout.LabelField("離實心網格",$"{g.DistanceToSolid(g.headset.position):F3}m");
    }
    void OnSceneGUI()
    {
        var g=(S3GridPlane)target;Transform t=g.transform;Handles.color=Color.cyan;
        using(new Handles.DrawingScope(t.localToWorldMatrix))Handles.DrawWireCube(Vector3.zero,new Vector3(g.size.x,g.size.y,.005f));
        if(Application.isPlaying)return;
        EditorGUI.BeginChangeCheck();
        Vector3 edge=Handles.Slider(t.TransformPoint(new Vector3(g.size.x*.5f,0,0)),t.right,HandleUtility.GetHandleSize(t.position)*.08f,Handles.CubeHandleCap,0f);
        Vector3 top=Handles.Slider(t.TransformPoint(new Vector3(0,g.size.y*.5f,0)),t.up,HandleUtility.GetHandleSize(t.position)*.08f,Handles.CubeHandleCap,0f);
        Vector2 size=new(Mathf.Max(.1f,t.InverseTransformPoint(edge).x*2f),Mathf.Max(.1f,t.InverseTransformPoint(top).y*2f));
        Vector2 center=g.openingCenter,holeSize=g.openingSize;
        if(g.hasOpening)
        {
            Handles.color=Color.green;Vector3 c=Handles.PositionHandle(t.TransformPoint(center),t.rotation);Vector3 local=t.InverseTransformPoint(c);center=new(local.x,local.y);
            var right=Handles.Slider(t.TransformPoint(new Vector3(center.x+holeSize.x*.5f,center.y,0)),t.right,HandleUtility.GetHandleSize(t.position)*.07f,Handles.CubeHandleCap,0f);
            var upper=Handles.Slider(t.TransformPoint(new Vector3(center.x,center.y+holeSize.y*.5f,0)),t.up,HandleUtility.GetHandleSize(t.position)*.07f,Handles.CubeHandleCap,0f);
            holeSize=new(Mathf.Max(.1f,(t.InverseTransformPoint(right).x-center.x)*2),Mathf.Max(.1f,(t.InverseTransformPoint(upper).y-center.y)*2));
        }
        if(EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(g,"Edit S3 grid and opening");g.size=size;g.openingCenter=center;g.openingSize=holeSize;g.Invalidate();EditorUtility.SetDirty(g);
            if(PrefabUtility.IsPartOfPrefabInstance(g))PrefabUtility.RecordPrefabInstancePropertyModifications(g);
            EditorSceneManager.MarkSceneDirty(g.gameObject.scene);
        }
    }
}
