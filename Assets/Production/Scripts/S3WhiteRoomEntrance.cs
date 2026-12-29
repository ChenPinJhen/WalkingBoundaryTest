using UnityEngine;

namespace WalkingExperience.Production
{
    // While the corridor remains traversable, expose only the entrance of the
    // preloaded S3. Keep its sequence, hall, audio and second guide asleep.
    internal sealed class S3WhiteRoomEntrance
    {
        readonly Transform[] parts;
        readonly Transform model, sourceLeaf, leaf;
        readonly Renderer[] oldRoom, surfaces;
        readonly MaterialPropertyBlock lighting = new();
        readonly S1S2Atmosphere atmosphere;
        readonly Transform guide;
        readonly S3Experience experience;
        readonly ProductionStage playbackHost;
        readonly ButterflyDoorGate gate;
        bool requested;
        readonly Quaternion restRotation;
        readonly Vector3 restPosition;

        public S3WhiteRoomEntrance(ProductionStage stage,S2S3Handoff handoff)
        {
            var s3=stage.GetComponentInChildren<S3Experience>(true);
            experience=s3;
            playbackHost=stage;
            gate=handoff.doorGate;
            model=s3.sequence.transform;
            var door=s3.sequence.door.transform;
            parts=new[]{model.Find("WhiteRoom"),s3.sequence.screen.transform.parent,door};
            sourceLeaf=handoff.doorAnimator.transform.Find("Leaf");
            leaf=door.Find("Leaf");
            restRotation=leaf.localRotation;
            restPosition=leaf.localPosition;
            guide=handoff.interaction.butterfly;
            atmosphere=stage.atmosphere;
            var anchor=handoff.doorAnchor;
            stage.AlignDoor(anchor.position,anchor.rotation);
            oldRoom=anchor.GetComponentsInChildren<Renderer>(true);
            foreach(var r in oldRoom)r.forceRenderingOff=true;
            s3.sequence.door.enabled=false;
            var list=new System.Collections.Generic.List<Renderer>();
            foreach(var part in parts)
            {
                part.SetParent(stage.transform,true);
                list.AddRange(part.GetComponentsInChildren<Renderer>(true));
            }
            surfaces=list.ToArray();
            Sync();
        }
        public void Sync()
        {
            if(!leaf||!sourceLeaf||!atmosphere)return;
            if(!requested && gate && gate.Started && experience.video)
            {
                requested=true;
                experience.sequence.video=experience.video;
                experience.sequence.StartTelevision(playbackHost);
            }
            leaf.SetPositionAndRotation(sourceLeaf.position,sourceLeaf.rotation);
            atmosphere.WhiteRoomLighting(lighting,guide.position);
            foreach(var r in surfaces)r.SetPropertyBlock(lighting);
        }
        public void Release()
        {
            foreach(var r in oldRoom)if(r)r.forceRenderingOff=false;
            if(!model)return;
            foreach(var r in surfaces)if(r)r.SetPropertyBlock(null);
            foreach(var part in parts)if(part)part.SetParent(model,true);
            if(leaf)leaf.SetLocalPositionAndRotation(restPosition,restRotation);
        }
    }
}
