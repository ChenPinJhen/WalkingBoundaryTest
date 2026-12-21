using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using WalkingExperience.Production;

public static class BuildProductionExperience
{
    const string Folder = "Assets/Production";
    const string PrefabPath = "Assets/S1/Ready/S1_VR.prefab";
    static string ScenePath(string name) => Folder + "/Scenes/" + name + ".unity";
    static void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
    static Material Material(string name, Color color, bool transparent)
    {
        string path = Folder + "/Materials/" + name + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path); if (existing) return existing;
        var shader = Shader.Find("Universal Render Pipeline/Unlit"); Require(shader, "URP Unlit shader missing");
        var material = new Material(shader) { name = name };
        material.SetColor("_BaseColor", color); material.SetFloat("_Cull", 0f);
        if (transparent)
        {
            material.SetFloat("_Surface", 1f); material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetOverrideTag("RenderType", "Transparent"); material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); material.renderQueue = 4000;
        }
        AssetDatabase.CreateAsset(material, path); return material;
    }
    static void ConfigurePrefab(Material grid)
    {
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var boundary = root.GetComponent<EditableBoundary>();
            if (!boundary) boundary = root.AddComponent<EditableBoundary>();
            boundary.gridMaterial = grid;
            if (boundary.walls.Count == 0)
            {
                var gates = root.GetComponent<S1Gates>(); Require(gates && gates.gates.Length == 5, "Five authored gates required");
                for (int i = 0; i < gates.gates.Length; i++)
                {
                    Transform gate = gates.gates[i]; Vector3 center = root.transform.InverseTransformPoint(gate.position); center.y = 0f;
                    Vector3 along = root.transform.InverseTransformDirection(gate.right).normalized;
                    float length = Mathf.Max(gates.aperture[i].x * 2f + 0.6f, gates.aperture[i].w * 2f);
                    var wall = new EditableBoundary.Wall { name = i == 4 ? "S2 出口 D5" : "S1 邊界 " + gate.name, a = center - along * length * 0.5f, b = center + along * length * 0.5f, height = 2.5f };
                    wall.openings.Add(new EditableBoundary.Opening { name = gate.name + " 門洞", center = length * 0.5f, width = gates.aperture[i].x * 2f, height = Mathf.Min(2.4f, gates.aperture[i].y), enabled = i >= 3, nextScene = i == 4 });
                    boundary.walls.Add(wall);
                    if (i < 3) boundary.steps.Add(new EditableBoundary.ShrinkStep { name = gate.name + " 觸發後內縮 0.15m", wallId = wall.id });
                }
                // The TV trigger is an editable seed, not an inferred physical wall.
                var tv = new EditableBoundary.Wall { name = "S2 TV 前網格（請依展場調整）", a = new Vector3(2.65f, 0f, -2.45f), b = new Vector3(2.65f, 0f, -0.55f), height = 2.5f };
                boundary.walls.Add(tv);
                boundary.steps.Add(new EditableBoundary.ShrinkStep { name = "S2 TV 前再內縮 0.15m", wallId = tv.id });
            }
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
    static Bounds BoundsOf(GameObject model)
    {
        var renderers = model.GetComponentsInChildren<Renderer>(true); Require(renderers.Length > 0, "Model has no renderer: " + model.name);
        Bounds bounds = renderers[0].bounds; foreach (var r in renderers) bounds.Encapsulate(r.bounds); return bounds;
    }
    static void AddLight(Transform parent)
    {
        var light = new GameObject("舞台主光").AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1f;
        light.shadows = LightShadows.None; light.transform.SetParent(parent, false); light.transform.localRotation = Quaternion.Euler(45f, -30f, 0f);
    }
    static void CreateWorld(string name, string assetPath, Material skybox, Material grid)
    {
        Require(!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath(name)), "Scene already exists; builder will not overwrite: " + name);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        var root = new GameObject(name); var stage = root.AddComponent<ProductionStage>(); stage.skybox = skybox;
        var content = new GameObject("Content"); content.transform.SetParent(root.transform, false); stage.content = content;
        var entry = new GameObject("EntryAnchor"); entry.transform.SetParent(root.transform, false); entry.transform.localPosition = new Vector3(0, 0, name == "World_PinkRoom" ? -1.4f : -2.35f); stage.entry = entry.transform;
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath); Require(asset, "Missing content: " + assetPath);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene); model.transform.SetParent(content.transform, false);
        if (assetPath == PrefabPath)
        {
            var spawn = model.transform.Find("XR_Start"); if (spawn) { entry.transform.position = spawn.position; entry.transform.rotation = spawn.rotation; }
        }
        else
        {
            var bounds = BoundsOf(model);
            float fit = Mathf.Min(5f / Mathf.Max(bounds.size.x, 0.01f), 6f / Mathf.Max(bounds.size.z, 0.01f));
            model.transform.localScale *= fit;
            bounds = BoundsOf(model);
            model.transform.position -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            var boundaryObject = new GameObject("可編輯網格"); boundaryObject.transform.SetParent(content.transform, false);
            var b = boundaryObject.AddComponent<EditableBoundary>(); b.gridMaterial = grid;
            var points = new[] { new Vector3(-2.5f, 0, -3), new Vector3(2.5f, 0, -3), new Vector3(2.5f, 0, 3), new Vector3(-2.5f, 0, 3) };
            for (int i = 0; i < points.Length; i++) b.walls.Add(new EditableBoundary.Wall { name = "預覽網格 " + (i + 1), a = points[i], b = points[(i + 1) % points.Length] });
            b.walls[2].openings.Add(new EditableBoundary.Opening { name = "換場測試出口", center = 2.5f, width = 1f, nextScene = name != "World_Building" });
        }
        AddLight(content.transform);
        EditorSceneManager.SaveScene(scene, ScenePath(name)); EditorSceneManager.CloseScene(scene, true);
    }
    static void CreateCore(Material fade)
    {
        string path = ScenePath("ProductionCore"); Require(!AssetDatabase.LoadAssetAtPath<SceneAsset>(path), "Core already exists; not overwritten");
        var core = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        var sourceScene = EditorSceneManager.OpenScene("Assets/Scenes/TestData.unity", OpenSceneMode.Additive);
        var rig = sourceScene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<OVRCameraRig>(true)).FirstOrDefault();
        Require(rig, "Existing Meta camera rig missing from TestData");
        SceneManager.SetActiveScene(core);
        var copied = UnityEngine.Object.Instantiate(rig.transform.root.gameObject); copied.name = "XR Rig（常駐）";
        SceneManager.MoveGameObjectToScene(copied, core);
        copied.transform.SetPositionAndRotation(new Vector3(0f, 0f, -2.35f), Quaternion.identity);
        var copyRig = copied.GetComponentInChildren<OVRCameraRig>(true);
        copied.AddComponent<ProductionRigSimulator>();
        EditorSceneManager.CloseScene(sourceScene, true);
        var owner = new GameObject("Experience Flow（換場控制）").AddComponent<ProductionSceneFlow>(); owner.headset = copyRig.centerEyeAnchor;
        owner.chapters = new[] {
            new ProductionSceneFlow.Chapter { name = "S1＋S2 門與長廊", scenePath = ScenePath("World_S1S2") },
            new ProductionSceneFlow.Chapter { name = "S3＋S4 粉色房間", scenePath = ScenePath("World_PinkRoom") },
            new ProductionSceneFlow.Chapter { name = "S5 美援大樓", scenePath = ScenePath("World_Building") }
        };
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad); quad.name = "換場淡出（跟隨頭顯）";
        UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.transform.SetParent(copyRig.centerEyeAnchor, false); quad.transform.localPosition = new Vector3(0, 0, 0.25f); quad.transform.localScale = Vector3.one * 2f;
        var renderer = quad.GetComponent<MeshRenderer>(); renderer.sharedMaterial = fade; renderer.enabled = false; renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false; owner.fadeScreen = renderer;
        EditorSceneManager.SaveScene(core, path); EditorSceneManager.CloseScene(core, true);
    }
    public static string Build()
    {
        Require(!Application.isPlaying, "Exit Play first");
        Require(!Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Any(s => s.isDirty), "Save open scenes before building");
        foreach (var folder in new[] { "Materials", "Scenes" })
            if (!AssetDatabase.IsValidFolder(Folder + "/" + folder)) AssetDatabase.CreateFolder(Folder, folder);
        var grid = Material("BoundaryGrid", new Color(0.3f, 1.5f, 1.2f, 1f), false);
        var fade = Material("TransitionFade", new Color(0, 0, 0, 0), true);
        var sky = AssetDatabase.LoadAssetAtPath<Material>("Assets/Models/Sky1.mat");
        ConfigurePrefab(grid);
        CreateWorld("World_S1S2", PrefabPath, sky, grid);
        CreateWorld("World_PinkRoom", "Assets/Models/s3_粉色房間.glb", sky, grid);
        CreateWorld("World_Building", "Assets/Models/美援2F（5_5）.glb", sky, grid);
        CreateCore(fade);
        var paths = new[] { ScenePath("ProductionCore"), ScenePath("World_S1S2"), ScenePath("World_PinkRoom"), ScenePath("World_Building") };
        EditorBuildSettings.scenes = paths.Select(p => new EditorBuildSettingsScene(p, true)).Concat(EditorBuildSettings.scenes.Where(s => !paths.Contains(s.path))).ToArray();
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(paths[0]);
        var world = EditorSceneManager.OpenScene(paths[1], OpenSceneMode.Additive); SceneManager.SetActiveScene(world);
        var boundary = world.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<EditableBoundary>(true)).First();
        Selection.activeGameObject = boundary.gameObject;
        SceneView.lastActiveSceneView?.LookAt(new Vector3(0, 1f, 0), Quaternion.Euler(60, 0, 0), 8f);
        return "Created editable S1_VR boundaries, 3 additive content scenes, persistent Meta rig, preload and fade transitions. Original ImportTest/TestData preserved.";
    }
}
