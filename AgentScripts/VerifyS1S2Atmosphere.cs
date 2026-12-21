using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using WalkingExperience.Production;

public static class VerifyS1S2Atmosphere
{
    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
    static async Task Wait(Func<bool> predicate, string message)
    {
        double deadline = EditorApplication.timeSinceStartup + 35;
        while (!predicate()) { if (EditorApplication.timeSinceStartup > deadline) throw new Exception(message); await Task.Delay(50); }
    }
    public static string Editor()
    {
        var a = UnityEngine.Object.FindFirstObjectByType<S1S2Atmosphere>();
        var gates = a.GetComponentInChildren<S1Gates>(true);
        Check(gates.gates.Length == 5, "Door references lost");
        Check(a.glowVolume.profile.TryGet<Bloom>(out var bloom) && bloom.IsActive(), "Bloom not active");
        Check(a.glowVolume.profile != a.glowVolume.sharedProfile, "Shared bloom asset modified");
        Check(UniversalRenderPipeline.asset.supportsHDR, "HDR disabled");
        var cameraData = Camera.main.GetComponent<UniversalAdditionalCameraData>();
        Check(cameraData.renderPostProcessing && (cameraData.volumeLayerMask & (1 << a.glowVolume.gameObject.layer)) != 0, "Camera ignores Bloom");
        foreach (var r in gates.targets)
        {
            if (!r) continue;
            Check(!r.sharedMaterials.Any(m => m && m.shader.name == "S1/VR Door"), "An original portal material remains in production");
        }
        var original = System.IO.File.ReadAllText("Assets/S1/S1Portal.shader");
        var changed = System.IO.File.ReadAllText("Assets/Production/Shaders/S1AtmosphereDoor.shader");
        string visibility(string text) { int start = text.IndexOf("float3 loc("); int end = text.IndexOf(" float4 c=tex2D"); return text.Substring(start, end-start); }
        Check(visibility(original) == visibility(changed), "Portal visibility code changed");
        var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Production/Shaders/S1AtmosphereDoor.shader");
        Check(!ShaderUtil.ShaderHasError(shader), "Shader errors");
        return "PASS: five door bindings, portal visibility code unchanged, production-only material copies, active Bloom/HDR/camera layer mask, shader compilation.";
    }
    public static async Task<string> Play()
    {
        var flow = UnityEngine.Object.FindFirstObjectByType<ProductionSceneFlow>();
        await Wait(() => flow.CurrentIndex == 0 && !flow.Busy, "S1S2 startup");
        int frame = Time.frameCount; await Wait(() => Time.frameCount > frame + 4, "Player frames stopped");
        var a = UnityEngine.Object.FindFirstObjectByType<S1S2Atmosphere>();
        Check(a && RenderSettings.fog && Shader.GetGlobalFloat("_S1AtmosphereActive") == 1f, "S1 atmosphere not applied after Show");
        float old = a.worldBrightness; a.worldBrightness = .31f; a.Apply();
        Check(Mathf.Abs(Shader.GetGlobalColor("_S1Ambient").r - a.ambientTint.linear.r * .31f) < .0001f, "Inspector brightness not live");
        a.worldBrightness = old; a.Apply();
        bool next = flow.GoTo(1); Check(next, "Chapter switch rejected");
        await Wait(() => flow.CurrentIndex == 1 && !flow.Busy, "Next chapter failed");
        Check(!RenderSettings.fog && Shader.GetGlobalFloat("_S1AtmosphereActive") == 0f, "S1 fog leaked into next chapter");
        Check(flow.GoTo(0), "Return chapter rejected");
        await Wait(() => flow.CurrentIndex == 0 && !flow.Busy, "Return to S1 failed");
        a = UnityEngine.Object.FindFirstObjectByType<S1S2Atmosphere>();
        Check(a && RenderSettings.fog && Shader.GetGlobalFloat("_S1AtmosphereActive") == 1f, "Returned S1 atmosphere missing");
        Check(a.glowVolume.profile.TryGet<Bloom>(out var bloom) && bloom.IsActive(), "Returned Bloom missing");
        return "PASS: running frames, live brightness, S1S2 fog/Bloom on startup, next chapter clean, S1S2 fog/Bloom restored on return.";
    }
}
