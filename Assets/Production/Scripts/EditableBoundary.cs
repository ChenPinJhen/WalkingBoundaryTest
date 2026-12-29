using System;
using System.Collections.Generic;
using UnityEngine;

namespace WalkingExperience.Production
{
    [DisallowMultipleComponent]
    public sealed class EditableBoundary : MonoBehaviour
    {
        [Serializable] public sealed class Opening
        {
            public string name = "門洞";
            [HideInInspector] public string id = Guid.NewGuid().ToString("N");
            public bool enabled = true;
            public float center = 1f;
            [Min(0.1f)] public float width = 0.9f;
            [Min(0f)] public float bottom;
            [Min(0.1f)] public float height = 2.1f;
            public bool nextScene;
        }
        [Serializable] public sealed class Wall
        {
            public string name = "網格面";
            [HideInInspector] public string id = Guid.NewGuid().ToString("N");
            public Vector3 a = new(-1f, 0f, 0f), b = new(1f, 0f, 0f);
            [Min(0.1f)] public float height = 2.5f;
            public bool flipInward;
            public bool active = true;
            public List<Opening> openings = new();
            public float Length => Vector3.Distance(a, b);
            public Vector3 Along => (b - a).normalized;
            public Vector3 Inward => Vector3.Cross(Vector3.up, Along).normalized * (flipInward ? -1f : 1f);
        }
        [Serializable] public sealed class ShrinkStep
        {
            public string name = "限縮 0.15m";
            [HideInInspector] public string wallId;
            [Min(0f)] public float distance = 0.15f;
        }
        public struct Stroke { public Vector3 a, b; public Stroke(Vector3 a, Vector3 b) { this.a = a; this.b = b; } }
        public List<Wall> walls = new();
        public List<ShrinkStep> steps = new();
        [Min(0.01f)] public float revealDistance = 0.3f;
        [Min(0.05f)] public float gridSpacing = 0.25f;
        [Range(0.001f, 0.04f)] public float lineWidth = 0.008f;
        [Tooltip("頭顯投影到網格上的可見半徑（公尺）")]
        [Min(.05f)] public float revealRadius = .9f;
        [Tooltip("從外緣往內漸淡的寬度（公尺）")]
        [Min(.001f)] public float featherWidth = .3f;
        public Material gridMaterial;
        readonly List<MeshRenderer> gridRenderers = new();
        MaterialPropertyBlock mask;
        static readonly int Center = Shader.PropertyToID("_GridCenter");
        static readonly int Fade = Shader.PropertyToID("_GridFade");
        public Transform headset;
        public bool automaticShrinkOnApproach;
        public int CompletedSteps { get; private set; }
        public bool HiddenStepPending { get; private set; }
        public bool QueueHiddenStep() { if (HiddenStepPending || CompletedSteps >= steps.Count) return false; HiddenStepPending = true; return true; }
        public event Action<string> DoorCrossed;
        public event Action<string> GridRevealed;
        readonly HashSet<string> revealedWalls = new();
        readonly List<GameObject> visuals = new();
        readonly List<Mesh> meshes = new();
        readonly List<List<Rect>> solidAreas = new();
        Vector3 previousHead;
        bool sampled;
        int builtSteps = -1;

