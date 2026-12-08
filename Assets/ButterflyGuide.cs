using UnityEngine;

[DisallowMultipleComponent, DefaultExecutionOrder(150)]
public sealed class ButterflyGuide : MonoBehaviour
{
    [SerializeField] private WalkingBoundary boundary;
    [SerializeField] private Transform butterfly;
    [Header("Scene 視窗可拖曳兩套路線；X、Z 是邊界半寬/半長的比例，Y 是公尺")]
    [SerializeField] private Vector3[] explorationPath = {
        new(-0.86f, 1.2f, -0.86f), new(-0.92f, 1.25f, 0f),
        new(-0.4f, 1.3f, 0.93f), new(0.92f, 1.2f, 0.3f),
        new(0.3f, 1.25f, -0.93f), new(-0.65f, 1.2f, -0.65f) };
    [SerializeField] private Vector3[] diagonalPath = { new(0f, 1.2f, -0.94f), new(0f, 1.3f, -0.45f), new(0f, 1.15f, 0f), new(0f, 1.3f, 0.45f), new(0f, 1.2f, 0.94f) };
    [Min(0.05f), SerializeField] private float flightSpeed = 0.65f;
    [Tooltip("超過這個距離時停留等候體驗者。")]
    [Min(0.3f), SerializeField] private float maximumLead = 1.2f;
    [Min(0.05f), SerializeField] private float participantArrivalRadius = 0.3f;
    [Min(0f), SerializeField] private float hoverAmplitude = 0.045f;
    [Min(0f), SerializeField] private float hoverFrequency = 1.1f;
    [SerializeField] private float modelYaw;
    [Header("路線編輯")]
    [SerializeField] private bool editDiagonalPath;
    [SerializeField] private bool showBothPaths = true;
    private Vector3 flightPosition;
    private int waypoint, step = 1;
    private bool initialized, previousDiagonal;
    private float previousDirection;
    public WalkingBoundary Boundary => boundary;
    public Vector3[] ExplorationPath => explorationPath;
    public Vector3[] DiagonalPath => diagonalPath;
    public bool EditDiagonalPath => editDiagonalPath;
    public bool ShowBothPaths => showBothPaths;
    public Vector3 PreviewPoint(Vector3 point, bool diagonal)
    {
        if (boundary == null) return transform.TransformPoint(point);
        if (diagonal)
        {
            // Preview the authored diagonal corridor even while the route is exploring.
            float halfWidth = boundary.DiagonalInitialSize.x * 0.5f;
            float halfLength = boundary.DiagonalInitialSize.y * 0.5f;
            return boundary.transform.TransformPoint(boundary.DiagonalRotation * new Vector3(point.x * halfWidth, point.y, point.z * halfLength));
        }
        return boundary.transform.TransformPoint(new Vector3(point.x * boundary.ExplorationSize.x * 0.5f, point.y, point.z * boundary.ExplorationSize.y * 0.5f));
    }
    public Vector3 NormalizePreviewPoint(Vector3 world, bool diagonal)
    {
        Vector3 point = boundary.transform.InverseTransformPoint(world);
        if (!diagonal) return new(Mathf.Clamp(point.x / (boundary.ExplorationSize.x * 0.5f), -0.98f, 0.98f), Mathf.Max(0.2f, point.y), Mathf.Clamp(point.z / (boundary.ExplorationSize.y * 0.5f), -0.98f, 0.98f));
        Vector3 origin = PreviewPoint(Vector3.zero, true);
        float width = Vector3.Distance(origin, PreviewPoint(Vector3.right, true));
        float length = Vector3.Distance(origin, PreviewPoint(Vector3.forward, true));
        point = Quaternion.Inverse(boundary.DiagonalRotation) * point;
        return new(Mathf.Clamp(point.x / width, -0.8f, 0.8f), Mathf.Max(0.2f, point.y), Mathf.Clamp(point.z / length, -0.98f, 0.98f));
    }
    private void OnEnable() { initialized = false; }
    private static float GroundDistance(Vector3 a, Vector3 b) { a.y = b.y = 0f; return Vector3.Distance(a, b); }
    private void LateUpdate()
    {
        if (boundary == null || butterfly == null || boundary.Headset == null) return;
        bool diagonal = boundary.IsDiagonal;
        Vector3[] path = diagonal ? diagonalPath : explorationPath;
        if (path == null || path.Length < 2) return;
        if (!initialized || previousDiagonal != diagonal)
        {
            previousDiagonal = diagonal; previousDirection = boundary.GuideDirection;
            step = diagonal && previousDirection < 0f ? -1 : 1;
            waypoint = step > 0 ? 0 : path.Length - 1;
            flightPosition = diagonal ? boundary.transform.InverseTransformPoint(boundary.Headset.position) : boundary.GetGuidePoint(path[waypoint]);
            flightPosition.y = path[waypoint].y;
            initialized = true;
        }
        if (diagonal && previousDirection != boundary.GuideDirection)
        {
            previousDirection = boundary.GuideDirection;
            step = previousDirection > 0 ? 1 : -1;
            waypoint = step > 0 ? 0 : path.Length - 1;
        }
        Vector3 target = boundary.DiagonalPending ? boundary.GetDiagonalEntryLocal() + Vector3.up * path[waypoint].y : boundary.GetGuidePoint(path[waypoint]);
        Vector3 head = boundary.transform.InverseTransformPoint(boundary.Headset.position);
        if (GroundDistance(flightPosition, head) < maximumLead || GroundDistance(target, head) < GroundDistance(flightPosition, head))
            flightPosition = Vector3.MoveTowards(flightPosition, target, flightSpeed * Time.deltaTime);
        if (!boundary.DiagonalPending && GroundDistance(flightPosition, target) < 0.03f && GroundDistance(head, target) <= participantArrivalRadius && boundary.HasVisitedEdgesAt(target))
        {
            if (diagonal) waypoint = Mathf.Clamp(waypoint + step, 0, path.Length - 1);
            else waypoint = (waypoint + 1) % path.Length;
        }
        Vector3 movement = target - flightPosition; movement.y = 0f;
        if (movement.sqrMagnitude > 0.001f) butterfly.rotation = boundary.transform.rotation * Quaternion.LookRotation(movement) * Quaternion.Euler(0f, modelYaw, 0f);
        butterfly.position = boundary.transform.TransformPoint(flightPosition + Vector3.up * (Mathf.Sin(Time.time * hoverFrequency * Mathf.PI * 2f) * hoverAmplitude));
    }
}
