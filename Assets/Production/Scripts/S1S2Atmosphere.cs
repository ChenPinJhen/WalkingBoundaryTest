using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;

namespace WalkingExperience.Production
{
    [ExecuteAlways, DefaultExecutionOrder(400)]
    [AddComponentMenu("Walking Experience/S1S2 Atmosphere")]
    public sealed class S1S2Atmosphere : MonoBehaviour
    {
        [Header("世界亮度")]
        [Range(0f, 1f), Tooltip("地板與牆壁保留的底光；越小越暗。")]
        public float worldBrightness = 0.3f;
        public Color ambientTint = new(0.7f, 0.78f, 0.9f);
        [Range(0f, 1f)] public float backgroundBrightness = 0.10f;
        [Range(0f, 1f)] public float modelGridBrightness = 0.4f;
        [Range(0f, 1f)] public float mainLightIntensity = 0.08f;
        [Header("薄霧（公尺，距離越遠越濃）")]
        public bool fogEnabled = true;
        public Color fogColor = new(0.07f, 0.105f, 0.17f);
        [Min(0f)] public float fogStart = 2f;
        [Min(0.1f)] public float fogEnd = 10f;
        [Header("蝴蝶照明")]
        [Range(0f, 2f)] public float emissionMultiplier = 0.3f;
        public Color emissionTint = new(0.5f, 0.85f, 1f);
        public Color butterflyLightColor = new(0.45f, 0.85f, 1f);
        [Range(0f, 8f)] public float butterflyLightIntensity = 1.3f;
        [Range(0.1f, 5f)] public float butterflyLightRange = 1.8f;
        [Range(0f, 8f), Tooltip("蝴蝶對門洞材質的照明倍率；不影響門洞遮罩。")]
        public float portalLightStrength = 2.5f;
        [Range(1f,5f),Tooltip("自訂場景材質的蝴蝶光衰減；越大，亮區越集中。")]
        public float butterflyFalloffPower = 2.5f;
        [Range(0f,1f),Tooltip("暗面保留的補光；越低，明暗轉折越明顯。")]
        public float butterflyLightWrap = .08f;
        [Header("蝴蝶光暈 Bloom")]
        public bool bloomEnabled = true;
        [Range(0f, 2f)] public float bloomIntensity = 0.35f;
        [Min(0f), Tooltip("低於 1 可讓未開 HDR 的 Mobile 渲染設定也產生光暈。")]
        public float bloomThreshold = 0.8f;
        [Range(0f, 1f)] public float bloomScatter = 0.6f;
        [Header("場景參照（通常不用改）")]
        public Light butterflyLight;
        public Light mainLight;
        public Volume glowVolume;
        public Renderer[] butterflyRenderers;
        [System.Serializable]
        public class DoorLight
        {
            public string name;
            [HideInInspector] public int slot;
            public bool disabled;
            [Range(1,8)] public float falloff=3f;
            public Transform anchor;
            public Vector3 localOffset = new(0,1,.38f);
            public Color color = new(1,.72f,.42f);
            [Range(0,8)] public float intensity = 1.25f;
            [Range(.1f,5)] public float range = 1.65f;
            [Tooltip("D6 長窗和百葉、D7 貓眼的透光亮度倍率")]
            [Range(0,8)] public float seamGlow = 1.8f;
        }
        [Header("門後照明（每扇門獨立調整）")]
        public DoorLight[] doorLights = new DoorLight[0];
        public const int LightsPerDoor=4;
        readonly Vector4[] positions=new Vector4[20], colors=new Vector4[20], groups=new Vector4[5], leaks=new Vector4[5];
        // Use the destination room's lighting even before its chapter begins.
        // Overrides are confined to the entrance renderers, leaving S2 unchanged.
        internal void WhiteRoomLighting(MaterialPropertyBlock block,Vector3 guide)
        {
            int count=PackDoors();
            block.SetVectorArray("_DoorLightPos",positions);
            block.SetVectorArray("_DoorLightTint",colors);
            block.SetVectorArray("_DoorGroups",groups);
            block.SetVectorArray("_DoorLeaks",leaks);
            block.SetInt("_DoorLightCount",count);
            block.SetVector("_S1Ambient",ambientTint.linear*worldBrightness);
            block.SetFloat("_S1GridBrightness",modelGridBrightness);
            block.SetVector("_S1LightShape",new Vector4(butterflyFalloffPower,butterflyLightWrap,0,0));
            block.SetVector("_S1FogColor",fogColor.linear);
            block.SetVector("_S1Fog",new Vector4(fogStart,Mathf.Max(.1f,fogEnd-fogStart),fogEnabled?1:0,0));
            block.SetVector("_S1Butterfly",new Vector4(guide.x,guide.y,guide.z,butterflyLightRange));
            block.SetVector("_S1ButterflyColor",butterflyLightColor.linear*(butterflyLightIntensity*portalLightStrength));
        }
        S1S2Interaction guidance;
        int GuideDoor => Application.isPlaying && guidance ? guidance.LitDoor : 0;
        int PackDoors()
        {
            // Pack enabled lights contiguously. Portal surfaces only sample their own group.
            int active=GuideDoor;
            int count=0;
            for(int group=0;group<5;group++)
            {
                int first=count;
                Vector4 leak=Vector4.zero;
                foreach(var d in doorLights)
                {
                    if(d==null || !d.anchor || (d.slot>=5?d.slot-5:d.slot)!=group)continue;
                    if(active!=0 && d.slot<5 && active!=group+1)continue;
                    if(d.slot==6)Shader.SetGlobalMatrix("_Frame6",d.anchor.worldToLocalMatrix);
                    if(d.slot==7)Shader.SetGlobalMatrix("_Frame7",d.anchor.worldToLocalMatrix);
                    if(d.disabled || !d.anchor.gameObject.activeInHierarchy || d.intensity<=0)continue;
                    var p=d.anchor.TransformPoint(d.localOffset);
                    positions[count]=new Vector4(p.x,p.y,p.z,Mathf.Max(.1f,d.range));
                    var c=d.color.linear*d.intensity;
                    colors[count]=new Vector4(c.r,c.g,c.b,Mathf.Max(1,d.falloff));
                    leak+=new Vector4(c.r,c.g,c.b,0)*d.seamGlow;
                    if(++count-first==LightsPerDoor)break;
                }
                groups[group]=new Vector4(first,count,0,0);
                leaks[group]=leak;
            }
            return count;
        }
        void ApplyDoors()
        {
            int count=PackDoors();
            Shader.SetGlobalVectorArray("_DoorLightPos",positions);
            Shader.SetGlobalVectorArray("_DoorLightTint",colors);
            Shader.SetGlobalVectorArray("_DoorGroups",groups);
            Shader.SetGlobalVectorArray("_DoorLeaks",leaks);
            Shader.SetGlobalInt("_DoorLightCount",count);
            Shader.SetGlobalFloat("_GuideDoor",GuideDoor);
        }
        VolumeProfile transientProfile;
        Bloom bloom;
        sealed class EmissionSlot
        {
            public Renderer renderer;
            public int index;
            public Color originalColor;
            public MaterialPropertyBlock original, working;
        }
        readonly List<EmissionSlot> emissionSlots = new();
        Color appliedEmission = new(-1f, -1f, -1f, -1f);