        public float Offset(Wall wall, int completed, float nextProgress = 0f)
        {
            float offset = 0f;
            for (int i = 0; i < Mathf.Min(completed, steps.Count); i++)
                if (steps[i].wallId == wall.id) offset += steps[i].distance;
            if (completed >= 0 && completed < steps.Count && steps[completed].wallId == wall.id)
                offset += steps[completed].distance * Mathf.Clamp01(nextProgress);
            return offset;
        }
        public Vector3 Origin(Wall wall, int completed, float nextProgress = 0f) => wall.a + wall.Inward * Offset(wall, completed, nextProgress);
        public bool IsOpening(Wall wall, float x, float y)
        {
            foreach (var door in wall.openings)
                if (door.enabled && Mathf.Abs(x - door.center) < door.width * 0.5f - 0.0001f && y > door.bottom + 0.0001f && y < door.bottom + door.height - 0.0001f) return true;
            return false;
        }
        // Distance to the finite SOLID wall, including the edges of each opening.
        public float DistanceToSolid(Wall wall, Vector3 localHead, int completed)
            => DistanceToSolid(wall, localHead, completed, SolidAreas(wall));
        public float PreviewDistance(Wall wall, Vector3 localHead, int completed, float progress)
            => DistanceToSolid(wall, localHead, completed, SolidAreas(wall), progress);
        List<Rect> SolidAreas(Wall wall)
        {
            var areas = new List<Rect>();
            var xs = new List<float> { 0f, wall.Length };
            var ys = new List<float> { 0f, wall.height };
            foreach (var d in wall.openings) if (d.enabled)
            {
                xs.Add(Mathf.Clamp(d.center - d.width * 0.5f, 0f, wall.Length));
                xs.Add(Mathf.Clamp(d.center + d.width * 0.5f, 0f, wall.Length));
                ys.Add(Mathf.Clamp(d.bottom, 0f, wall.height)); ys.Add(Mathf.Clamp(d.bottom + d.height, 0f, wall.height));
            }
            xs.Sort(); ys.Sort();
            for (int i = 1; i < xs.Count; i++) for (int j = 1; j < ys.Count; j++)
            {
                if (xs[i]-xs[i-1] < 0.00001f || ys[j]-ys[j-1] < 0.00001f) continue;
                if (IsOpening(wall, (xs[i - 1] + xs[i]) * 0.5f, (ys[j - 1] + ys[j]) * 0.5f)) continue;
                areas.Add(Rect.MinMaxRect(xs[i-1], ys[j-1], xs[i], ys[j]));
            }
            return areas;
        }
        float DistanceToSolid(Wall wall, Vector3 localHead, int completed, List<Rect> areas, float progress = 0f)
        {
            Vector3 from = localHead - Origin(wall, completed, progress);
            float x = Vector3.Dot(from, wall.Along), y = from.y, normalDistance = Vector3.Dot(from, wall.Inward);
            float result = float.PositiveInfinity;
            foreach (var area in areas)
            {
                float dx = x - Mathf.Clamp(x, area.xMin, area.xMax), dy = y - Mathf.Clamp(y, area.yMin, area.yMax);
                result = Mathf.Min(result, Mathf.Sqrt(dx * dx + dy * dy + normalDistance * normalDistance));
            }
            return result;
        }
        public List<Stroke> Lines(Wall wall, int completed, float nextProgress = 0f)
        {
            var output = new List<Stroke>();
            Vector3 origin = Origin(wall, completed, nextProgress);
            float length = wall.Length, spacing = Mathf.Max(0.05f, gridSpacing);
            void Line(bool vertical, float fixedValue)
            {
                float limit = vertical ? wall.height : length;
                var cuts = new List<Vector2>();
                foreach (var d in wall.openings) if (d.enabled)
                {
                    float low = vertical ? d.center - d.width * 0.5f : d.bottom;
                    float high = vertical ? d.center + d.width * 0.5f : d.bottom + d.height;
                    if (fixedValue > low + 0.0001f && fixedValue < high - 0.0001f)
                        cuts.Add(vertical ? new Vector2(d.bottom, d.bottom + d.height) : new Vector2(d.center - d.width * 0.5f, d.center + d.width * 0.5f));
                }
                cuts.Sort((a, b) => a.x.CompareTo(b.x));
                void Add(float lo, float hi)
                {
                    if (hi - lo < 0.0001f) return;
                    Vector3 a = origin + wall.Along * (vertical ? fixedValue : lo) + Vector3.up * (vertical ? lo : fixedValue);
                    Vector3 b = origin + wall.Along * (vertical ? fixedValue : hi) + Vector3.up * (vertical ? hi : fixedValue);
                    output.Add(new Stroke(a, b));
                }
                float cursor = 0f;
                foreach (var cut in cuts) { float lo = Mathf.Clamp(cut.x, 0f, limit), hi = Mathf.Clamp(cut.y, 0f, limit); if (lo > cursor) Add(cursor, lo); cursor = Mathf.Max(cursor, hi); }
                Add(cursor, limit);
            }
            int nx = Mathf.Clamp(Mathf.CeilToInt(length / spacing), 1, 400), ny = Mathf.Clamp(Mathf.CeilToInt(wall.height / spacing), 1, 200);
            for (int i = 0; i <= nx; i++) Line(true, length * i / nx);
            for (int i = 0; i <= ny; i++) Line(false, wall.height * i / ny);
            // Door jambs remain clear even when their positions fall between grid lines.
            foreach (var d in wall.openings) if (d.enabled)
            { Line(true, Mathf.Clamp(d.center - d.width * 0.5f, 0, length)); Line(true, Mathf.Clamp(d.center + d.width * 0.5f, 0, length)); Line(false, Mathf.Clamp(d.bottom + d.height, 0, wall.height)); }
            return output;
        }
        public bool CompleteNextStep()
        {
            if (CompletedSteps >= steps.Count) return false;
            HiddenStepPending = false; CompletedSteps++; builtSteps = -1; sampled = false; return true;
        }
        public void ResetSteps() { HiddenStepPending = false; CompletedSteps = 0; builtSteps = -1; sampled = false; revealedWalls.Clear(); }
        public void InvalidateGeometry() { builtSteps = -1; }
        public void Warmup() { if (builtSteps != CompletedSteps || visuals.Count != walls.Count) Rebuild(); }
        void OnEnable() { sampled = false; revealedWalls.Clear(); }
        void OnDisable() { sampled = false; revealedWalls.Clear(); }
        void LateUpdate()
        {
            if (!Application.isPlaying) return;
            if (HiddenStepPending && headset)
            {
                var pending = walls.Find(w => w.id == steps[CompletedSteps].wallId);
                Vector3 point = transform.InverseTransformPoint(headset.position);
                if (pending != null && DistanceToSolid(pending, point, CompletedSteps) > revealDistance + 0.02f && PreviewDistance(pending, point, CompletedSteps, 1f) > revealDistance + 0.02f)
                    CompleteNextStep();
            }
            Warmup();
            if (!headset) { foreach (var v in visuals) v.SetActive(false); revealedWalls.Clear(); return; }
            Vector3 head = transform.InverseTransformPoint(headset.position);
            for (int i = 0; i < walls.Count; i++)
            {
                var wall = walls[i];
                bool visible = wall.active && DistanceToSolid(wall, head, CompletedSteps, solidAreas[i]) <= revealDistance;
                if (visible && gridMaterial && gridMaterial.HasProperty(Center))
                {
                    mask ??= new MaterialPropertyBlock();
                    var normal = transform.TransformDirection(wall.Inward);
                    var origin = transform.TransformPoint(Origin(wall, CompletedSteps));
                    var center = headset.position - normal * Vector3.Dot(headset.position - origin, normal);
                    mask.SetVector(Center, center);
                    mask.SetVector(Fade, new Vector4(Mathf.Max(0, revealRadius - featherWidth), revealRadius, 0, 0));
                    gridRenderers[i].SetPropertyBlock(mask);
                }
                visuals[i].SetActive(visible);
                // Stable wall IDs survive geometry rebuilds while another wall shrinks.
                if (visible) { if (revealedWalls.Add(wall.id)) GridRevealed?.Invoke(wall.id); }
                else revealedWalls.Remove(wall.id);
            }
            if (automaticShrinkOnApproach && CompletedSteps < steps.Count)
            {
                int index = walls.FindIndex(w => w.id == steps[CompletedSteps].wallId);
                if (index >= 0 && DistanceToSolid(walls[index], head, CompletedSteps, solidAreas[index]) <= revealDistance) CompleteNextStep();
            }
            if (sampled && Vector3.Distance(head, previousHead) <= 0.75f)
                foreach (var wall in walls)
                {
                    if (!wall.active) continue;
                    Vector3 origin = Origin(wall, CompletedSteps);
                    float before = Vector3.Dot(previousHead - origin, wall.Inward), after = Vector3.Dot(head - origin, wall.Inward);
                    if (before <= 0 || after > 0 || Mathf.Abs(before - after) < 0.00001f) continue;
                    Vector3 crossing = Vector3.Lerp(previousHead, head, before / (before - after)) - origin;
                    float x = Vector3.Dot(crossing, wall.Along);
                    if (x < 0f || x > wall.Length || crossing.y < 0f || crossing.y > wall.height) continue;
                    foreach (var door in wall.openings)
                        if (door.enabled && Mathf.Abs(x - door.center) < door.width * 0.5f && crossing.y >= door.bottom && crossing.y <= door.bottom + door.height)
                        { DoorCrossed?.Invoke(door.id); sampled = false; return; }
                }
            previousHead = head; sampled = true;
        }
        void Rebuild()
        {
            Release();
            foreach (var wall in walls)
            {
                solidAreas.Add(SolidAreas(wall));
                var go = new GameObject("網格_" + wall.name) { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(transform, false);
                var mesh = new Mesh { name = "Editable boundary grid", hideFlags = HideFlags.DontSave };
                var vertices = new List<Vector3>(); var triangles = new List<int>();
                foreach (var line in Lines(wall, CompletedSteps))
                {
                    Vector3 side = Vector3.Cross((line.b - line.a).normalized, wall.Inward) * lineWidth * 0.5f;
                    int n = vertices.Count;
                    vertices.Add(line.a - side); vertices.Add(line.a + side); vertices.Add(line.b + side); vertices.Add(line.b - side);
                    triangles.Add(n); triangles.Add(n + 1); triangles.Add(n + 2); triangles.Add(n); triangles.Add(n + 2); triangles.Add(n + 3);
                }
                mesh.SetVertices(vertices); mesh.SetTriangles(triangles, 0); mesh.RecalculateBounds(); mesh.UploadMeshData(false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = gridMaterial;
                gridRenderers.Add(renderer);
                go.SetActive(false); meshes.Add(mesh); visuals.Add(go);
            }
            builtSteps = CompletedSteps;
        }
        void Release()
        {
            foreach (var v in visuals) if (v) { v.SetActive(false); Destroy(v); }
            foreach (var m in meshes) if (m) Destroy(m);
            gridRenderers.Clear(); visuals.Clear(); meshes.Clear(); solidAreas.Clear();
        }
        void OnDestroy() { if (Application.isPlaying) Release(); }
        void OnValidate()
        {
            var wallIds = new HashSet<string>(); var doorIds = new HashSet<string>();
            foreach (var w in walls)
            {
                if (string.IsNullOrEmpty(w.id) || !wallIds.Add(w.id)) { w.id = Guid.NewGuid().ToString("N"); wallIds.Add(w.id); }
                w.b.y = w.a.y; w.height = Mathf.Max(0.1f, w.height);
                foreach (var d in w.openings) if (string.IsNullOrEmpty(d.id) || !doorIds.Add(d.id)) { d.id = Guid.NewGuid().ToString("N"); doorIds.Add(d.id); }
            }
            builtSteps = -1;
        }
    }
}
