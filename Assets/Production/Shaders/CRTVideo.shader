Shader "Walking Experience/CRT Video" {
Properties {
 [MainTexture] _MainTex("Video",2D)="black"{}
 [MainColor] _Color("Tint",Color)=(1,1,1,1)
 _ScreenAspect("Screen width / height",Float)=1.21
 _Gain("Brightness",Range(0,5))=1.8
 _Glow("Screen glow",Range(0,.4))=.055
}
SubShader {
 Tags { "RenderType"="Opaque" }
 Pass {
 Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _MainTex_TexelSize, _Color;
 float _ScreenAspect,_Gain,_Glow;
 struct Input {float4 vertex:POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct Output {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO};
 Output vert(Input v){
 Output o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_OUTPUT(Output,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
 o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;return o;}
 half4 frag(Output i):SV_Target{
 UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
 float ratio=_MainTex_TexelSize.z/max(1,_MainTex_TexelSize.w)/_ScreenAspect;
 float2 uv=(i.uv-.5)*max(1,float2(1/ratio,ratio))+.5;
 float2 edge=min(uv,1-uv);
 float mask=step(0,min(edge.x,edge.y));
 float3 image=tex2D(_MainTex,saturate(uv)).rgb;
 return half4((image*_Gain+float3(.48,.76,1)*_Glow)*mask*_Color.rgb,1);
 }
 ENDCG
 }
}
}
