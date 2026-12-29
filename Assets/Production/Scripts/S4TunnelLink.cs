using UnityEngine;

namespace WalkingExperience.Production
{
    [RequireComponent(typeof(S3Experience))]
    public sealed class S4TunnelLink : MonoBehaviour
    {
        public const string ScenePath="Assets/Production/Scenes/World_S4.unity";
        public Transform tunnel;
        public Transform exitGuide;
        public Vector3 sill=new(.45f,3.21f,-1.1f);
        public float width=1.25f;
        public bool RoomVisible {get;private set;}
        S3Experience s;
        ProductionSceneFlow flow;
        ProductionStage room;
        Transform model;
        bool inside;
        void Start()
        {
            s=GetComponent<S3Experience>();
            model=s.sequence.transform;
            flow=Object.FindFirstObjectByType<ProductionSceneFlow>();
        }
        void LateUpdate()
        {
            if(!flow||flow.Busy||!model||!s.headset||s.CurrentStep!=S3Experience.Step.TunnelEntered)return;
            int next=flow.CurrentIndex+1;
            if(next>=flow.chapters.Length||flow.chapters[next].scenePath!=ScenePath)return;
            if(!RoomVisible)
            {
                room=flow.EntranceStage(next);
                if(!room)return;
                // Same transform as parenting the intact S4_From_S3 under S3_VR at identity.
                room.transform.SetPositionAndRotation(model.position,model.rotation);
                room.transform.localScale=model.lossyScale;
                foreach(Transform child in model)if(child!=tunnel)child.gameObject.SetActive(false);
                room.content.SetActive(true);
                if(exitGuide)s.tunnelPoint=exitGuide;
                RoomVisible=true;
            }
            Vector3 p=model.InverseTransformPoint(s.headset.position)-sill;
            if(p.z>0)inside=true;
            if(inside && p.z<=0 && Mathf.Abs(p.y)<=width*.5f && p.x>=0 && p.x<2.3f)
            {
                // Keep the original animated tunnel behind the viewer when unloading S3.
                tunnel.SetParent(room.content.transform,true);
                flow.EnterAlignedRoom(next);
                enabled=false;
            }
        }
    }
}
