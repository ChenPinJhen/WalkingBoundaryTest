using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
using UnityEngine.XR;
#endif

[DisallowMultipleComponent]
public sealed class WalkingBoundary : MonoBehaviour
{
    public enum Route { Square = 0, Straight = 1, Hybrid = 2 }

    [Header("路線與模型")]
    [SerializeField] private Route route;
    [Tooltip("指定 XR 頭顯追蹤點，例如 Meta Camera Rig 的 CenterEyeAnchor。")]
    [SerializeField] private Transform headset;
    [SerializeField] private Vector2 explorationSize = new(5f, 6f);
    [Tooltip("出生在本地 X、Z 的左下角，向內保留安全距離。")]
    [SerializeField] private bool spawnAtLowerLeft = true;
    [Min(0.05f), SerializeField] private float spawnInset = 0.35f;
    [Tooltip("每次按 Play 都從自由探索開始；取消後可使用 Inspector 預覽的路線起跑。")]
    [SerializeField] private bool startWithExploration = true;
    [Tooltip("拖入網格 GLB 或 Prefab。使用第一個有 MeshRenderer 的網格面。")]
    [SerializeField] private GameObject gridModel;

    [Header("起始行走範圍（公尺）")]
    [UnityEngine.Serialization.FormerlySerializedAs("circleDiameter")]
    [Min(1f), SerializeField] private float squareSize = 5f;
    [Min(0.5f), SerializeField] private float straightLength = 7f;
    [Min(0.5f), SerializeField] private float straightWidth = 1.4f;

    [Header("收縮與顯示（公尺）")]
    [Tooltip("方形每次觸發時各邊的內縮量，或直線每次折返時每端縮短的距離。")]
    [Min(0f), SerializeField] private float shrinkStep = 0.25f;
    [Tooltip("第二種直線路線的最小全長。方形和混合路線的最終區域是 1 × 1 公尺。")]
    [Min(0.5f), SerializeField] private float minimumSize = 1f;
    [Min(0f), SerializeField] private float revealDistance = 0.3f;
    [Min(0.1f), SerializeField] private float gridHeight = 2f;

    [Header("天花板網格")]
    [SerializeField] private bool showCeilingGrid = true;
    [Tooltip("模型尚未收縮時，天花板距邊界物件原點的高度。")]
    [Min(0.1f), SerializeField] private float ceilingHeight = 2.5f;
    private float modelCeilingScale = 1f;
    private float modelFloorHeight;
    private float CurrentCeilingHeight => modelFloorHeight + (ceilingHeight - modelFloorHeight) * modelCeilingScale;
    [Min(0f), SerializeField] private float ceilingRevealDistance = 0.2f;
    private const int CeilingPanelIndex = 4;

    [Header("越界畫面")]
    [SerializeField] private bool solidColorOutside = true;
    [SerializeField] private Color outsideColor = Color.white;

    [SerializeField, HideInInspector] private bool hybridDiagonal;

    [Header("折返點")]
    [Min(0f), SerializeField] private float pathInset = 0.25f;
    [Min(0.05f), SerializeField] private float arrivalTolerance = 0.2f;

#if UNITY_EDITOR
    [Header("電腦測試")]
    [Tooltip("在 Unity Editor 沒有啟用 XR 顯示時，以方向鍵模擬走動。")]
    [SerializeField] private bool simulateWithArrowKeys = true;
    [Min(0.1f), SerializeField] private float simulationSpeed = 1.5f;
    [SerializeField] private bool showScenePreview = true;
    private Transform simulatedRig;
    private Vector3 simulatedOffset;
#endif

    private int visitedEdges;
    private Transform participantRig;
    private readonly List<Transform> panels = new();

    private Transform gridRoot;
    private Mesh panelMesh;
    private Material[] panelMaterials;
    private Quaternion panelRotation;
    private Vector3 panelCenter;
    private Vector3 panelSize;
    private float extent;
    private float targetExtent;
    private bool waitingAtStart;
    private bool activeHybridDiagonal;
    private bool outsideViewActive;
    private readonly Dictionary<Camera, (int mask, CameraClearFlags flags, Color color)> cameraViews = new();
    private int direction;
    private Route activeRoute;