        void OnEnable() { guidance=GetComponentInChildren<S1S2Interaction>(true); Apply(); }
        void LateUpdate() { Apply(); }
        void OnValidate() { fogEnd = Mathf.Max(fogStart + 0.1f, fogEnd); }

        public void Apply()
        {
            if (!isActiveAndEnabled) return;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambientTint * worldBrightness;
            RenderSettings.fog = fogEnabled;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = Mathf.Max(fogStart + 0.1f, fogEnd);
            if (mainLight) mainLight.intensity = mainLightIntensity;
            if (butterflyLight)
            {
                butterflyLight.color = butterflyLightColor;
                butterflyLight.intensity = butterflyLightIntensity;
                butterflyLight.range = butterflyLightRange;
                butterflyLight.shadows = LightShadows.None;
            }
            ApplyDoors();
            ApplyEmission();
            Shader.SetGlobalFloat("_S1AtmosphereActive", 1f);
            Shader.SetGlobalColor("_S1Ambient", ambientTint.linear * worldBrightness);
            Shader.SetGlobalFloat("_S1Background", backgroundBrightness);
            Shader.SetGlobalFloat("_S1GridBrightness", modelGridBrightness);
            Shader.SetGlobalVector("_S1LightShape",new Vector4(butterflyFalloffPower,butterflyLightWrap,0,0));
            Shader.SetGlobalColor("_S1FogColor", fogColor.linear);
            Shader.SetGlobalVector("_S1Fog", new Vector4(fogStart, Mathf.Max(0.1f, fogEnd - fogStart), fogEnabled ? 1f : 0f, 0f));
            var p = butterflyLight ? butterflyLight.transform.position : Vector3.zero;
            bool lit = butterflyLight && butterflyLight.isActiveAndEnabled;
            Shader.SetGlobalVector("_S1Butterfly", new Vector4(p.x, p.y, p.z, Mathf.Max(0.1f, butterflyLightRange)));
            Shader.SetGlobalColor("_S1ButterflyColor", butterflyLightColor.linear * (lit ? butterflyLightIntensity * portalLightStrength : 0f));
            if (glowVolume)
            {
                // A private transient profile keeps Inspector changes live without modifying
                // shared assets used by TestData or another chapter.
                if (!transientProfile)
                {
                    transientProfile = ScriptableObject.CreateInstance<VolumeProfile>();
                    transientProfile.name = "S1S2 Atmosphere (instance)";
                    transientProfile.hideFlags = HideFlags.HideAndDontSave;
                    bloom = transientProfile.Add<Bloom>(true);
                    glowVolume.profile = transientProfile;
                }
                glowVolume.enabled = bloomEnabled;
                bloom.active = bloomEnabled;
                bloom.intensity.value = bloomIntensity;
                bloom.threshold.value = bloomThreshold;
                bloom.scatter.value = bloomScatter;
                bloom.highQualityFiltering.value = false;
                bloom.downscale.value = BloomDownscaleMode.Quarter;
                bloom.maxIterations.value = 4;
            }
        }

