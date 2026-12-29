using UnityEngine;
using UnityEngine.Rendering;
using WalkingExperience.Production;
public static class VerifyGridFade
{
    public static string Run(){
        var b=Object.FindFirstObjectByType<S1S2Interaction>().boundary;
        var m=b.gridMaterial;
        var mesh=new Mesh();
        var rt=RenderTexture.GetTemporary(256,256,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
        var prev=RenderTexture.active;
        var tex=new Texture2D(256,256,TextureFormat.RGBA32,false,true);
        try{
            mesh.vertices=new[]{new Vector3(-1,-1,-1),new Vector3(1,-1,-1),new Vector3(1,1,-1),new Vector3(-1,1,-1)};
            mesh.triangles=new[]{0,1,2,2,3,0};
            using(var cmd=new CommandBuffer()){
                cmd.SetRenderTarget(rt);cmd.ClearRenderTarget(true,true,Color.black);
                cmd.SetViewProjectionMatrices(Matrix4x4.identity,Matrix4x4.Ortho(-1,1,-1,1,.01f,2));
                var mask=new MaterialPropertyBlock();
                mask.SetVector("_GridCenter",new Vector4(0,0,-1,0));
                mask.SetVector("_GridFade",new Vector4(b.revealRadius-b.featherWidth,b.revealRadius,0,0));
                cmd.DrawMesh(mesh,Matrix4x4.identity,m,0,0,mask);
                Graphics.ExecuteCommandBuffer(cmd);
            }
            RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,256,256),0,0);
            float a=tex.GetPixel(128,128).r,mid=tex.GetPixel(224,128).r,edge=tex.GetPixel(251,128).r;
            return $"center {a}, mid {mid}, outside {edge}, PASS={a>mid && mid>edge && edge==0}";
        }finally{
            RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);Object.DestroyImmediate(mesh);
        }
    }
}
