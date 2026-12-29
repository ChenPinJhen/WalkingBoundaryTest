using UnityEngine;

namespace WalkingExperience.Production
{
    [DefaultExecutionOrder(50)]
    [AddComponentMenu("Walking Experience/Production Thumbstick Move")]
    public sealed class ProductionThumbstickMove : MonoBehaviour
    {
        public enum StickHand { Left, Right, Both }
        [Header("手把蘑菇頭移動")]
        public bool movementEnabled = true;
        public StickHand hand = StickHand.Both;
        [Min(0f), Tooltip("每秒移動幾公尺。")]
        public float speed = .8f;
        [Range(0f,.9f), Tooltip("忽略搖桿中央的小幅偏移。")]
        public float deadZone = .15f;
        [Tooltip("以前方視線的水平朝向移動，不改變頭顯的追蹤姿勢。")]
        public Transform headset;
        public ProductionSceneFlow flow;

        void Update()
        {
            if(!movementEnabled)return;
            MoveSticks(ReadStick(OVRInput.Controller.LTouch),ReadStick(OVRInput.Controller.RTouch),Time.deltaTime);
        }
        static Vector2 ReadStick(OVRInput.Controller controller)
        {
            return OVRInput.IsControllerConnected(controller)
                ? OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick,controller) : Vector2.zero;
        }
        public void MoveSticks(Vector2 left,Vector2 right,float deltaTime)
        {
            // One move per frame. The stronger stick wins, with left as tie breaker.
            bool useRight=hand==StickHand.Right || (hand==StickHand.Both && right.sqrMagnitude>left.sqrMagnitude);
            Move(useRight?right:left,deltaTime);
        }
        public void Move(Vector2 axis,float deltaTime)
        {
            if(!isActiveAndEnabled||!movementEnabled||!Application.isPlaying||!headset||deltaTime<=0f)return;
            if(flow&&(flow.Busy||flow.CurrentIndex<0))return;
            axis=Vector2.ClampMagnitude(axis,1f);
            float magnitude=axis.magnitude;
            if(magnitude<=deadZone)return;
            axis=axis/magnitude*Mathf.Clamp01((magnitude-deadZone)/Mathf.Max(.01f,1f-deadZone));
            Vector3 forward=Vector3.ProjectOnPlane(headset.forward,Vector3.up);
            if(forward.sqrMagnitude<.001f)forward=Vector3.ProjectOnPlane(transform.forward,Vector3.up);
            if(forward.sqrMagnitude<.001f)forward=Vector3.forward;
            forward.Normalize();Vector3 right=Vector3.Cross(Vector3.up,forward);
            transform.position+=(forward*axis.y+right*axis.x)*speed*Mathf.Min(deltaTime,.1f);
        }
    }
}
