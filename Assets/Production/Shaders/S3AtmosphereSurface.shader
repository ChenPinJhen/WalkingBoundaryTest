Shader "Walking Experience/S3 Atmosphere Surface" {
Properties {
 _MainTex ("Image", 2D) = "white" {}
 _Color ("Tint",Color)=(1,1,1,1)
 _Mode ("0 surface, 1 tile, 2 tunnel, 3 hall",Float)=0
 _Glow ("Brightness",Range(0,4))=1
 _LineWidth ("Grid half width",Range(.004,.05))=.019
 _LineColor ("Grid blue",Color)=(.08,.28,.96,1)
 _TVSpill ("TV reflected light",Range(0,1))=.28
 _Dark ("Dark level",Range(0,0.4))=0.014
}
SubShader {
 Tags {"RenderType"="Opaque" "Queue"="Geometry"}
 Pass {
 Cull Off
 CGPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
#include "DoorLights.cginc"
float4x4 _Frame6,_Frame7;
// Positions are in Door06 / Door07 space, so the light rolls with the hall.
float3 apertureLight(float3 p,float3 q,float2 aa){
 float2 a=abs(p.xy-float2(-.07,1.335));
 float2 b=abs(p.xy-float2(-.07,.56));

 float2 pane=1-smoothstep(float2(.076,.278)-aa,float2(.076,.278)+aa,a);
 float2 vent=1-smoothstep(float2(.0775,.284)-aa,float2(.0775,.284)+aa,b);
 float blades=.50+.50*cos((p.y-.29)*209.43951)*saturate(1-aa.y*60);
 float2 wa=a*float2(5.6,3.5),wb=b*float2(7,4);
 float soft=.16*exp2(-dot(wa,wa))+.047*exp2(-dot(wb,wb));
 float3 window=_DoorLeaks[1].rgb*(soft+pane.x*pane.y*.57+vent.x*vent.y*(.01+.18*blades*blades));
 float2 lens=q.xy-float2(0,1.47);
 float r=length(lens);
 float3 eye=_DoorLeaks[2].rgb*(1.7*(1-smoothstep(.011,.016,r))+.095*exp2(-35*r)+.012*exp2(-7*r));
 return window*step(abs(p.z),.057)+eye*step(abs(q.z),.057);
}
 struct app {float4 vertex:POSITION; float3 normal:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 n:TEXCOORD1;float3 p:TEXCOORD2;float3 w:TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO};
 float _S1AtmosphereActive,_S1GridBrightness;float4 _S1Ambient,_S1Butterfly,_S1ButterflyColor,_S1Fog,_S1FogColor,_S1LightShape;
 sampler2D _MainTex;float4 _Color,_LineColor,_TVCenter;float _LineWidth,_TVSpill;float _Glow,_Mode,_Dark;
 v2f vert(app v){
 v2f o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_OUTPUT(v2f,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
 o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.n=UnityObjectToWorldNormal(v.normal);o.p=v.vertex.xyz;o.w=mul(unity_ObjectToWorld,v.vertex).xyz;return o;}
 half4 frag(v2f i):SV_Target{
 UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
 float3 c=tex2D(_MainTex,i.uv).rgb*_Color.rgb;float3 albedo=c;
 float3 n=normalize(i.n);
 float diffuse=.4+.6*saturate(dot(n,normalize(float3(-.4,.75,.41))));
 float tileMask=0;
 if(_Mode==1){
 float2 edge=abs(frac(i.uv+.5)-.5);float2 w=max(fwidth(i.uv),.0001);
 float2 grid=smoothstep(_LineWidth-w*.5,_LineWidth+w*.5,edge);
 tileMask=1-min(grid.x,grid.y);
 c*=.83+.16*abs(n.y);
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
  float3 lamp=doorLights(i.w,-1);
  float3 p=mul(_Frame6,float4(i.w,1)).xyz;
  float3 q=mul(_Frame7,float4(i.w,1)).xyz;
  float2 aa=clamp(fwidth(p.xy)*.55,.0006,.008);
  bool panel=abs(p.z)<.06 && abs(p.x+.07)<.10 && p.y>.22 && p.y<1.7;
  bool lens=abs(q.z)<.06 && abs(q.x)<.04 && abs(q.y-1.47)<.04;
  bool hall=_Mode==3 || (_Mode==0 && (panel||lens));
  if(hall){
   float3 localN=mul((float3x3)_Frame6,n);
   float3 ray=float3(-p.x,1.26-p.y,-p.z);
   float key=saturate(dot(localN,normalize(ray+float3(0,0,.001))));
   float bounce=saturate(1-abs(p.y-1)*.55);
   float shade=.21+.53*bounce+.38*key;
   float side=abs(p.x);
   float edge=1-.52*smoothstep(.28,.43,side)*(1-smoothstep(.04,.32,min(abs(p.z),abs(q.z))));
   float corner=1-.5*smoothstep(.52,.72,side)*smoothstep(.6,1,abs(p.y-1));
   float relief=.46+.54*saturate(dot(localN,normalize(float3(-p.x,.4,.62))));
   float fac=lerp(.95,relief*1.4,smoothstep(.46,.6,side))*edge*corner;
   float handle=step(.055,abs(p.z))*step(abs(p.z),.1)*step(side,.39)*step(abs(p.y-.955),.09);
   fac*=1-.7*handle;
   result+=albedo*float3(.055,.022,.017)*shade*fac;
   result+=albedo*lamp*float3(.29,.148,.10)*(.39+.61*key)*fac;
   float glint=saturate(dot(reflect(-ray*rsqrt(max(.0001,dot(ray,ray))),localN),normalize(_WorldSpaceCameraPos-i.w)));
   glint*=glint;glint=glint*glint*glint;glint*=glint;
   result+=lamp*float3(.07,.04,.024)*glint*smoothstep(.45,.61,side);
  }else result+=albedo*lamp*.22;
  float fog=saturate((length(_WorldSpaceCameraPos-i.w)-_S1Fog.x)/max(.1,_S1Fog.y))*_S1Fog.z;
  result=lerp(result,_S1FogColor.rgb,hall?fog*.38:fog);
  if(hall && (abs(p.z)<.06||abs(q.z)<.06))result+=apertureLight(p,q,aa)*(1-.2*fog);
 }
 if(_Mode==1){
  float spill=saturate(1-distance(_TVCenter.xyz,i.w)/1.45);
  result=max(result,c*.68);
  result+=float3(.32,.68,1)*spill*spill*_TVCenter.w*_TVSpill;
  // Preserve the blue even when D5 or the guide washes over the wall.
  result=lerp(result,_LineColor.rgb,tileMask);
 }
 return half4(result,1);}
 ENDCG
 }
}
}
