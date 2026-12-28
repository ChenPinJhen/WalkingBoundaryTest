float4 _DoorLightPos[20],_DoorLightTint[20],_DoorGroups[5],_DoorLeaks[5];
int _DoorLightCount;
float3 doorLights(float3 w,int group){
 int first=0,last=_DoorLightCount;
 if(group>=0){
  float2 bounds=_DoorGroups[clamp(group,0,4)].xy;
  first=(int)bounds.x; last=(int)bounds.y;
 }
 float3 lightSum=0;
 [loop] for(int j=first;j<last;j++){
  float3 v=w-_DoorLightPos[j].xyz;
  float r=_DoorLightPos[j].w;
  float a=saturate(1-dot(v,v)/max(.01,r*r));
  lightSum+=_DoorLightTint[j].rgb*pow(a,_DoorLightTint[j].a);
 }
 return lightSum;
}
