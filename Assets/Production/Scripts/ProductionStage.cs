using UnityEngine;

namespace WalkingExperience.Production
{
    public sealed class ProductionStage : MonoBehaviour
    {
        public GameObject content;
        public Transform entry;
        public Material skybox;
        public Color ambient = new(0.5f, 0.5f, 0.5f);
        public S1S2Atmosphere atmosphere;
        EditableBoundary[] boundaries;
        ProductionSceneFlow flow;
        void Awake() { if (Application.isPlaying) Hide(); }
        public void Prepare(ProductionSceneFlow owner)
        {
            flow = owner;
            boundaries = GetComponentsInChildren<EditableBoundary>(true);
            foreach (var b in boundaries)
            { b.headset = owner.headset; b.Warmup(); b.DoorCrossed -= Next; b.DoorCrossed += Next; }
        }
        void Next(string id)
        {
            foreach (var boundary in boundaries) foreach (var wall in boundary.walls) foreach (var door in wall.openings)
                if (door.id == id && door.nextScene) { if (flow) flow.NextScene(); return; }
        }
        public void Show(Transform head)
        {
            if (head && entry)
            {
                Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
                if (forward.sqrMagnitude > 0.01f)
                    transform.RotateAround(entry.position, Vector3.up, Vector3.SignedAngle(Vector3.ProjectOnPlane(entry.forward, Vector3.up), forward, Vector3.up));
                Vector3 delta = head.position - entry.position; delta.y = -entry.position.y;
                transform.position += delta;
            }
            RenderSettings.skybox = skybox; RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = ambient; RenderSettings.fog = false;
            if (content) content.SetActive(true);
            if (atmosphere) atmosphere.Apply();
        }
        public void Hide() { if (content) content.SetActive(false); }
    }
}