    private void OnEnable()
    {
        if (headset == null || gridModel == null)
        {
            Debug.LogError("WalkingBoundary 需要頭顯和有 MeshRenderer 的網格面。", this);
            enabled = false;
            return;
        }

        foreach (MeshFilter filter in gridModel.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.sharedMesh == null || !filter.TryGetComponent(out MeshRenderer renderer))
                continue;

            panelMesh = filter.sharedMesh;
            panelMaterials = renderer.sharedMaterials;
            break;
        }

        if (panelMesh == null)
        {
            Debug.LogError("WalkingBoundary 找不到可用的網格面。", this);
            enabled = false;
            return;
        }

        Bounds bounds = panelMesh.bounds;
        bool widthAlongZ = bounds.size.z > bounds.size.x;
        panelRotation = widthAlongZ ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
        panelSize = widthAlongZ ? new Vector3(bounds.size.z, bounds.size.y, bounds.size.x) : bounds.size;
        panelCenter = panelRotation * bounds.center;
        if (panelSize.x < 0.001f || panelSize.y < 0.001f)
        {
            Debug.LogError("WalkingBoundary 的網格模型需要直立的網格面。", this);
            enabled = false;
            return;
        }

        gridRoot = CreateRoot("Boundary Grid");
        OVRCameraRig participant = headset.GetComponentInParent<OVRCameraRig>();
        participantRig = participant != null ? participant.transform : headset;
        visitedEdges = 0;
        if (route == Route.Hybrid && startWithExploration) hybridDiagonal = false;
        OVRCameraRig cameraRig = headset.GetComponentInParent<OVRCameraRig>();
        Camera[] cameras = cameraRig != null ? cameraRig.GetComponentsInChildren<Camera>(true)
            : headset.GetComponentsInChildren<Camera>(true);
        foreach (Camera camera in cameras)
            cameraViews.Add(camera, (camera.cullingMask, camera.clearFlags, camera.backgroundColor));
        ResetRoute();
#if UNITY_EDITOR
        OVRCameraRig rig = headset.GetComponentInParent<OVRCameraRig>();
        simulatedRig = rig != null ? rig.transform : headset;
#endif
    }

    private void OnDisable()
    {
#if UNITY_EDITOR
        ResetSimulatedOffset();
#endif
        SetOutsideView(false);
        cameraViews.Clear();

        ReleaseRoot(gridRoot);

        panels.Clear();
        panelMesh = null;
    }

#if UNITY_EDITOR
    private void Update()
    {
        if (!simulateWithArrowKeys || XRSettings.isDeviceActive)
        {
            ResetSimulatedOffset();
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || simulatedRig == null)
            return;

        float x = (keyboard.rightArrowKey.isPressed ? 1f : 0f) -
                  (keyboard.leftArrowKey.isPressed ? 1f : 0f);
        float z = (keyboard.upArrowKey.isPressed ? 1f : 0f) -
                  (keyboard.downArrowKey.isPressed ? 1f : 0f);
        Vector3 input = new(x, 0f, z);
        if (input == Vector3.zero)
            return;

        Quaternion routeYaw = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        Vector3 movement = routeYaw * input.normalized * (simulationSpeed * Time.deltaTime);
        simulatedRig.position += movement;
        simulatedOffset += movement;
    }

    private void ResetSimulatedOffset()
    {
        if (simulatedRig != null && simulatedOffset != Vector3.zero)
            simulatedRig.position -= simulatedOffset;
        simulatedOffset = Vector3.zero;
    }
