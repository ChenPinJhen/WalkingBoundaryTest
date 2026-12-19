using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(BoundaryModelScaler)), DefaultExecutionOrder(120)]
public sealed class WalkingModelEffect : MonoBehaviour
{
    public enum EffectMode { CurvedWalking, FloorToWall }
    [SerializeField] private WalkingBoundary boundary;
    [SerializeField] private EffectMode mode;
    [SerializeField] private bool effectEnabled = true;
    [Tooltip("讓蝴蝶與模型使用相同的視覺世界旋轉。")]
    [SerializeField] private bool rotateButterflyGuide = true;
    [Header("U 字長廊：水平旋轉")]
    [Tooltip("正負值決定世界旋轉方向，單位為度／公尺。")]
    [SerializeField] private float degreesPerMeter = 8.9f;
    [Tooltip("勾選時只計頭顯朝向的正向移動；未勾時依所有水平路程，方便用方向鍵測試。")]
    [SerializeField] private bool forwardOnly;
    [Header("粉色房間：地板邊緣翻轉")]
    [Tooltip("以模型根物件本地座標表示；綠框可在 Scene 編輯。")]
    [SerializeField] private Vector3 floorCenter;
    [SerializeField] private Vector2 floorSize = new(5f, 6f);
    [Tooltip("跨過地板邊緣後，再前進多少公尺到達最大翻轉角。")]
    [Min(0.05f), SerializeField] private float wallWalkDistance = 1f;
    [Range(0f, 90f), SerializeField] private float maximumWallAngle = 90f;
    [Header("追蹤取樣")]
    [Min(0f), SerializeField] private float movementDeadZone = 0.003f;
    [Tooltip("單幀位移超過此值視為傳送／重新定位，不計入效果。")]
    [Min(0.05f), SerializeField] private float maximumTrackingStep = 0.75f;

    private BoundaryModelScaler scaler;
    private Vector3 initialPosition, previousHead;
    private Quaternion initialRotation, visualRotation = Quaternion.identity;
    private Vector3 visualTranslation;
    private Vector3 edgeLocalPoint, edgeWorldAnchor, edgeWorldAxis, travelDirection;
    private bool captured, hasLocalHead, wallStarted;
    private float angle, walkedDistance, wallDistance;
    public WalkingBoundary Boundary => boundary;
    public EffectMode Mode => mode;
    public float CurrentAngle => angle;
    public float WalkedDistance => walkedDistance;
    public bool WallStarted => wallStarted;
    public bool RotatesGuide => isActiveAndEnabled && effectEnabled && rotateButterflyGuide;
    public Vector3 FloorCenter => floorCenter;
    public Vector2 FloorSize => floorSize;
    public Quaternion VisualRotation => visualRotation;
    public Vector3 MapPoint(Vector3 world) => visualRotation * world + visualTranslation;
    public Vector3 UnmapPoint(Vector3 world) => Quaternion.Inverse(visualRotation) * (world - visualTranslation);

