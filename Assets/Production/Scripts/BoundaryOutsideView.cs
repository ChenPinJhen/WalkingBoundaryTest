using System.Collections.Generic;
using UnityEngine;

namespace WalkingExperience.Production
{
    [DefaultExecutionOrder(1000)]
    public sealed class BoundaryOutsideView : MonoBehaviour
    {
        public ProductionSceneFlow flow;
        public bool solidColorOutside = true;
        public Color outsideColor = Color.blue;
        [Min(0f)] public float crossingTolerance = .005f;
        public Bounds whiteRoomBounds = new(new Vector3(2.9f,1.255f,-1.2f),new Vector3(2.2f,2.4f,2.6f));
        public bool Outside { get; private set; }
        struct CameraView { public Camera camera;public int mask;public CameraClearFlags flags;public Color color; }
        readonly List<CameraView> cameras=new();
        ProductionStage cachedStage;
        S3Experience s3;
        EditableBoundary boundary;
        S3Experience planeOwner;
        S3GridPlane[] planes;
        void OnEnable()
        {
            cameras.Clear();
            if(!flow)flow=GetComponent<ProductionSceneFlow>();
            if(!flow||!flow.headset)return;
            var rig=flow.headset.GetComponentInParent<OVRCameraRig>();
            var root=rig?rig.transform:flow.headset;
            foreach(var camera in root.GetComponentsInChildren<Camera>(true))
                cameras.Add(new CameraView{camera=camera,mask=camera.cullingMask,flags=camera.clearFlags,color=camera.backgroundColor});
        }
        void LateUpdate()
        {
            if(!Application.isPlaying||!flow)return;
            var stage=flow.ActiveStage;
            if(stage!=cachedStage)
            {cachedStage=stage;s3=stage?stage.GetComponentInChildren<S3Experience>(true):null;boundary=stage?stage.GetComponentInChildren<EditableBoundary>(true):null;}
            Transform head=s3?s3.headset:boundary?boundary.headset:flow.headset;
            bool outside=solidColorOutside&&!flow.Busy&&head&&WouldBeOutside(stage,head.position);
            SetOutside(outside);
        }
        public bool WouldBeOutside(ProductionStage stage,Vector3 position)
        {
            if(!stage)return false;
            var experience=stage==cachedStage?s3:stage.GetComponentInChildren<S3Experience>(true);
            if(experience)
            {
                if(planeOwner!=experience){planeOwner=experience;planes=new[]{experience.door06Grid,experience.door07Grid,experience.climbWallGrid,experience.oppositeWallGrid,experience.originalFloorGrid,experience.ceilingGrid};}
                var step=experience.CurrentStep;
                if(step==S3Experience.Step.TunnelEntered)return false;
                Vector3 local=experience.worldRoot.InverseTransformPoint(position);
                bool white=whiteRoomBounds.Contains(local);
                if(step==S3Experience.Step.WhiteRoomWaiting)return !white;
                bool hall=true;
                foreach(var plane in planes)
                {
                    if(!plane||plane.SignedDistance(position)>=-crossingTolerance)continue;
                    bool opening=plane==experience.ceilingGrid&&step>=S3Experience.Step.WallWalking&&experience.HeadHeight(position)<=experience.crouchHeadHeight&&plane.InsideOpening(position,experience.openingMargin);
                    if(!opening){hall=false;break;}
                }
                return step==S3Experience.Step.EnterPinkHall?!(white||hall):!hall;
            }
            var b=stage==cachedStage?boundary:stage.GetComponentInChildren<EditableBoundary>(true);
            if(!b)return false;
            Vector3 p=b.transform.InverseTransformPoint(position);float nearest=float.PositiveInfinity,signed=0,minY=float.PositiveInfinity,maxY=float.NegativeInfinity;
            foreach(var wall in b.walls)
            {
                if(!wall.active)continue;
                Vector3 from=p-b.Origin(wall,b.CompletedSteps);float x=Vector3.Dot(from,wall.Along),n=Vector3.Dot(from,wall.Inward);
                minY=Mathf.Min(minY,wall.a.y);maxY=Mathf.Max(maxY,wall.a.y+wall.height);
                if(b.IsOpening(wall,x,from.y))continue;
                float dx=x-Mathf.Clamp(x,0,wall.Length),dy=from.y-Mathf.Clamp(from.y,0,wall.height);
                float distance=dx*dx+dy*dy+n*n;
                if(distance<nearest){nearest=distance;signed=n;}
            }
            return signed<-crossingTolerance||p.y<minY-crossingTolerance||p.y>maxY+crossingTolerance;
        }
        void SetOutside(bool value)
        {
            foreach(var view in cameras)
            {
                if(!view.camera)continue;
                if(value){view.camera.cullingMask=0;view.camera.clearFlags=CameraClearFlags.SolidColor;view.camera.backgroundColor=outsideColor;}
                else if(Outside){view.camera.cullingMask=view.mask;view.camera.clearFlags=view.flags;view.camera.backgroundColor=view.color;}
            }
            Outside=value;
        }
        void OnDisable(){SetOutside(false);cameras.Clear();}
    }
}
