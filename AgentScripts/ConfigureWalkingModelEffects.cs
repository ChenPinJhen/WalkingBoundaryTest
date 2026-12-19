using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class ConfigureWalkingModelEffects
{
    static void Set(UnityEngine.Object target,string name,Action<SerializedProperty> action)
    { var serialized = new SerializedObject(target); var field = serialized.FindProperty(name); if (field == null) throw new Exception("Missing field: "+name); action(field); serialized.ApplyModifiedProperties(); EditorUtility.SetDirty(target); }
    public static string Apply()
    {
        if (EditorApplication.isPlaying) throw new Exception("Stop Play Mode first.");
        var boundary = UnityEngine.Object.FindFirstObjectByType<WalkingBoundary>();
        var sequence = boundary.GetComponent<BoundarySceneSequence>();
        foreach (int index in new[]{2,3,4})
        {
            var scaler = sequence.Models[index].GetComponent<BoundaryModelScaler>();
            if (scaler == null) throw new Exception("Model preview/scaling component missing: "+sequence.Models[index].name);
            var editor = Editor.CreateEditor(scaler);
            string inspector = editor.GetType().Name; UnityEngine.Object.DestroyImmediate(editor);
            if (inspector != "BoundaryModelScalerEditor") throw new Exception("Preview Inspector not loaded.");
        }
        for (int index=2;index<=3;index++)
        {
            var model = sequence.Models[index];
            var effect = model.GetComponent<WalkingModelEffect>();
            if (effect == null) effect = Undo.AddComponent<WalkingModelEffect>(model);
            Set(effect,"boundary",p=>p.objectReferenceValue=boundary);
            Set(effect,"mode",p=>p.enumValueIndex=index==2?0:1);
            Set(effect,"degreesPerMeter",p=>p.floatValue=8.9f);
            Set(effect,"effectEnabled",p=>p.boolValue=true);
            Set(effect,"forwardOnly",p=>p.boolValue=false);
            Set(effect,"rotateButterflyGuide",p=>p.boolValue=true);
            if (index==3)
            {
                var shell = model.GetComponentsInChildren<MeshFilter>(true).First(f=>f.name=="房間_四牆天地_接合");
                Bounds meshBounds=shell.sharedMesh.bounds;
                Matrix4x4 matrix=model.transform.worldToLocalMatrix*shell.transform.localToWorldMatrix;
                Bounds bounds=new Bounds(matrix.MultiplyPoint3x4(meshBounds.min),Vector3.zero);
                for(int x=0;x<2;x++) for(int y=0;y<2;y++) for(int z=0;z<2;z++)
                    bounds.Encapsulate(matrix.MultiplyPoint3x4(new Vector3(x==0?meshBounds.min.x:meshBounds.max.x,y==0?meshBounds.min.y:meshBounds.max.y,z==0?meshBounds.min.z:meshBounds.max.z)));
                Vector3 center=new(bounds.center.x,bounds.min.y+0.02f,bounds.center.z);
                Set(effect,"floorCenter",p=>p.vector3Value=center);
                Set(effect,"floorSize",p=>p.vector2Value=new Vector2(Mathf.Max(0.1f,bounds.size.x-0.1f),Mathf.Max(0.1f,bounds.size.z-0.1f)));
                Set(effect,"wallWalkDistance",p=>p.floatValue=1f);
                Set(effect,"maximumWallAngle",p=>p.floatValue=90f);
            }
        }
        bool automatic=sequence.Automatic;
        foreach(int index in new[]{2,3,4,2})
        { sequence.PreviewModel(index); if(sequence.Automatic!=automatic || sequence.Models.Count(m=>m.activeSelf)!=1) throw new Exception("Model preview changed automatic mode."); }
        EditorUtility.SetDirty(sequence);
        Selection.activeGameObject=sequence.Models[2];
        EditorSceneManager.MarkSceneDirty(boundary.gameObject.scene);
        EditorSceneManager.SaveScene(boundary.gameObject.scene); AssetDatabase.SaveAssets(); SceneView.RepaintAll();
        return "Preview verified for U corridor, pink room, building. U: 8.9 degrees/m. Pink: detected floor rectangle, 1m beyond edge to 90 degrees. Both effects wired to matching butterfly visual pose.";
    }
}
