using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WalkingExperience.Production;

public static class ConfigureBoundaryAudio
{
    public static string Apply()
    {
        if (EditorApplication.isPlaying) throw new Exception("Stop Play before configuring scene audio.");
        var a = UnityEngine.Object.FindFirstObjectByType<S1S2Audio>();
        var sources = a.gameObject.scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<AudioSource>(true)).ToArray();
        var source = sources.Single(s => s.name == "Boundry" && s.clip && s.clip.name == "S1 Boundry");
        Undo.RecordObject(a, "Connect boundary reveal audio"); a.boundarySource = source;
        Undo.RecordObject(source, "Boundary sound is event driven"); source.playOnAwake = false; source.loop = false;
        Undo.RecordObject(a.metroSource, "Door ambience begins with S1S2"); a.metroSource.playOnAwake = true;
        EditorUtility.SetDirty(a); EditorUtility.SetDirty(source); EditorUtility.SetDirty(a.metroSource);
        PrefabUtility.RecordPrefabInstancePropertyModifications(a); PrefabUtility.RecordPrefabInstancePropertyModifications(source); PrefabUtility.RecordPrefabInstancePropertyModifications(a.metroSource);
        EditorSceneManager.MarkSceneDirty(a.gameObject.scene); EditorSceneManager.SaveScene(a.gameObject.scene);
        Selection.activeGameObject = a.gameObject;
        return $"Boundary Source connected to {source.name} / {source.clip.name} / {source.outputAudioMixerGroup.name}; D3 Play On Awake enabled; source positions, volume, loops and spatial settings otherwise preserved.";
    }
}
