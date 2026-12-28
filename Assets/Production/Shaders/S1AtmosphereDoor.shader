Shader "Walking Experience/S1S2 Atmosphere Door"{
Properties{
_MainTex("Texture",2D)="white"{}
_Color("Tint",Color)=(1,1,1,1)
_Mode("Gate",Float)=0
_Grid("Tile",Float)=0
_ID("Surface",Float)=0
_Cut("Cutout",Float)=0
}
SubShader{
Tags{"Queue"="AlphaTest" "RenderType"="TransparentCutout"}
Pass{
Cull Off ZWrite On
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma target 3.5
#pragma multi_compile_instancing
#include "UnityCG.cginc"
sampler2D _MainTex; float4 _Color,_MainTex_ST;float _ID,_Mode,_Grid,_Cut;
float4x4 _Gate[5];float4 _Size[5];
float _S1AtmosphereActive, _S1Background, _S1GridBrightness;
float4 _S1Ambient, _S1FogColor, _S1Fog, _S1Butterfly, _S1ButterflyColor;
float4 _DoorPos[5],_DoorTint[5];
float3 doorLight(float3 w,int index){
 float3 v=w-_DoorPos[index].xyz;
 float r=_DoorPos[index].w;
 float a=saturate(1-dot(v,v)/max(.01,r*r));
 return _DoorTint[index].rgb*(a*a*a);
}
float4 _S1LightShape;
struct InV {float4 pos:POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 w:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
V vert(InV a){
 V o; UNITY_SETUP_INSTANCE_ID(a); UNITY_INITIALIZE_OUTPUT(V,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
 o.pos=UnityObjectToClipPos(a.pos);o.w=mul(unity_ObjectToWorld,a.pos).xyz;o.uv=TRANSFORM_TEX(a.uv,_MainTex);return o;
}
float3 loc(int k,float3 w){return mul(_Gate[k],float4(w,1)).xyz;}
bool thru(int k,float3 eye,float3 w){
 float3 a=loc(k,eye),b=loc(k,w);float4 s=_Size[k];
 float2 h=lerp(a.xy,b.xy,-a.z/max(.00001,b.z-a.z));
 return a.z<0 && b.z>=-.005 && abs(h.x)<s.x && h.y>=0 && h.y<s.y;
}
bool insideGate(int k,float3 eye){
 float3 a=loc(k,eye);float4 s=_Size[k];
 float width=k==4?1.3:s.w;
 float offset=k==4?-.32:0;
 return a.z>=0 && a.z<s.z && abs(a.x-offset)<width && a.y>-.08 && a.y< (k==1?4.5:2.55);
}
float4 frag(V i):SV_Target{
 UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
 float3 eye=_WorldSpaceCameraPos;
 int m=(int)round(_Mode);
 if(m>0 && m<=5){
 int k=m-1;
 bool show=thru(k,eye,i.w)||insideGate(k,eye);
 if(m==4 && insideGate(4,eye))show=thru(4,i.w,eye);
 if(m==5)show=insideGate(4,eye)||((insideGate(3,eye)||thru(3,eye,i.w))&&thru(4,eye,i.w));
 if(m==2||m==4||m==5){
 
 if(insideGate(4,eye)&&m==2)show=false;
 if(insideGate(1,eye)&&insideGate(3,eye)){
 float z2=loc(1,i.w).z-loc(1,eye).z;
 float z4=loc(3,i.w).z-loc(3,eye).z;
 if((m==2)!=(abs(z2)>abs(z4)))show=false;
 }}
 if(!show)discard;
 }
 if((_ID>=46 && _ID<=48)||m==6){
 if(insideGate(3,eye)||insideGate(1,eye)||insideGate(0,eye)||insideGate(2,eye)||thru(0,eye,i.w)||thru(1,eye,i.w)||thru(2,eye,i.w)||thru(3,eye,i.w)||insideGate(4,eye))discard;
 float3 a2=loc(1,eye),b2=loc(1,i.w);
 if(a2.z<0 && b2.z>-.8 && b2.z>a2.z && thru(1,eye,eye+30*(i.w-eye)))discard;
 }
 if(m==7 && !insideGate(4,eye)&& !insideGate(3,eye)&& !thru(3,eye,i.w))discard;
 float4 c=tex2D(_MainTex,i.uv)*_Color;clip(c.a-_Cut);
 if(_ID==54 && min(c.r,min(c.g,c.b))>.245)c.rgb*=.12;
 if(_ID==13||_ID==14){
 float3 p=loc(1,i.w);
 float3 n=normalize(cross(ddx(p),ddy(p)));
 float light=abs(n.y);
 if(_ID==13){
 float rib=.77+.23*step(.4,frac(p.x*90));
 c.rgb=float3(.32,.34,.24)*(.24+.6*light)*rib;
 if(abs(n.z)>.8&&frac((p.y-.022)/.117)>.91)c.rgb=float3(.52,.39,.17);
 }else{
 c.rgb=float3(.33,.36,.27)*(.3+.65*light);
 if(abs(p.x)<.37)c.rgb*=.28;
 if(p.z>9.04)c.rgb*=.05;
 }
 #ifndef UNITY_COLORSPACE_GAMMA
 c.rgb=pow(c.rgb,2.2);
 #endif
 }
 if(_Grid>.5){
 float3 p=loc(4,i.w)*5;
 float3 planeNormal=abs(normalize(cross(ddx(p),ddy(p))+float3(.000001,.000001,.000001)));
 float2 plane=planeNormal.x>planeNormal.y&&planeNormal.x>planeNormal.z?p.zy:(planeNormal.y>planeNormal.z?p.xz:p.xy);
 float2 d=abs(frac(plane+.5)-.5);
 float edge=min(d.x,d.y);
 float aa=max(.002,fwidth(edge));
 c.rgb=lerp(float3(.08,.15,.93),float3(.76,.80,.9),smoothstep(.018-aa,.018+aa,edge));
 }
 if(_S1AtmosphereActive > .5){
  // Portal visibility/discard and authored surface colours above are unchanged.
  // A single unshadowed butterfly light keeps the mobile portal pass inexpensive.
  float3 n=normalize(cross(ddx(i.w),ddy(i.w))+float3(0,.000001,0));
  float3 toLight=_S1Butterfly.xyz-i.w;
  float distanceToLight=length(toLight);
  float falloff=saturate(1-distanceToLight/max(.1,_S1Butterfly.w));
  falloff=pow(falloff,max(1,_S1LightShape.x));
  if(dot(n,eye-i.w)<0)n=-n;
  float wrap=saturate(_S1LightShape.y);
  float diffuse=wrap+(1-wrap)*saturate(dot(n,toLight/max(.001,distanceToLight)));
  bool background=(_ID>=46 && _ID<=48)||m==6;
  float3 illumination=background ? _S1Background.xxx : _S1Ambient.rgb+_S1ButterflyColor.rgb*falloff*diffuse;
  if(!background){
   if(m>=1&&m<=5)illumination+=doorLight(i.w,m-1);
   else { [unroll] for(int j=0;j<5;j++)illumination+=doorLight(i.w,j); }
  }
  if(_Grid>.5)illumination=max(illumination,_S1GridBrightness.xxx);
  c.rgb*=illumination;
  float fog=saturate((length(eye-i.w)-_S1Fog.x)/max(.1,_S1Fog.y))*_S1Fog.z;
  c.rgb=lerp(c.rgb,_S1FogColor.rgb,fog);
 }
 return float4(c.rgb,1);
}
ENDCG
}
}
}
