using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class FixS3CorridorFloorWidth
{
    public static string Apply()
    {
        if (EditorApplication.isPlaying) throw new Exception("Stop Play Mode first.");
        var boundary = UnityEngine.Object.FindFirstObjectByType<WalkingBoundary>();
        var sequence = boundary.GetComponent<BoundarySceneSequence>();
        GameObject stage = sequence.Models[1];
        Transform content = stage.transform.GetChild(0);
        var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/S3_長廊.glb");
        GameObject reference = (GameObject)PrefabUtility.InstantiatePrefab(source);
        bool applied = false;
        try
        {
            reference.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            reference.transform.localScale = Vector3.one;
            var floor = reference.GetComponentsInChildren<MeshFilter>(true).First(f => f.name == "Plane");
            float nativeWidth = floor.transform.TransformVector(Vector3.right * floor.sharedMesh.bounds.size.x).magnitude;
            var renderers = reference.GetComponentsInChildren<Renderer>(true);
            Bounds bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            Vector3 oldScale = content.localScale;
            Vector3 scale = oldScale;
            scale.x = boundary.DiagonalInitialSize.x / nativeWidth;
            Vector3 centerAtFloor = new(bounds.center.x, bounds.min.y, bounds.center.z);
            Undo.RecordObject(content, "Fit S3 corridor walkable floor width");
            content.localScale = scale;
            content.localPosition = content.localRotation * -Vector3.Scale(centerAtFloor, scale);
            PrefabUtility.RecordPrefabInstancePropertyModifications(content);
            EditorUtility.SetDirty(content);
            Undo.RecordObject(sequence, "Preview corrected S3 corridor");
            foreach (var model in sequence.Models) Undo.RecordObject(model, "Preview corrected S3 corridor");
            sequence.PreviewModel(1);
            EditorUtility.SetDirty(sequence);
            Selection.activeGameObject = stage;
            var view = SceneView.lastActiveSceneView;
            if (view != null)
            {
                Quaternion rotation = boundary.transform.rotation * boundary.DiagonalRotation;
                Vector3 target = boundary.transform.TransformPoint(Vector3.up * 1.6f) + rotation * Vector3.forward * 2f;
                view.LookAt(target, rotation, 1.2f, false);
            }
            SceneView.RepaintAll();
            EditorSceneManager.MarkSceneDirty(stage.scene);

            var liveFloor = content.GetComponentsInChildren<MeshFilter>(true).First(f => f.name == "Plane");
            float correctedWidth = liveFloor.transform.TransformVector(Vector3.right * liveFloor.sharedMesh.bounds.size.x).magnitude;
            applied = true;
            return "Native floor width=" + nativeWidth.ToString("F3") + "m; old initial floor width=" + (nativeWidth * oldScale.x).ToString("F3") + "m; corrected=" + correctedWidth.ToString("F3") + "m; content scale=" + scale + "; automatic sequence=" + sequence.Automatic;
        }
        finally { UnityEngine.Object.DestroyImmediate(reference); if (applied) { EditorSceneManager.MarkSceneDirty(stage.scene); EditorSceneManager.SaveScene(stage.scene); } }
    }
}