    private void OnEnable()
    {
        scaler = GetComponent<BoundaryModelScaler>();
        initialPosition = transform.localPosition;
        initialRotation = transform.localRotation;
        captured = true;
        ResetEffect();
    }
    public void ResetEffect()
    {
        visualRotation = Quaternion.identity;
        visualTranslation = Vector3.zero;
        angle = walkedDistance = wallDistance = 0f;
        wallStarted = hasLocalHead = false;
        if (captured) { transform.localPosition = initialPosition; transform.localRotation = initialRotation; }
        if (boundary != null && boundary.Headset != null) previousHead = boundary.Headset.position;
    }
    private void OnDisable() { ResetEffect(); }
    private Vector3 Horizontal(Vector3 vector) => Vector3.ProjectOnPlane(vector, Vector3.up);
    private bool Inside(Vector3 local)
    {
        Vector3 delta = local - floorCenter;
        return Mathf.Abs(delta.x) <= floorSize.x * 0.5f && Mathf.Abs(delta.z) <= floorSize.y * 0.5f;
    }
    private void LateUpdate()
    {
        if (boundary == null || boundary.Headset == null || scaler == null) return;
        Vector3 head = boundary.Headset.position;
        if (!effectEnabled || !scaler.isActiveAndEnabled)
        { ResetEffect(); previousHead = head; return; }
        Vector3 movement = Horizontal(head - previousHead);
        float distance = movement.magnitude;
        Vector3 localHead = transform.InverseTransformPoint(UnmapPoint(head));
        Vector3 localFrom = transform.InverseTransformPoint(UnmapPoint(previousHead));
        if (distance > maximumTrackingStep)
        { previousHead = head; hasLocalHead = true; ApplyPose(); return; }
        if (distance >= movementDeadZone)
        {
            if (mode == EffectMode.CurvedWalking)
            {
                Vector3 forward = Horizontal(boundary.Headset.forward).normalized;
                float travel = forwardOnly ? Mathf.Max(0f, Vector3.Dot(movement, forward)) : distance;
                walkedDistance += travel;
                float deltaAngle = travel * degreesPerMeter;
                angle += deltaAngle;
                Quaternion deltaRotation = Quaternion.AngleAxis(deltaAngle, Vector3.up);
                visualTranslation = head + deltaRotation * (visualTranslation - head);
                visualRotation = deltaRotation * visualRotation;
            }
            else
            {
                if (!wallStarted && hasLocalHead && Inside(localFrom) && !Inside(localHead))
                    StartWall(localFrom, localHead);
                if (wallStarted)
                {
                    wallDistance = Mathf.Clamp(wallDistance + Vector3.Dot(movement, travelDirection), 0f, wallWalkDistance);
                    walkedDistance = wallDistance;

                }
            }
            previousHead = head;
            hasLocalHead = true;
        }
        else if (!hasLocalHead)
        { hasLocalHead = true; }
        if (mode == EffectMode.FloorToWall && wallStarted)
        {
            angle = maximumWallAngle * wallDistance / Mathf.Max(0.05f, wallWalkDistance);
            visualRotation = Quaternion.AngleAxis(angle, edgeWorldAxis);
            // Keep the selected edge fixed even while the model continues shrinking.
            visualTranslation = edgeWorldAnchor - visualRotation * transform.TransformPoint(edgeLocalPoint);
        }
        ApplyPose();
    }
    private void StartWall(Vector3 from, Vector3 to)
    {
        Vector3 delta = to - from;
        float earliest = float.PositiveInfinity;
        Vector3 normal = Vector3.zero;
        void TryEdge(float start, float change, float limit, Vector3 outward)
        {
            if (Mathf.Abs(change) < 0.000001f || Vector3.Dot(delta, outward) <= 0f) return;
            float fraction = (limit - start) / change;
            if (fraction >= 0f && fraction <= 1f && fraction < earliest) { earliest = fraction; normal = outward; }
        }
        TryEdge(from.x, delta.x, floorCenter.x - floorSize.x * 0.5f, Vector3.left);
        TryEdge(from.x, delta.x, floorCenter.x + floorSize.x * 0.5f, Vector3.right);
        TryEdge(from.z, delta.z, floorCenter.z - floorSize.y * 0.5f, Vector3.back);
        TryEdge(from.z, delta.z, floorCenter.z + floorSize.y * 0.5f, Vector3.forward);
        if (normal == Vector3.zero) return;
        edgeLocalPoint = Vector3.Lerp(from, to, earliest);
        edgeLocalPoint.y = floorCenter.y;
        edgeWorldAnchor = MapPoint(transform.TransformPoint(edgeLocalPoint));
        edgeWorldAxis = visualRotation * transform.TransformDirection(Vector3.Cross(Vector3.up, normal)).normalized;
        travelDirection = Horizontal(visualRotation * transform.TransformDirection(normal)).normalized;
        wallDistance = -Vector3.Dot(Horizontal(boundary.Headset.position - previousHead), travelDirection) * earliest;
        wallStarted = true;
    }
    private void ApplyPose()
    {
        Vector3 position = transform.position;
        Quaternion rotation = transform.rotation;
        transform.SetPositionAndRotation(MapPoint(position), visualRotation * rotation);
    }
#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (mode != EffectMode.FloorToWall) return;
        Matrix4x4 previous = Gizmos.matrix;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(0.2f, 1f, 0.45f, 0.9f);
        Gizmos.DrawWireCube(floorCenter, new Vector3(floorSize.x, 0.015f, floorSize.y));
        Gizmos.matrix = previous;
    }
#endif
}
