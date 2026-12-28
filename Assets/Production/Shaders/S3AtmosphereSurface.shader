Shader "Walking Experience/S3 Atmosphere Surface" {
Properties {
 _MainTex ("Image", 2D) = "white" {}
 _Color ("Tint",Color)=(1,1,1,1)
 _Mode ("0 surface, 1 tile, 2 tunnel, 3 hall",Float)=0
 _Glow ("Brightness",Range(0,4))=1
 _Dark ("Dark level",Range(0,0.4))=0.014
}
SubShader {
 Tags {"RenderType"="Opaque" "Queue"="Geometry"}
 Pass {
 Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 struct app {float4 vertex:POSITION; float3 normal:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 n:TEXCOORD1;float3 p:TEXCOORD2;float3 w:TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO};
 float _S1AtmosphereActive,_S1GridBrightness;float4 _S1Ambient,_S1Butterfly,_S1ButterflyColor,_S1Fog,_S1FogColor,_S1LightShape;
 sampler2D _MainTex;float4 _Color;float _Glow,_Mode,_Dark;
 v2f vert(app v){
 v2f o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_OUTPUT(v2f,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
 o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.n=UnityObjectToWorldNormal(v.normal);o.p=v.vertex.xyz;o.w=mul(unity_ObjectToWorld,v.vertex).xyz;return o;}
 half4 frag(v2f i):SV_Target{
 UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
 float3 c=tex2D(_MainTex,i.uv).rgb*_Color.rgb;float3 albedo=c;
 float3 n=normalize(i.n);
 float diffuse=.4+.6*saturate(dot(n,normalize(float3(-.4,.75,.41))));
 if(_Mode==1){
 float2 edge=abs(frac(i.uv+.5)-.5);float2 w=max(fwidth(i.uv),.0001);
 float2 grid=smoothstep(.008-w*.48,.008+w*.48,edge);
 c=lerp(float3(.095,.21,.86),c,min(grid.x,grid.y))*(.83+.16*abs(n.y));
 }else if(_Mode==2){
 float3 p=i.p;float bands=sin(33*p.y+7*sin(11*p.x)+5*sin(17*p.z));
 c*= _Dark*(.63+.37*diffuse)*(.90+.10*bands);
 }else if(_Mode==3)c*=diffuse*.115;
 else c*=.65+.35*diffuse;
  float3 result=c*_Glow;
 if(_S1AtmosphereActive>.5){
  float3 toLight=_S1Butterfly.xyz-i.w;
  float d=length(toLight);float falloff=pow(saturate(1-d/max(.1,_S1Butterfly.w)),max(1,_S1LightShape.x));
  if(dot(n,_WorldSpaceCameraPos-i.w)<0)n=-n;
  float wrap=saturate(_S1LightShape.y);float diffuse=wrap+(1-wrap)*saturate(dot(n,toLight/max(.001,d)));
  result*=_Mode==1?max(_S1Ambient.rgb,_S1GridBrightness.xxx):_S1Ambient.rgb;
  result+=albedo*_S1ButterflyColor.rgb*falloff*diffuse*(_Mode==2?.15:.35);
  float fog=saturate((length(_WorldSpaceCameraPos-i.w)-_S1Fog.x)/max(.1,_S1Fog.y))*_S1Fog.z;
  result=lerp(result,_S1FogColor.rgb,fog);
 }
 return half4(result,1);}
 ENDCG
 }
}
}
