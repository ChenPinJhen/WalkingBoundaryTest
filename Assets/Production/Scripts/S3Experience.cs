using System;
using UnityEngine;
using UnityEngine.Video;

namespace WalkingExperience.Production
{
    [DefaultExecutionOrder(200)]
    public sealed class S3Experience : MonoBehaviour
    {
        public enum Step { WhiteRoomWaiting, EnterPinkHall, GuideDoor06, GuideDoor07, ApproachWall, ButterflyUpWall, RotatingRoom, WallWalking, TunnelEntered }
        [Header("白房關門後等待")]
        [Min(0f)] public float whiteRoomWaitSeconds = 8f;
        public VideoClip video;
        public S3Sequence sequence;
        public AnimationClip doorCloseClip;
        [Header("蝴蝶路點（Scene 可拖曳）")]
        public Transform butterfly;
        public Transform whiteRoomPoint, hallEntryPoint, door06Point, door07Point, wallApproachPoint, wallRisePoint, crawlPoint, tunnelPoint;
        [Min(.05f)] public float flightSpeed = .65f;
        [Min(.3f)] public float maximumLead = 1.5f;
        public float hoverAmplitude = .035f;
        [Header("90 度走牆")]
        public Transform worldRoot;
        public float floorHeight = .055f;
        public float climbWallX = .35f;
        [Min(.1f)] public float wallApproachDistance = .65f;
        [Min(.2f)] public float rotationWalkDistance = .9f;
        [Min(.005f)] public float movementDeadZone = .02f;
        [Tooltip("走廊原寬 1.4m，轉牆後會成為淨高；將虛擬地面略抬高，保留頭部空間，不改頭顯追蹤。")]
        [Min(0f)] public float minimumFloorLift = .25f;
        [Min(.1f)] public float rotatedRoomHeight = 1.4f;
        [Min(0f)] public float headClearance = .12f;
        [Header("蹲下鑽洞")]
        [Min(.3f)] public float crouchHeadHeight = 1.2f;
        [Range(.02f,.25f)] public float openingMargin = .03f;
        [Header("網格與音效")]
        public S3GridPlane door06Grid, door07Grid, climbWallGrid, oppositeWallGrid, originalFloorGrid, ceilingGrid;
        public AudioSource butterflySource, boundarySource;
        [Header("場景參照")]
        public Transform headset;
        public Animator door06Animator, door07Animator, clocksAnimator, tunnelAnimator;
        public GameObject clocksGroup;
        public Step CurrentStep { get; private set; }
        public bool Door06Visited { get; private set; }
        public bool Door07Visited { get; private set; }
        public float RotationProgress { get; private set; }
        public bool IsButterflyTravelling { get; private set; }
        public bool IsCrouching => headset && HeadHeight(headset.position) <= CrawlLimit;
        public float CurrentFloorLift { get; private set; }
        public event Action TunnelEntered;
        [NonSerialized] public float previewProgress;
        S3GridPlane[] grids;
        Vector3 flight, rollStartFoot, previousHead;
        float radius, observedStandingHeight, butterflyVolume;
        bool sampled, flightReady, openingObserved;
        bool butterflyStarted, butterflyPaused;

