using System.Collections;
using UnityEngine;

namespace WalkingExperience.Production
{
    public sealed class S2S3Handoff : MonoBehaviour
    {
        public S1S2Interaction interaction;
        public ButterflyDoorGate doorGate;
        public Animator doorAnimator;
        public Transform doorAnchor;
        [Tooltip("以 5 號門為座標：Z 正方向為白房內部。")]
        public Bounds entryArea = new(new Vector3(-.32f,1.25f,1.25f),new Vector3(2.5f,2.5f,1.8f));
        public int nextChapterIndex = 1;
        public bool Started { get; private set; }
        ProductionSceneFlow flow;
        void OnEnable(){Started=false;}
        void Update()
        {
            if(!Application.isPlaying||Started||!interaction||!interaction.InCorridor||!doorGate||!doorGate.IsOpen||!interaction.boundary||!interaction.boundary.headset||!doorAnchor)return;
            if(!flow)flow=Object.FindFirstObjectByType<ProductionSceneFlow>();
            if(!flow||flow.Busy)return;
            Vector3 point=doorAnchor.InverseTransformPoint(interaction.boundary.headset.position);
            if(entryArea.Contains(point))StartCoroutine(CloseAndHandoff());
        }
        IEnumerator CloseAndHandoff()
        {
            Started=true;
            interaction.enabled=false;
            doorAnimator.enabled=true;doorAnimator.speed=1f;doorAnimator.Play("Door05_Close",0,0f);doorAnimator.Update(0f);
            yield return null;
            while(doorAnimator&&!doorAnimator.GetCurrentAnimatorStateInfo(0).IsName("Door05_Close"))yield return null;
            while(doorAnimator&&doorAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime<1f)yield return null;
            if(doorAnimator)doorAnimator.speed=0f;
            while(flow&&flow.Busy)yield return null;
            if(flow&&!flow.GoToClosedDoorStage(nextChapterIndex,doorAnchor,interaction.butterfly))Started=false;
        }
        void OnDisable(){StopAllCoroutines();}
        void OnDrawGizmosSelected()
        {
            if(!doorAnchor)return;Gizmos.matrix=doorAnchor.localToWorldMatrix;Gizmos.color=Color.yellow;
            Gizmos.DrawWireCube(entryArea.center,entryArea.size);Gizmos.matrix=Matrix4x4.identity;
        }
    }
}
