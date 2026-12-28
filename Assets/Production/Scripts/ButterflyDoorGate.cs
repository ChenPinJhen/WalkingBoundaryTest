using System;
using UnityEngine;

namespace WalkingExperience.Production
{
    [DefaultExecutionOrder(250)]
    public sealed class ButterflyDoorGate : MonoBehaviour
    {
        public S1S2Interaction interaction;
        public Animator animator;
        public AnimationClip openingClip;
        public Transform approachPoint;
        [Tooltip("對應蝴蝶路點序號，從 0 開始。")]
        public int guideIndex;
        public string openingState;
        [Range(0f, 0.99f)] public float startNormalizedTime;
        [Min(0.02f)] public float arrivalRadius = 0.2f;
        public bool Started { get; private set; }
        public bool IsOpen { get; private set; }
        public event Action Opened;
        void OnEnable()
        {
            Started = IsOpen = false;
            if (animator) animator.enabled = false;
            if (openingClip && animator) openingClip.SampleAnimation(animator.gameObject, 0f);
        }
        void LateUpdate()
        {
            if (!interaction || !interaction.butterfly || !animator || !approachPoint) return;
            if (!Started && interaction.GuideIndex == guideIndex && Vector3.Distance(interaction.butterfly.position, approachPoint.position) <= arrivalRadius)
            {
                Started = true; animator.enabled = true;
                animator.Play(openingState, 0, startNormalizedTime); animator.Update(0f);
            }
            if (Started)
            {
                var state=animator.GetCurrentAnimatorStateInfo(0);
                bool open=state.IsName(openingState)&&state.normalizedTime>=1f;
                bool completed=open&&!IsOpen;IsOpen=open;
                if(completed)Opened?.Invoke();
            }
        }
        void OnDisable() { if (animator) animator.enabled = false; }
        void OnDrawGizmosSelected()
        {
            if (!approachPoint) return;
            Gizmos.color = Color.cyan; Gizmos.DrawWireSphere(approachPoint.position, arrivalRadius);
            Gizmos.DrawLine(transform.position + Vector3.up * 1.3f, approachPoint.position);
        }
    }
}