        void OnEnable()
        {
            ResetPose();
            if(!Application.isPlaying)return;
            grids=new[]{door06Grid,door07Grid,climbWallGrid,oppositeWallGrid,originalFloorGrid,ceilingGrid};
            foreach(var g in grids)if(g){g.headset=headset;g.Revealed+=GridRevealed;g.SetAvailable(false);}
            Door06Visited=Door07Visited=sampled=flightReady=openingObserved=false;
            RotationProgress=0f;observedStandingHeight=1.6f;
            if(clocksGroup)clocksGroup.SetActive(true);
            SetAnimator(door06Animator,false);SetAnimator(door07Animator,false);SetAnimator(clocksAnimator,false);SetAnimator(tunnelAnimator,false);
            if(butterflySource){butterflyVolume=butterflySource.volume;butterflySource.Stop();butterflySource.volume=0f;}
            butterflyStarted=butterflyPaused=false;
            CurrentStep=Step.WhiteRoomWaiting;
            if(Application.isPlaying&&sequence)
            {
                sequence.playOnStart=false;
                if(sequence.door){sequence.door.enabled=false;if(doorCloseClip)doorCloseClip.SampleAnimation(sequence.door.gameObject,doorCloseClip.length);}
                sequence.previewSeconds=whiteRoomWaitSeconds;sequence.video=video;sequence.BeginFromClosed();
            }
        }
        void OnDisable()
        {
            if(!Application.isPlaying)return;
            if(grids!=null)foreach(var g in grids)if(g)g.Revealed-=GridRevealed;
            if(butterflySource){butterflySource.Stop();butterflySource.volume=butterflyVolume;}
            if(boundarySource)boundarySource.Stop();IsButterflyTravelling=false;
        }
        static void SetAnimator(Animator animator,bool enabled,string state=null)
        {
            if(!animator)return;animator.enabled=enabled;
            if(enabled&&state!=null){animator.speed=1;animator.Play(state,0,0f);animator.Update(0f);}
        }
        public void AdoptButterflyPose(Vector3 worldPosition,Quaternion worldRotation)
        {
            if(!butterfly||!worldRoot)return;
            butterfly.SetPositionAndRotation(worldPosition,worldRotation);flight=worldRoot.InverseTransformPoint(worldPosition);flightReady=true;
        }
        public float HeadHeight(Vector3 point)=>transform.InverseTransformPoint(point).y-floorHeight;
        // The rolled room is raised to leave standing headroom. Measure crouch
        // from that floor, with a cap below the tracked standing height.
        public bool InEntryZone(Vector3 p)
        {
            float depth=-ceilingGrid.SignedDistance(p);
            return depth>=0 && depth<=.45f;
        }
        public float CrawlLimit => Mathf.Min(crouchHeadHeight+CurrentFloorLift,observedStandingHeight-.18f);
        public bool InCrawlAperture(Vector3 point)=>CurrentStep>=Step.WallWalking&&ceilingGrid&&ceilingGrid.InsideOpening(point,openingMargin);
        public bool CanUseCrawlOpening(Vector3 point)=>InCrawlAperture(point)&&HeadHeight(point)<=CrawlLimit;
        public string CrawlStatus=>CurrentStep==Step.TunnelEntered?"已鑽出洞口":CurrentStep!=Step.WallWalking?"尚未到 90° 走牆階段":!headset?"尚未取得頭顯":!InCrawlAperture(headset.position)?"頭部未對準洞口有效範圍":!IsCrouching?$"需再蹲低：{HeadHeight(headset.position):F2}m > {CrawlLimit:F2}m":"已對準且夠低，可向洞口前進";
        bool InHall(Vector3 p)=>p.x>.3f&&p.x<1.75f&&p.z>-2.55f&&p.z<3.15f;
        void Update()
        {
            if(!Application.isPlaying||!headset||!worldRoot)return;
            foreach(var g in grids)if(g)g.headset=headset;
            if(CurrentStep<Step.RotatingRoom)observedStandingHeight=Mathf.Max(observedStandingHeight,HeadHeight(headset.position));
            Vector3 localHead=worldRoot.InverseTransformPoint(headset.position);
            if(CurrentStep==Step.WhiteRoomWaiting&&sequence&&sequence.door&&sequence.door.enabled)
            {
                var state=sequence.door.GetCurrentAnimatorStateInfo(0);
                if(state.IsName("Door05_Open")){openingObserved=true;if(state.normalizedTime>=1f)SetStep(Step.EnterPinkHall);}
            }
            else if(CurrentStep==Step.EnterPinkHall&&localHead.x<1.64f&&InHall(localHead))
            {
                if(sequence)sequence.CloseDoor();SetStep(Step.GuideDoor06);
            }
            else if(CurrentStep==Step.ApproachWall&&NearButterfly(wallApproachPoint,.16f))SetStep(Step.ButterflyUpWall);
            else if(CurrentStep==Step.ButterflyUpWall&&NearButterfly(wallRisePoint,.2f)&&localHead.x<=climbWallX+wallApproachDistance+.02f&&Mathf.Abs(localHead.z-worldRoot.InverseTransformPoint(wallApproachPoint.position).z)<.5f)
                BeginRotation();
            else if(CurrentStep==Step.RotatingRoom)
            {
                Vector3 h=transform.InverseTransformPoint(headset.position);
                float distance=rollStartFoot.x-h.x;
                float progress=Mathf.Clamp01((distance-movementDeadZone)/Mathf.Max(.1f,rotationWalkDistance));
                RotationProgress=Mathf.Max(RotationProgress,progress);ApplyRollPose(RotationProgress,rollStartFoot,radius,CurrentFloorLift);
                if(RotationProgress>=.9999f){SetStep(Step.WallWalking);sampled=false;}
            }
            if(CurrentStep==Step.WallWalking&&ceilingGrid)
            {
                if(sampled&&Vector3.Distance(previousHead,headset.position)<.75f)
                {
                    float before=ceilingGrid.SignedDistance(previousHead),after=ceilingGrid.SignedDistance(headset.position);
                    if(before>0&&after<=0)
                    {
                        Vector3 crossing=Vector3.Lerp(previousHead,headset.position,before/(before-after));
                        if(CanUseCrawlOpening(crossing))
                        {SetStep(Step.TunnelEntered);TunnelEntered?.Invoke();}
                    }
                }
                // Recover if the wearer leans through first and crouches a few frames later.
                if(CurrentStep==Step.WallWalking && InEntryZone(headset.position) && CanUseCrawlOpening(headset.position))
                {SetStep(Step.TunnelEntered);TunnelEntered?.Invoke();}
                previousHead=headset.position;sampled=true;
            }
            UpdateButterfly();
            if(clocksAnimator&&clocksAnimator.enabled)
            {
                var info=clocksAnimator.GetCurrentAnimatorStateInfo(0);
                if(info.IsName("Clocks_Build")&&info.normalizedTime>=1f)clocksAnimator.Play("Clocks_Rush",0,0f);
            }
        }
        bool NearButterfly(Transform point,float distance)=>point&&butterfly&&Vector3.Distance(point.position,butterfly.position)<=distance;
        void GridRevealed(S3GridPlane grid)
        {
            if(boundarySource&&boundarySource.isActiveAndEnabled&&boundarySource.clip)boundarySource.PlayOneShot(boundarySource.clip);
            if(CurrentStep!=Step.GuideDoor06&&CurrentStep!=Step.GuideDoor07)return;
            if(grid==door06Grid)Door06Visited=true;if(grid==door07Grid)Door07Visited=true;
            if(Door06Visited&&Door07Visited)SetStep(Step.ApproachWall);
            else if(Door06Visited)SetStep(Step.GuideDoor07);
        }
        public void SetStep(Step step)
        {
            CurrentStep=step;
            bool hall=step>=Step.GuideDoor06&&step<Step.TunnelEntered;
            if(grids!=null)foreach(var g in grids)if(g)g.SetAvailable(hall);
            if(climbWallGrid&&step>=Step.ApproachWall)climbWallGrid.SetAvailable(false);
            if(step==Step.GuideDoor06)
            {
                SetAnimator(door06Animator,true,"Door06_Handle");SetAnimator(door07Animator,true,"Door07_Blink");SetAnimator(clocksAnimator,true,"Clocks_Build");
            }
            if(step==Step.WallWalking)SetAnimator(tunnelAnimator,true,"Tunnel08_Breathe");
            if(step==Step.TunnelEntered&&clocksGroup)clocksGroup.SetActive(false);
        }
        public void BeginRotation()
        {
            if(!headset)return;
            rollStartFoot=transform.InverseTransformPoint(headset.position);rollStartFoot.y=floorHeight;
            radius=Mathf.Max(.1f,rollStartFoot.x-climbWallX);
            CurrentFloorLift=Mathf.Max(minimumFloorLift,observedStandingHeight+headClearance-rotatedRoomHeight);
            RotationProgress=0;SetStep(Step.RotatingRoom);
        }
        public Pose RollPose(float progress,Vector3 startFoot,float turnRadius,float floorLift)
        {
            float t=Mathf.Clamp01(progress),angle=t*Mathf.PI*.5f;
            var rotation=Quaternion.AngleAxis(t*90f,Vector3.forward);
            var contact=new Vector3(climbWallX+turnRadius*(1f-Mathf.Sin(angle)),floorHeight+turnRadius*(1f-Mathf.Cos(angle)),startFoot.z);
            var actual=startFoot+Vector3.left*(rotationWalkDistance*t)+Vector3.up*(floorLift*Mathf.SmoothStep(0,1,t));
            return new Pose(actual-rotation*contact,rotation);
        }
        void ApplyRollPose(float progress,Vector3 start,float turnRadius,float lift)
        {var pose=RollPose(progress,start,turnRadius,lift);worldRoot.localPosition=pose.position;worldRoot.localRotation=pose.rotation;}
        public void PreviewRotation(float progress)
        {
            if(!worldRoot||Application.isPlaying)return;previewProgress=progress;
            float z=wallApproachPoint?worldRoot.InverseTransformPoint(wallApproachPoint.position).z:.7f;
            ApplyRollPose(progress,new Vector3(climbWallX+wallApproachDistance,floorHeight,z),wallApproachDistance,Mathf.Max(minimumFloorLift,1.6f+headClearance-rotatedRoomHeight));
        }
        public void ResetPose(){if(worldRoot){worldRoot.localPosition=Vector3.zero;worldRoot.localRotation=Quaternion.identity;}previewProgress=0f;}
        public void PreviewWallWalkingInPlay()
        {
            if(!Application.isPlaying||!headset)return;
            rollStartFoot=transform.InverseTransformPoint(headset.position)+Vector3.right*rotationWalkDistance;rollStartFoot.y=floorHeight;
            radius=wallApproachDistance;CurrentFloorLift=Mathf.Max(minimumFloorLift,observedStandingHeight+headClearance-rotatedRoomHeight);
            ApplyRollPose(1,rollStartFoot,radius,CurrentFloorLift);RotationProgress=1;sampled=false;SetStep(Step.WallWalking);
        }
        Transform CurrentTarget()
        {
            return CurrentStep switch
            {
                Step.WhiteRoomWaiting=>whiteRoomPoint,Step.EnterPinkHall=>hallEntryPoint,
                Step.GuideDoor06=>Door06Visited?door07Point:door06Point,Step.GuideDoor07=>door07Point,
                Step.ApproachWall=>wallApproachPoint,Step.ButterflyUpWall=>wallRisePoint,
                Step.WallWalking=>crawlPoint,Step.TunnelEntered=>tunnelPoint,_=>wallRisePoint
            };
        }
        void UpdateButterfly()
        {
            IsButterflyTravelling=false;if(!butterfly)return;
            var point=CurrentTarget();if(!point)return;
            if(!flightReady){flight=worldRoot.InverseTransformPoint(butterfly.position);flightReady=true;}
            Vector3 target=worldRoot.InverseTransformPoint(point.position);
            if(CurrentStep==Step.RotatingRoom&&crawlPoint)target=Vector3.Lerp(target,worldRoot.InverseTransformPoint(crawlPoint.position),RotationProgress);
            var old=flight;
            Vector3 world=worldRoot.TransformPoint(flight),destination=worldRoot.TransformPoint(target);
            float Distance(Vector3 a,Vector3 b){a.y=b.y=0;return Vector3.Distance(a,b);}
            if(Distance(world,headset.position)<=maximumLead||Distance(destination,headset.position)<Distance(world,headset.position))
                flight=Vector3.MoveTowards(flight,target,flightSpeed*Time.deltaTime);
            IsButterflyTravelling=(flight-old).sqrMagnitude>.00000001f;
            butterfly.position=worldRoot.TransformPoint(flight)+Vector3.up*(Mathf.Sin(Time.time*6.9f)*hoverAmplitude);
            Vector3 heading=Vector3.ProjectOnPlane(destination-butterfly.position,Vector3.up);
            if(heading.sqrMagnitude>.0001f)butterfly.rotation=Quaternion.LookRotation(heading,Vector3.up);
        }
        void LateUpdate()
        {
            if(!Application.isPlaying||!butterflySource)return;
            bool move=IsButterflyTravelling;
            if(move&&!butterflySource.isPlaying){if(butterflyStarted&&butterflyPaused)butterflySource.UnPause();else{butterflySource.Play();butterflyStarted=true;}butterflyPaused=false;}
            butterflySource.volume=Mathf.MoveTowards(butterflySource.volume,move?butterflyVolume:0,Time.unscaledDeltaTime*butterflyVolume/.08f);
            if(!move&&butterflyStarted&&!butterflyPaused&&butterflySource.volume<=.0001f){butterflySource.Pause();butterflyPaused=true;}
        }
    }
}
