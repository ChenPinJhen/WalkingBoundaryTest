using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Reproducible scene setup. Run against the saved SampleScene before the generated roots exist.
public static class ConfigureButterflyExperience
{
    const string Generated = "Assets/WalkingExperience";
    static void Set(UnityEngine.Object target, string name, Action<SerializedProperty> assign)
    {
        var serialized = new SerializedObject(target);
        var property = serialized.FindProperty(name);
        if (property == null) throw new Exception(target.name + " has no field " + name);
        assign(property); serialized.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(target);
    }
    static GameObject Root(string name, Transform parent)
    {
        var root = new GameObject(name); Undo.RegisterCreatedObjectUndo(root, "Configure butterfly experience");
        root.transform.SetParent(parent, false); return root;
    }
    static Bounds BoundsOf(GameObject model)
    {
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) throw new Exception("No renderers: " + model.name);
        Bounds bounds = renderers[0].bounds; foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }
    static GameObject CreateStage(WalkingBoundary boundary, string name, string path, int stage)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (asset == null) throw new Exception("Missing model: " + path);
        var content = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        content.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        content.transform.localScale = Vector3.one;
        Bounds bounds = BoundsOf(content);
        Vector2 area = boundary.ExplorationSize;
        Vector3 dimensions = new(area.x, stage == 0 ? 0.45f : 2.8f, area.y);
        Quaternion rotation = Quaternion.identity;
        if (stage == 1)
        {
            rotation = boundary.DiagonalRotation;
            dimensions.x = boundary.DiagonalInitialSize.x;
            dimensions.z = boundary.DiagonalInitialSize.y;
        }
        Vector3 scale = new(dimensions.x / Mathf.Max(0.01f, bounds.size.x), dimensions.y / Mathf.Max(0.01f, bounds.size.y), dimensions.z / Mathf.Max(0.01f, bounds.size.z));
        if (stage == 1)
        {
            // The outer walls/roof are wider than the walkable floor. Fit the floor,
            // otherwise a nominal 1.4m corridor leaves only about 0.59m to walk in.
            var floor = content.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => f.name == "Plane");
            if (floor == null || floor.sharedMesh == null) throw new Exception("Corridor floor mesh not found.");
            float floorWidth = floor.transform.TransformVector(Vector3.right * floor.sharedMesh.bounds.size.x).magnitude;
            scale.x = dimensions.x / Mathf.Max(0.01f, floorWidth);
        }
        var root = Root(name, boundary.transform);
        content.transform.SetParent(root.transform, false);
        content.transform.localScale = scale;
        content.transform.localRotation = rotation;
        Vector3 centerAtFloor = new(bounds.center.x, bounds.min.y, bounds.center.z);
        content.transform.localPosition = rotation * -Vector3.Scale(centerAtFloor, scale);
        if (stage == 0) content.transform.localPosition -= Vector3.up * 0.4f;
        foreach (var light in content.GetComponentsInChildren<Light>(true)) light.enabled = false;
        foreach (var camera in content.GetComponentsInChildren<Camera>(true)) camera.enabled = false;
        var scaler = root.AddComponent<BoundaryModelScaler>();
        Set(scaler, "boundary", p => p.objectReferenceValue = boundary);
        Set(scaler, "scaleX", p => p.boolValue = true);
        Set(scaler, "scaleY", p => p.boolValue = false);
        Set(scaler, "scaleZ", p => p.boolValue = true);
        Set(scaler, "shrinkDuration", p => p.floatValue = 5f);
        root.SetActive(stage == 0);
        return root;
    }
    public static string Build()
    {
        if (EditorApplication.isPlaying) throw new Exception("Stop Play Mode first.");
        WalkingBoundary boundary = UnityEngine.Object.FindFirstObjectByType<WalkingBoundary>();
        if (boundary == null || boundary.gameObject.scene.path != "Assets/Scenes/SampleScene.unity") throw new Exception("Open SampleScene with WalkingBoundary first.");
        if (boundary.GetComponent<BoundarySceneSequence>() != null) { if (boundary.GetComponent<ButterflyGuide>() != null) throw new Exception("The scene is already fully configured."); return FinishScene(boundary); }
        if (UniversalRenderPipeline.asset == null) throw new Exception("URP is required.");
        foreach (string path in new[] { "Assets/Models/s1_草地.glb", "Assets/Models/S3_長廊.glb", "Assets/Models/s3_長廊u字.glb", "Assets/Models/s3_粉色房間.glb", "Assets/Models/美援2F（5_5）.glb", "Assets/Models/s1_蝴蝶.fbx" })
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) throw new Exception("Missing model: " + path);
        if (!AssetDatabase.IsValidFolder(Generated)) AssetDatabase.CreateFolder("Assets", "WalkingExperience");
        Undo.RecordObject(boundary, "Configure exploration route");
        Set(boundary, "route", p => p.enumValueIndex = 2);
        Set(boundary, "explorationSize", p => p.vector2Value = new Vector2(5f, 6f));
        Set(boundary, "revealDistance", p => p.floatValue = 0.3f);
        Set(boundary, "straightWidth", p => p.floatValue = 1.4f);
        Set(boundary, "hybridDiagonal", p => p.boolValue = false);
        Set(boundary, "spawnAtLowerLeft", p => p.boolValue = true);
        Set(boundary, "gridHeight", p => p.floatValue = 2.5f);
        // Retire the old visible environment instance; it is preserved as a disabled scene object.
        foreach (var scaler in UnityEngine.Object.FindObjectsByType<BoundaryModelScaler>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        { Undo.RecordObject(scaler.gameObject, "Replace environment sequence"); scaler.gameObject.SetActive(false); scaler.enabled = false; }
        var models = new[] {
            CreateStage(boundary, "自由探索_s1_草地", "Assets/Models/s1_草地.glb", 0),
            CreateStage(boundary, "S3_長廊", "Assets/Models/S3_長廊.glb", 1),
            CreateStage(boundary, "s3_長廊u字", "Assets/Models/s3_長廊u字.glb", 2),
            CreateStage(boundary, "s3_粉色房間", "Assets/Models/s3_粉色房間.glb", 3),
            CreateStage(boundary, "美援大樓", "Assets/Models/美援2F（5_5）.glb", 4) };
        var sequence = Undo.AddComponent<BoundarySceneSequence>(boundary.gameObject);
        Set(sequence, "boundary", p => p.objectReferenceValue = boundary);
        Set(sequence, "models", p => { p.arraySize = models.Length; for (int i = 0; i < models.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = models[i]; });
        sequence.SelectModel(0); sequence.ResumeAutomatic();
        var flight = Root("s1_蝴蝶_飛行引導", boundary.transform);
        var butterflyAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/s1_蝴蝶.fbx");
        var butterflyModel = (GameObject)PrefabUtility.InstantiatePrefab(butterflyAsset);
        butterflyModel.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); butterflyModel.transform.localScale = Vector3.one;
        Bounds butterflyBounds = BoundsOf(butterflyModel);
        float butterflyScale = 0.65f / Mathf.Max(butterflyBounds.size.x, butterflyBounds.size.y, butterflyBounds.size.z);
        butterflyModel.transform.SetParent(flight.transform, false);
        butterflyModel.transform.localScale = Vector3.one * butterflyScale;
        butterflyModel.transform.localPosition = -butterflyBounds.center * butterflyScale;
        flight.transform.localPosition = boundary.SpawnLocalPosition + Vector3.up * 1.2f;
        AnimationClip sourceClip = AssetDatabase.LoadAllAssetsAtPath("Assets/Models/s1_蝴蝶.fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        if (sourceClip == null) throw new Exception("The butterfly model has no flight clip.");
        var clip = UnityEngine.Object.Instantiate(sourceClip); clip.name = "Butterfly In Place Flight";
        var clipSettings = AnimationUtility.GetAnimationClipSettings(clip); clipSettings.loopTime = true; AnimationUtility.SetAnimationClipSettings(clip, clipSettings);
        AssetDatabase.CreateAsset(clip, Generated + "/ButterflyFlight.anim");
        var controller = AnimatorController.CreateAnimatorControllerAtPath(Generated + "/ButterflyFlight.controller");
        var state = controller.layers[0].stateMachine.AddState("In place flight"); state.motion = clip; controller.layers[0].stateMachine.defaultState = state;
        return FinishScene(boundary);
    }
    static string FinishScene(WalkingBoundary boundary)
    {
        var flight = boundary.transform.Find("s1_蝴蝶_飛行引導").gameObject;
        var butterflyModel = flight.transform.GetChild(0).gameObject;
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Generated + "/ButterflyFlight.controller");
        var animator = butterflyModel.GetComponent<Animator>();
        if (animator == null) animator = butterflyModel.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller; animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var materialMap = new Dictionary<Material, Material>();
        foreach (var renderer in butterflyModel.GetComponentsInChildren<Renderer>(true))
        {
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.sharedMaterials = renderer.sharedMaterials.Select(source => {
                if (source == null) return source;
                if (!materialMap.TryGetValue(source, out Material material))
                {
                    material = new Material(source) { name = source.name + " Emission" };
                    if (!material.HasProperty("_EmissionColor")) material.shader = Shader.Find("Universal Render Pipeline/Lit");
                    Color color = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : new Color(0.4f, 0.85f, 1f);
                    material.SetColor("_EmissionColor", new Color(Mathf.Max(0.25f,color.r), Mathf.Max(0.4f,color.g), Mathf.Max(0.5f,color.b)) * 4f);
                    material.EnableKeyword("_EMISSION"); material.SetFloat("_Cull", 0f);
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    AssetDatabase.CreateAsset(material, Generated + "/ButterflyEmission" + materialMap.Count + ".mat"); materialMap[source] = material;
                }
                return material;
            }).ToArray();
        }
        var glow = Root("蝴蝶微光", flight.transform).AddComponent<Light>();
        glow.type = LightType.Point; glow.color = new Color(0.45f, 0.85f, 1f); glow.intensity = 1.3f; glow.range = 1.8f; glow.shadows = LightShadows.None;
        var guide = Undo.AddComponent<ButterflyGuide>(boundary.gameObject);
        Set(guide, "boundary", p => p.objectReferenceValue = boundary);
        Set(guide, "butterfly", p => p.objectReferenceValue = flight.transform);
        // A separate global profile leaves the project's existing color grading intact.
        var glowVolume = Root("蝴蝶光暈_Bloom", boundary.transform).AddComponent<Volume>();
        glowVolume.isGlobal = true; glowVolume.priority = 20f;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, Generated + "/ButterflyGlowProfile.asset");
        var bloom = profile.Add<Bloom>(true); bloom.intensity.Override(0.55f); bloom.threshold.Override(1f); bloom.scatter.Override(0.6f);
        AssetDatabase.AddObjectToAsset(bloom, profile); glowVolume.sharedProfile = profile;
        UniversalRenderPipeline.asset.supportsHDR = true; EditorUtility.SetDirty(UniversalRenderPipeline.asset);
        foreach (var camera in boundary.Headset.GetComponentInParent<OVRCameraRig>().GetComponentsInChildren<Camera>(true))
        {
            Undo.RecordObject(camera, "Enable butterfly glow"); camera.allowHDR = true;
            var data = camera.GetUniversalAdditionalCameraData(); Undo.RecordObject(data, "Enable butterfly glow"); data.renderPostProcessing = true; data.volumeLayerMask |= 1;
        }
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogColor = new Color(0.12f, 0.17f, 0.22f); RenderSettings.fogDensity = 0.055f;
        CreateMist(boundary);
        EditorSceneManager.MarkSceneDirty(boundary.gameObject.scene);
        EditorSceneManager.SaveScene(boundary.gameObject.scene); AssetDatabase.SaveAssets();
        Selection.activeGameObject = boundary.gameObject; SceneView.RepaintAll();
        return "Configured 5x6 exploration, four-wall diagonal handoff, five model stages, two editable flight paths, source flight animation, emission, bloom and mist.";
    }
    static void CreateMist(WalkingBoundary boundary)
    {
        var texture = new Texture2D(64,64,TextureFormat.RGBA32,false); texture.name = "Soft mist";
        Color[] pixels = new Color[4096];
        for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
        {
            float radius = new Vector2((x-31.5f)/31.5f, (y-31.5f)/31.5f).magnitude;
            float alpha = Mathf.Pow(Mathf.Clamp01(1f-radius), 2f) * Mathf.Lerp(0.5f,1f,Mathf.PerlinNoise(x*0.1f,y*0.1f));
            pixels[y*64+x] = new Color(1f,1f,1f,alpha);
        }
        texture.SetPixels(pixels); texture.Apply(); texture.wrapMode = TextureWrapMode.Clamp;
        AssetDatabase.CreateAsset(texture, Generated + "/SoftMist.asset");
        var material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); material.name = "Thin atmospheric mist";
        material.SetTexture("_BaseMap",texture); material.SetColor("_BaseColor",Color.white);
        material.SetFloat("_Surface",1f); material.SetFloat("_Blend",0f); material.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha); material.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha); material.SetFloat("_ZWrite",0f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); material.SetOverrideTag("RenderType","Transparent"); material.renderQueue = (int)RenderQueue.Transparent;
        AssetDatabase.CreateAsset(material, Generated + "/ThinMist.mat");
        var mist = Root("薄霧_AtmosphericMist", boundary.transform);
        mist.transform.localPosition = Vector3.up * 0.8f;
        var particles = mist.AddComponent<ParticleSystem>(); particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main; main.loop = true; main.prewarm = true; main.duration = 8f; main.startLifetime = 8f; main.startSpeed = 0.02f; main.startSize = new ParticleSystem.MinMaxCurve(1.2f,2.2f); main.startColor = new Color(0.6f,0.75f,0.85f,0.065f); main.maxParticles = 48; main.simulationSpace = ParticleSystemSimulationSpace.Local;
        var emission = particles.emission; emission.rateOverTime = 5f;
        var shape = particles.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(5f,1.6f,6f);
        var noise = particles.noise; noise.enabled = true; noise.strength = 0.08f; noise.frequency = 0.35f;
        var fade = particles.colorOverLifetime; fade.enabled = true;
        Gradient gradient = new(); gradient.SetKeys(new[] { new GradientColorKey(Color.white,0f), new GradientColorKey(Color.white,1f) },new[] { new GradientAlphaKey(0f,0f),new GradientAlphaKey(1f,0.2f),new GradientAlphaKey(1f,0.7f),new GradientAlphaKey(0f,1f) }); fade.color = gradient;
        var renderer = particles.GetComponent<ParticleSystemRenderer>(); renderer.sharedMaterial = material; renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
        particles.Play();
    }
}
