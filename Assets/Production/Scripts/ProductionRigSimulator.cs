using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
using UnityEngine.XR;
#endif

namespace WalkingExperience.Production
{
    public sealed class ProductionRigSimulator : MonoBehaviour
    {
        public float speed = 1.2f;
#if UNITY_EDITOR
        Transform trackingSpace;
        Vector3 originalTrackingPosition;
        void Awake() { var rig = GetComponentInChildren<OVRCameraRig>(); if (rig) { trackingSpace = rig.trackingSpace; originalTrackingPosition = trackingSpace.localPosition; } }
        void LateUpdate() { if (trackingSpace) trackingSpace.localPosition = XRSettings.isDeviceActive ? originalTrackingPosition : originalTrackingPosition + Vector3.up * 1.6f; }
        void OnDisable() { if (trackingSpace) trackingSpace.localPosition = originalTrackingPosition; }
        void Update()
        {
            if (XRSettings.isDeviceActive || Keyboard.current == null) return;
            var k = Keyboard.current;
            Vector3 move = new((k.rightArrowKey.isPressed ? 1 : 0) - (k.leftArrowKey.isPressed ? 1 : 0), 0f,
                (k.upArrowKey.isPressed ? 1 : 0) - (k.downArrowKey.isPressed ? 1 : 0));
            transform.position += transform.rotation * Vector3.ClampMagnitude(move, 1f) * speed * Time.deltaTime;
            float turn = (k.eKey.isPressed ? 1 : 0) - (k.qKey.isPressed ? 1 : 0);
            transform.Rotate(Vector3.up, turn * 60f * Time.deltaTime, Space.World);
        }
#endif
    }
}
