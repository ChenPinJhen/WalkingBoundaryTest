using UnityEngine;

namespace WalkingExperience.Production
{
    [ExecuteAlways,DefaultExecutionOrder(260)]
    [AddComponentMenu("Walking Experience/Door Sound Anchor")]
    public sealed class DoorSoundAnchor : MonoBehaviour
    {
        [Tooltip("聲音仍跟著這扇門定位，但不受門模型啟用／隱藏影響。")]
        public Transform door;
        public Vector3 localOffset;
        public Vector3 localEulerAngles;
        void OnEnable(){FollowDoor();}
        void LateUpdate(){FollowDoor();}
        public void FollowDoor()
        {
            if(door)transform.SetPositionAndRotation(door.TransformPoint(localOffset),door.rotation*Quaternion.Euler(localEulerAngles));
        }
    }
}