#endif

    private static void ReleaseRoot(Transform root)
    {
        if (root == null)
            return;

        root.gameObject.SetActive(false);
        Destroy(root.gameObject);
    }

    private Transform CreateRoot(string objectName)
    {
        Transform root = new GameObject(objectName).transform;
        root.SetParent(transform, false);
        return root;
    }

    private void ResetRoute()
    {
        activeRoute = route;
        activeHybridDiagonal = hybridDiagonal;
        extent = targetExtent = StartingExtent;
        direction = 1;
        waitingAtStart = true;
        if (headset != null && !IsFreeWalk)
        {
            Vector3 head = ToAreaPosition(transform.InverseTransformPoint(headset.position));
            direction = head.z <= 0f ? 1 : -1;
        }
        UpdateLayout();
    }

    public Vector2 ExplorationSize => new(Mathf.Max(1f, explorationSize.x), Mathf.Max(1f, explorationSize.y));
    private Vector2 HybridInitialSize => ExplorationSize;
    private Vector2 HybridHandoffSize => ExplorationSize;
    public Transform Headset => headset;
    public bool IsExploring => IsHybridRectangle;
    public bool IsDiagonal => route == Route.Hybrid && hybridDiagonal;
    public bool DiagonalPending => IsExploring && visitedEdges == 15;
    public int VisitedEdgesMask => visitedEdges;
    public int VisitedEdgeCount => ((visitedEdges & 1) != 0 ? 1 : 0) + ((visitedEdges & 2) != 0 ? 1 : 0) + ((visitedEdges & 4) != 0 ? 1 : 0) + ((visitedEdges & 8) != 0 ? 1 : 0);
    public float ShrinkProgress => IsExploring ? 0f : Mathf.InverseLerp(StartingExtent, MinimumExtent, targetExtent);
    public float GuideDirection => direction;
    public Vector2 DiagonalInitialSize => new(2f * Mathf.Min(DiagonalHalfLength, Mathf.Max(0.5f, straightWidth * 0.5f)), DiagonalHalfLength * 2f);
    public bool HasVisitedEdgesAt(Vector3 localPoint)
    {
        if (!IsExploring) return true;
        int required = 0;
        if (ExplorationSize.x * 0.5f + localPoint.x <= revealDistance) required |= 1;
        if (ExplorationSize.x * 0.5f - localPoint.x <= revealDistance) required |= 2;
        if (ExplorationSize.y * 0.5f + localPoint.z <= revealDistance) required |= 4;
        if (ExplorationSize.y * 0.5f - localPoint.z <= revealDistance) required |= 8;
        return (visitedEdges & required) == required;
    }
    public Quaternion DiagonalRotation => Quaternion.LookRotation(new Vector3(ExplorationSize.x, 0f, ExplorationSize.y));
    public Vector3 SpawnLocalPosition => new(-ExplorationSize.x * 0.5f + Mathf.Clamp(spawnInset, 0.05f, ExplorationSize.x * 0.4f), 0f, -ExplorationSize.y * 0.5f + Mathf.Clamp(spawnInset, 0.05f, ExplorationSize.y * 0.4f));
    private float DiagonalHalfLength
    {
        get
        {
            Vector3 forward = DiagonalRotation * Vector3.forward;
            Vector3 right = DiagonalRotation * Vector3.right;
            float width = Mathf.Max(0.5f, straightWidth * 0.5f);
            return Mathf.Max(0.5f, Mathf.Min((ExplorationSize.x * 0.5f - width * Mathf.Abs(right.x)) / Mathf.Abs(forward.x), (ExplorationSize.y * 0.5f - width * Mathf.Abs(right.z)) / Mathf.Abs(forward.z)));
        }
    }
    private IEnumerator Start()
    {
        yield return null;
        if (spawnAtLowerLeft && IsExploring) PlaceParticipantAtSpawn();
    }
    public void PlaceParticipantAtSpawn()
    {
        if (headset == null) return;
        if (participantRig == null) { var rig = headset.GetComponentInParent<OVRCameraRig>(); participantRig = rig != null ? rig.transform : headset; }
        Vector3 destination = transform.TransformPoint(SpawnLocalPosition);
        destination.y = headset.position.y;
        participantRig.position += destination - headset.position;
    }
    public Vector3 GetDiagonalEntryLocal()
    {
        Vector3 head = headset != null ? transform.InverseTransformPoint(headset.position) : Vector3.zero;
        Vector3 point = Quaternion.Inverse(DiagonalRotation) * head;
        point.x = point.y = 0f;
        point.z = Mathf.Clamp(point.z, -DiagonalHalfLength + revealDistance + 0.15f, DiagonalHalfLength - revealDistance - 0.15f);
        return DiagonalRotation * point;
    }
    public Vector3 GetGuidePoint(Vector3 normalizedPoint)
    {
        float length = Application.isPlaying ? extent : StartingExtent;
        // Guide waypoints may extend beyond the walking area; participant boundaries stay unchanged.
        return AreaRotation * new Vector3(normalizedPoint.x * GetHalfWidth(length), normalizedPoint.y, normalizedPoint.z * length);
    }

    private bool IsHybridRectangle => route == Route.Hybrid && !hybridDiagonal;
    private bool IsFreeWalk => route == Route.Square || IsHybridRectangle;
    private float SquareHalf => Mathf.Max(0.5f, squareSize * 0.5f);
    private float StartingExtent => route switch
    {
        Route.Square => SquareHalf,
        Route.Hybrid => IsHybridRectangle ? HybridInitialSize.y * 0.5f : DiagonalHalfLength,
        _ => Mathf.Max(0.25f, straightLength * 0.5f)
    };

    private float HalfWidth => GetHalfWidth(extent);
    private float GetHalfWidth(float halfLength)
    {
        if (IsFreeWalk)
        {
            float extraWidth = IsHybridRectangle ? (HybridInitialSize.x - HybridInitialSize.y) * 0.5f : 0f;
            return halfLength + extraWidth;
        }

        float halfWidth = Mathf.Max(0.25f, straightWidth * 0.5f);
        return route == Route.Hybrid ? Mathf.Min(halfLength, Mathf.Max(0.5f, halfWidth)) : halfWidth;
    }

    private float MinimumExtent => route switch
    {
        Route.Straight => Mathf.Clamp(minimumSize * 0.5f, 0.25f, StartingExtent),
        Route.Hybrid when IsHybridRectangle => HybridHandoffSize.y * 0.5f,
        _ => 0.5f
    };

    private Quaternion AreaRotation => route == Route.Hybrid && hybridDiagonal
        ? DiagonalRotation
        : Quaternion.identity;
    private float PathExtent => extent - Mathf.Clamp(pathInset, 0f, extent * 0.45f);
    private float Tolerance => Mathf.Clamp(arrivalTolerance, 0.05f, PathExtent * 0.45f);

    public void SetHybridDiagonal(bool diagonal)
    {
        if (route != Route.Hybrid || hybridDiagonal == diagonal)
            return;
        hybridDiagonal = diagonal;
        if (!diagonal) visitedEdges = 0;
        if (Application.isPlaying && gridRoot != null)
            ResetRoute();
    }

    private void LateUpdate()
    {
        if (headset == null || gridRoot == null) return;
        if (route != activeRoute || hybridDiagonal != activeHybridDiagonal) ResetRoute();
        Vector3 head = transform.InverseTransformPoint(headset.position);
        Vector3 local = ToAreaPosition(head);
        if (IsHybridRectangle)
        {
            if (Mathf.Abs(local.x) <= HalfWidth + 0.01f && Mathf.Abs(local.z) <= extent + 0.01f)
            {
                if (HalfWidth + local.x <= revealDistance) visitedEdges |= 1;
                if (HalfWidth - local.x <= revealDistance) visitedEdges |= 2;
                if (extent + local.z <= revealDistance) visitedEdges |= 4;
                if (extent - local.z <= revealDistance) visitedEdges |= 8;
            }
            Vector3 diagonal = Quaternion.Inverse(DiagonalRotation) * head;
            float width = Mathf.Min(DiagonalHalfLength, Mathf.Max(0.5f, straightWidth * 0.5f));
            // Finish exploration first, then wait until the person is inside the new corridor.
            if (DiagonalPending && Mathf.Abs(diagonal.x) < width - revealDistance - 0.02f && Mathf.Abs(diagonal.z) < DiagonalHalfLength - revealDistance - 0.02f)
            { SetHybridDiagonal(true); local = ToAreaPosition(head); }
        }
        else if (!Mathf.Approximately(extent, targetExtent))
        {
            if (IsClearOfGrid(local, extent) && IsClearOfGrid(local, targetExtent))
            { HideUnused(panels, 0); extent = targetExtent; UpdateLayout(); }
        }
        else if (IsFreeWalk)
        {
            if (NearestEdgeDistance(local, extent) <= RevealThreshold(extent)) QueueShrink();
        }
        else TrackStraight(new Vector2(local.x, local.z));
        UpdateVisibility(local);
    }
    private Vector3 ToAreaPosition(Vector3 position) =>
        Quaternion.Inverse(AreaRotation) * position;

    private float NearestEdgeDistance(Vector3 position, float halfLength) =>
        Mathf.Min(GetHalfWidth(halfLength) - Mathf.Abs(position.x), halfLength - Mathf.Abs(position.z));

    private float RevealThreshold(float halfLength) =>
        Mathf.Min(revealDistance, 0.85f * Mathf.Min(GetHalfWidth(halfLength), halfLength));

    private bool IsClearOfGrid(Vector3 position, float halfLength) =>
        NearestEdgeDistance(position, halfLength) > RevealThreshold(halfLength) + 0.02f &&
        (!showCeilingGrid || CurrentCeilingHeight - position.y > ceilingRevealDistance + 0.02f);

    private void UpdateVisibility(Vector3 position)
    {
        float left = HalfWidth + position.x;
        float right = HalfWidth - position.x;
        float near = extent + position.z;
        float far = extent - position.z;
        float nearest = Mathf.Min(Mathf.Min(left, right), Mathf.Min(near, far));
        float threshold = RevealThreshold(extent);
        float ceilingDistance = CurrentCeilingHeight - position.y;
        for (int i = 0; i < panels.Count; i++)
        {
            bool visible = i switch { 0 => left <= threshold, 1 => right <= threshold, 2 => near <= threshold, 3 => far <= threshold, _ => showCeilingGrid && ceilingDistance <= ceilingRevealDistance };
            if (panels[i].gameObject.activeSelf != visible) panels[i].gameObject.SetActive(visible);
        }        SetOutsideView(solidColorOutside && (nearest < 0f || showCeilingGrid && ceilingDistance < 0f));
    }

    internal void SetModelCeilingScale(float scale, float localFloorHeight = 0f)
    {
        if (modelCeilingScale == scale && modelFloorHeight == localFloorHeight)
            return;

        modelCeilingScale = scale;
        modelFloorHeight = localFloorHeight;
        if (!isActiveAndEnabled || panels.Count <= CeilingPanelIndex || headset == null)
            return;

        Transform ceiling = panels[CeilingPanelIndex];
        Vector3 position = ceiling.localPosition;
        position.y = CurrentCeilingHeight;
        ceiling.localPosition = position;
        UpdateVisibility(ToAreaPosition(transform.InverseTransformPoint(headset.position)));
    }

    private void SetOutsideView(bool outside)
    {
        foreach (var entry in cameraViews)
        {
            Camera camera = entry.Key;
            if (camera == null)
                continue;
            var original = entry.Value;
            if (outside)
            {
                camera.cullingMask = 0;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = outsideColor;
            }
            else if (outsideViewActive)
            {
                camera.cullingMask = original.mask;
                camera.clearFlags = original.flags;
                camera.backgroundColor = original.color;
            }
        }
        outsideViewActive = outside;
    }

    private void TrackStraight(Vector2 position)
    {
        if (Mathf.Abs(position.x) > HalfWidth)
            return;

        if (waitingAtStart)
        {
            if (position.y * direction <= -PathExtent + Tolerance)
                waitingAtStart = false;
            return;
        }

        if (position.y * direction >= PathExtent - Tolerance)
        {
            direction = -direction;
            QueueShrink();
            UpdateLayout();
        }
    }

    private void QueueShrink()
    {
        targetExtent = Mathf.Max(MinimumExtent, extent - Mathf.Max(0f, shrinkStep));
    }

    private void UpdateLayout()
    {
        if (gridRoot == null) return;
        gridRoot.SetLocalPositionAndRotation(Vector3.zero, AreaRotation);
        PlacePanel(0, new(-HalfWidth, 0f, -extent), new(-HalfWidth, 0f, extent));
        PlacePanel(1, new(HalfWidth, 0f, extent), new(HalfWidth, 0f, -extent));
        PlacePanel(2, new(HalfWidth, 0f, -extent), new(-HalfWidth, 0f, -extent));
        PlacePanel(3, new(-HalfWidth, 0f, extent), new(HalfWidth, 0f, extent));
        PlacePanel(CeilingPanelIndex, new(-HalfWidth, CurrentCeilingHeight, -extent), new(HalfWidth, CurrentCeilingHeight, -extent));
        Transform ceiling = panels[CeilingPanelIndex];
        ceiling.localRotation = Quaternion.Euler(90f, 0f, 0f);
        ceiling.localScale = new(2f * HalfWidth / panelSize.x, 2f * extent / panelSize.y, 1f);
    }
    private void PlacePanel(int index, Vector3 start, Vector3 end)
    {
        if (index == panels.Count)
        {
            GameObject panel = new("Grid Panel");
            panel.transform.SetParent(gridRoot, false);
            panel.SetActive(false);
            GameObject mesh = new("Mesh");
            mesh.transform.SetParent(panel.transform, false);
            mesh.transform.localRotation = panelRotation;
            mesh.transform.localPosition = Vector3.up * (panelSize.y * 0.5f) - panelCenter;
            mesh.AddComponent<MeshFilter>().sharedMesh = panelMesh;
            MeshRenderer renderer = mesh.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = panelMaterials;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            panels.Add(panel.transform);
        }

        Transform instance = panels[index];
        Vector3 edge = end - start;
        instance.localPosition = (start + end) * 0.5f;
        instance.localRotation = Quaternion.LookRotation(Vector3.Cross(Vector3.up, edge));
        instance.localScale = new Vector3(edge.magnitude / panelSize.x, gridHeight / panelSize.y, 1f);

    }

    private static void HideUnused(List<Transform> objects, int used)
    {
        for (int i = used; i < objects.Count; i++)
            objects[i].gameObject.SetActive(false);
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (!enabled || !showScenePreview) return;
        Matrix4x4 previous = Gizmos.matrix; Color color = Gizmos.color;
        float length = Application.isPlaying ? extent : StartingExtent;
        Gizmos.matrix = transform.localToWorldMatrix * Matrix4x4.Rotate(AreaRotation);
        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.8f);
        Gizmos.DrawWireCube(Vector3.up * gridHeight * 0.5f, new Vector3(GetHalfWidth(length) * 2f, gridHeight, length * 2f));
        Gizmos.matrix = transform.localToWorldMatrix; Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(SpawnLocalPosition, 0.12f);
        Gizmos.matrix = previous; Gizmos.color = color;
    }