        void ApplyEmission()
        {
            if (emissionSlots.Count == 0 && butterflyRenderers != null)
                foreach (var renderer in butterflyRenderers)
                {
                    if (!renderer) continue;
                    var materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        var m = materials[i];
                        if (!m || !m.HasProperty("_EmissionColor")) continue;
                        var slot = new EmissionSlot { renderer = renderer, index = i,
                            originalColor = m.GetColor("_EmissionColor"), original = new(), working = new() };
                        renderer.GetPropertyBlock(slot.original, i);
                        renderer.GetPropertyBlock(slot.working, i);
                        emissionSlots.Add(slot);
                    }
                }
            Color multiplier = emissionTint.linear * emissionMultiplier;
            if (multiplier == appliedEmission) return;
            foreach (var slot in emissionSlots)
                if (slot.renderer)
                {
                    slot.working.SetColor("_EmissionColor", slot.originalColor * multiplier);
                    slot.renderer.SetPropertyBlock(slot.working, slot.index);
                }
            appliedEmission = multiplier;
        }

        void OnDisable()
        {
            Shader.SetGlobalFloat("_S1AtmosphereActive", 0f);
            RenderSettings.fog = false;
            foreach (var slot in emissionSlots) if (slot.renderer) slot.renderer.SetPropertyBlock(slot.original, slot.index);
            emissionSlots.Clear(); appliedEmission = new Color(-1f, -1f, -1f, -1f);
            if (glowVolume) { glowVolume.profile = null; glowVolume.enabled = false; }
            if (transientProfile)
            {
                if (Application.isPlaying) Destroy(transientProfile);
                else DestroyImmediate(transientProfile);
            }
            transientProfile = null; bloom = null;
        }
    }
}
