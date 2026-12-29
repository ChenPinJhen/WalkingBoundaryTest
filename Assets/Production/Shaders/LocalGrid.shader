Shader "WalkingExperience/LocalGrid"
{
    Properties
    {
        [HDR][MainColor] _BaseColor("Grid Color", Color) = (0.3,1.5,1.2,1)
        [HideInInspector] _GridCenter("Center", Vector) = (0,0,0,0)
        [HideInInspector] _GridFade("Inner and outer radius", Vector) = (0.6,0.9,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor, _GridCenter, _GridFade;
            CBUFFER_END
            struct Input { float3 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Output { float4 pos : SV_POSITION; float3 world : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Output Vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Output o;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world = TransformObjectToWorld(v.vertex);
                o.pos = TransformWorldToHClip(o.world);
                return o;
            }
            half4 Frag(Output i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float d = distance(i.world, _GridCenter.xyz);
                return half4(_BaseColor.rgb, _BaseColor.a * (1 - smoothstep(_GridFade.x, _GridFade.y, d)));
            }
            ENDHLSL
        }
    }
}
