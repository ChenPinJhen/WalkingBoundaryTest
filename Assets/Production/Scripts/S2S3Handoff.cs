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
        [Header("頭顯進房後預留身體空間")]
        [Min(.1f),Tooltip("頭顯至少深入門後幾公尺，才開始計算停留時間。")]
        public float minimumEntryDepth=.8f;
        [Min(0f)] public float entryHoldSeconds=.6f;
        [Min(0f),Tooltip("關門中頭顯退回這段距離以內，會重新開門。應小於 Minimum Entry Depth。")]
        public float reopenDistance=.55f;
        public int nextChapterIndex = 1;
        public bool Started { get; private set; }
        public float EntryHoldProgress { get; private set; }
        public float HeadDepth => Head?doorAnchor.InverseTransformPoint(Head.position).z:0f;
        Transform Head=>interaction&&interaction.boundary?interaction.boundary.headset:null;
        ProductionSceneFlow flow;
        void OnEnable(){Started=false;EntryHoldProgress=0f;}
        void Update()
        {
            if(!Application.isPlaying||Started||!interaction||!interaction.InCorridor||!doorGate||!doorGate.IsOpen||!interaction.boundary||!interaction.boundary.headset||!doorAnchor)return;
            if(!flow)flow=Object.FindFirstObjectByType<ProductionSceneFlow>();
            if(!flow||flow.Busy)return;
            Vector3 point=doorAnchor.InverseTransformPoint(interaction.boundary.headset.position);
            if(entryArea.Contains(point)&&point.z>=minimumEntryDepth)
            {
                EntryHoldProgress+=Time.deltaTime;
                if(EntryHoldProgress>=entryHoldSeconds)StartCoroutine(CloseAndHandoff());
            }
            else EntryHoldProgress=0f;
        }
        IEnumerator CloseAndHandoff()
        {
            Started=true;
            doorAnimator.enabled=true;doorAnimator.speed=1f;doorAnimator.Play("Door05_Close",0,0f);doorAnimator.Update(0f);
            yield return null;
            while(doorAnimator&&!doorAnimator.GetCurrentAnimatorStateInfo(0).IsName("Door05_Close"))yield return null;
            while(doorAnimator&&doorAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime<1f)
            {
                if(Head&&HeadDepth<Mathf.Min(reopenDistance,minimumEntryDepth))
                {
                    float openTime=1f-Mathf.Clamp01(doorAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime);
                    doorAnimator.Play("Door05_Open",0,openTime);doorAnimator.Update(0f);
                    Started=false;EntryHoldProgress=0f;yield break;
                }
                yield return null;
            }
            if(doorAnimator)doorAnimator.speed=0f;
            interaction.enabled=false;
            while(flow&&flow.Busy)yield return null;
            if(flow&&!flow.GoToClosedDoorStage(nextChapterIndex,doorAnchor,interaction.butterfly))Started=false;
        }
        S3WhiteRoomEntrance entrance;
        public bool ShowingS3Room => entrance!=null;
        void LateUpdate()
        {
            if(!interaction || !interaction.InCorridor || !doorAnchor)return;
            if(entrance!=null){entrance.Sync();return;}
            if(!flow)flow=Object.FindFirstObjectByType<ProductionSceneFlow>();
            var next=flow?flow.EntranceStage(nextChapterIndex):null;
            if(next)entrance=new S3WhiteRoomEntrance(next,this);
        }
        void OnDisable()
        {
            StopAllCoroutines();
            if(Application.isPlaying)entrance?.Release();
            entrance=null;
        }
        void OnDrawGizmosSelected()
        {
            if(!doorAnchor)return;Gizmos.matrix=doorAnchor.localToWorldMatrix;Gizmos.color=Color.yellow;
            Gizmos.DrawWireCube(entryArea.center,entryArea.size);Gizmos.matrix=Matrix4x4.identity;
        }
    }
}