#endif

    // Ground dimensions are in boundary-local X and Z, before applying the area's rotation.
    public Vector2 AuthoredAreaSize => route == Route.Straight
        ? new Vector2(Mathf.Max(0.5f, straightWidth), Mathf.Max(0.5f, straightLength))
        : route == Route.Hybrid ? HybridInitialSize : Vector2.one * (2f * SquareHalf);

    public (Vector3 center, Quaternion rotation, Vector2 size) CurrentArea =>
        (Vector3.zero, AreaRotation, new Vector2(2f * HalfWidth, 2f * extent));

    public Quaternion ModelRotation => route == Route.Hybrid ? Quaternion.identity : AreaRotation;
    public Vector2 CurrentModelScale => GetModelScale(extent);
    public Vector2 TargetModelScale => GetModelScale(targetExtent);

    private Vector2 GetModelScale(float halfLength)
    {
        Vector2 roomSize = new(2f * GetHalfWidth(halfLength), 2f * halfLength);
        if (route != Route.Hybrid)
        {
            Vector2 ratio = roomSize / AuthoredAreaSize;
            return Vector2.one * Mathf.Min(ratio.x, ratio.y);
        }

        // Models keep their authored 5 x 6 footprint at handoff, then shrink toward 1 x 1.
        if (hybridDiagonal)
        {
            float progress = Mathf.InverseLerp(StartingExtent, MinimumExtent, halfLength);
            roomSize = Vector2.Lerp(HybridHandoffSize, Vector2.one, progress);
        }

        return roomSize / AuthoredAreaSize;
    }
}
