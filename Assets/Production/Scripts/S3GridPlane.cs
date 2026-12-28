using System;
using System.Collections.Generic;
using UnityEngine;

namespace WalkingExperience.Production
{
    [DisallowMultipleComponent]
    public sealed class S3GridPlane : MonoBehaviour
    {
        public Vector2 size = new(1.4f, 2f);
        public bool hasOpening;
        public Vector2 openingCenter;
        public Vector2 openingSize = new(1f, 1.2f);
        [Min(.01f)] public float revealDistance = .3f;
        [Min(.05f)] public float spacing = .2f;
        [Range(.001f,.03f)] public float lineWidth = .008f;
        public Material gridMaterial;
        public Transform headset;
        public bool available = true;
        public bool Visible { get; private set; }
        public event Action<S3GridPlane> Revealed;
        GameObject visual;
        Mesh mesh;
        bool dirty = true;
        public Rect Area => new(-size.x*.5f,-size.y*.5f,size.x,size.y);
        public Rect Hole => Rect.MinMaxRect(Mathf.Max(-size.x*.5f,openingCenter.x-openingSize.x*.5f),Mathf.Max(-size.y*.5f,openingCenter.y-openingSize.y*.5f),Mathf.Min(size.x*.5f,openingCenter.x+openingSize.x*.5f),Mathf.Min(size.y*.5f,openingCenter.y+openingSize.y*.5f));
        static float RectDistance(Vector3 p,Rect r)
        {
            if(r.width<=.0001f||r.height<=.0001f)return float.PositiveInfinity;
            float x=p.x-Mathf.Clamp(p.x,r.xMin,r.xMax),y=p.y-Mathf.Clamp(p.y,r.yMin,r.yMax);
            return Mathf.Sqrt(x*x+y*y+p.z*p.z);
        }
        public float DistanceToSolid(Vector3 world)
        {
            Vector3 p=transform.InverseTransformPoint(world);Rect a=Area,h=Hole;
            if(!hasOpening||h.width<=0||h.height<=0)return RectDistance(p,a);
            return Mathf.Min(RectDistance(p,Rect.MinMaxRect(a.xMin,a.yMin,h.xMin,a.yMax)),
                RectDistance(p,Rect.MinMaxRect(h.xMax,a.yMin,a.xMax,a.yMax)),
                RectDistance(p,Rect.MinMaxRect(h.xMin,a.yMin,h.xMax,h.yMin)),
                RectDistance(p,Rect.MinMaxRect(h.xMin,h.yMax,h.xMax,a.yMax)));
        }
        public bool InsideOpening(Vector3 world,float margin=0f)
        {
            if(!hasOpening)return false;var p=transform.InverseTransformPoint(world);var h=Hole;
            return p.x>=h.xMin+margin&&p.x<=h.xMax-margin&&p.y>=h.yMin+margin&&p.y<=h.yMax-margin;
        }
        public float SignedDistance(Vector3 world)=>transform.InverseTransformPoint(world).z;
        public void SetAvailable(bool value)
        {
            available=value;if(!value){Visible=false;if(visual)visual.SetActive(false);}
        }
        public void Invalidate(){dirty=true;}
        void OnEnable(){Visible=false;dirty=true;}
        void OnDisable(){Visible=false;if(visual)visual.SetActive(false);}
        void OnValidate(){size.x=Mathf.Max(.1f,size.x);size.y=Mathf.Max(.1f,size.y);openingSize.x=Mathf.Max(.1f,openingSize.x);openingSize.y=Mathf.Max(.1f,openingSize.y);dirty=true;}
        void LateUpdate()
        {
            if(!Application.isPlaying)return;
            if(dirty||!visual)Build();
            bool show=available&&headset&&DistanceToSolid(headset.position)<=revealDistance;
            bool entered=show&&!Visible;Visible=show;visual.SetActive(show);
            if(entered)Revealed?.Invoke(this);
        }
        void Build()
        {
            if(!visual)
            {
                visual=new GameObject("網格面_"+name){hideFlags=HideFlags.DontSave};visual.transform.SetParent(transform,false);
                visual.AddComponent<MeshFilter>();visual.AddComponent<MeshRenderer>();
            }
            if(mesh)Destroy(mesh);
            mesh=new Mesh{name="S3 editable grid",hideFlags=HideFlags.DontSave};
            var vertices=new List<Vector3>();var triangles=new List<int>();var area=Area;var hole=Hole;
            void Segment(Vector2 a,Vector2 b)
            {
                if((a-b).sqrMagnitude<.0000001f)return;
                Vector2 n=new Vector2(-(b-a).y,(b-a).x).normalized*lineWidth*.5f;int i=vertices.Count;
                vertices.Add(a-n);vertices.Add(a+n);vertices.Add(b+n);vertices.Add(b-n);
                triangles.Add(i);triangles.Add(i+1);triangles.Add(i+2);triangles.Add(i);triangles.Add(i+2);triangles.Add(i+3);
            }
            void Line(bool vertical,float fixedValue)
            {
                float lo=vertical?area.yMin:area.xMin,hi=vertical?area.yMax:area.xMax;
                bool cut=hasOpening&&(vertical?fixedValue>hole.xMin+.0001f&&fixedValue<hole.xMax-.0001f:fixedValue>hole.yMin+.0001f&&fixedValue<hole.yMax-.0001f);
                void Add(float l,float h){if(vertical)Segment(new(fixedValue,l),new(fixedValue,h));else Segment(new(l,fixedValue),new(h,fixedValue));}
                if(cut){Add(lo,vertical?hole.yMin:hole.xMin);Add(vertical?hole.yMax:hole.xMax,hi);}else Add(lo,hi);
            }
            int nx=Mathf.Clamp(Mathf.CeilToInt(size.x/spacing),1,200),ny=Mathf.Clamp(Mathf.CeilToInt(size.y/spacing),1,200);
            for(int i=0;i<=nx;i++)Line(true,Mathf.Lerp(area.xMin,area.xMax,(float)i/nx));
            for(int i=0;i<=ny;i++)Line(false,Mathf.Lerp(area.yMin,area.yMax,(float)i/ny));
            if(hasOpening){Line(true,hole.xMin);Line(true,hole.xMax);Line(false,hole.yMin);Line(false,hole.yMax);}
            mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();
            visual.GetComponent<MeshFilter>().sharedMesh=mesh;visual.GetComponent<MeshRenderer>().sharedMaterial=gridMaterial;dirty=false;
        }
        void OnDestroy()
        {
            if(Application.isPlaying){if(mesh)Destroy(mesh);if(visual)Destroy(visual);}
            else{if(mesh)DestroyImmediate(mesh);if(visual)DestroyImmediate(visual);}
        }
        void OnDrawGizmosSelected()
        {
            Gizmos.matrix=transform.localToWorldMatrix;Gizmos.color=available?Color.cyan:Color.gray;
            Gizmos.DrawWireCube(Vector3.zero,new Vector3(size.x,size.y,.005f));
            if(hasOpening){Gizmos.color=Color.green;Gizmos.DrawWireCube(openingCenter,new Vector3(openingSize.x,openingSize.y,.012f));}
            Gizmos.matrix=Matrix4x4.identity;
        }
    }
}
