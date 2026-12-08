using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
public sealed class BoundaryModelScaler : MonoBehaviour
{
    [SerializeField] private WalkingBoundary boundary;
    [Header("縮放軸")]
    [SerializeField] private bool scaleX = true;
    [Tooltip("高度使用邊界 X、Z 倍率中較小的值。")]
    [SerializeField] private bool scaleY = true;
    [SerializeField] private bool scaleZ = true;
    [Tooltip("地板固定的世界 Y 高度。場景地面在 Y = 0 時保持預設值。")]
    [SerializeField] private float floorWorldHeight;

    [Header("模型收縮動畫")]
    [Tooltip("觸發收縮後，模型縮到新尺寸需要的秒數。")]
    [Min(0f), SerializeField] private float shrinkDuration = 1.5f;

    private Transform scaleFrame;
    private Vector3 animationStartScale;
    private Vector3 animationTargetScale;
    private float animationElapsed;
    private Transform originalParent;
    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private Vector3 originalScale;
    private int originalSiblingIndex;

    private void LateUpdate()
    {
        if (boundary == null || !boundary.isActiveAndEnabled)
        {
            RestoreModel();
            return;
        }

        Vector3 floor = boundary.transform.position;
        floor.y = floorWorldHeight;
        float localFloorHeight = boundary.transform.InverseTransformPoint(floor).y;
        if (scaleFrame == null)
        {
            AttachModel(localFloorHeight);
            scaleFrame.localScale = SelectAxes(boundary.CurrentModelScale);
            animationStartScale = animationTargetScale = scaleFrame.localScale;
            animationElapsed = shrinkDuration;
        }

        var area = boundary.CurrentArea;
        Quaternion rotation = boundary.ModelRotation;
        Vector3 pivot = area.center;
        pivot.y = localFloorHeight;
        scaleFrame.SetLocalPositionAndRotation(pivot, rotation);
        Vector3 target = SelectAxes(boundary.TargetModelScale);
        if (target != animationTargetScale)
        {
            animationStartScale = scaleFrame.localScale;
            animationTargetScale = target;
            animationElapsed = 0f;
        }

        animationElapsed += Time.deltaTime;
        float progress = shrinkDuration > 0f ? Mathf.Clamp01(animationElapsed / shrinkDuration) : 1f;
        scaleFrame.localScale = Vector3.Lerp(animationStartScale, animationTargetScale,
            Mathf.SmoothStep(0f, 1f, progress));
        boundary.SetModelCeilingScale(scaleFrame.localScale.y, localFloorHeight);
    }

    private Vector3 SelectAxes(Vector2 scale) => new(
        scaleX ? scale.x : 1f,
        scaleY ? Mathf.Min(scale.x, scale.y) : 1f,
        scaleZ ? scale.y : 1f);

    private void AttachModel(float localFloorHeight)
    {
        originalParent = transform.parent;
        originalPosition = transform.localPosition;
        originalRotation = transform.localRotation;
        originalScale = transform.localScale;
        originalSiblingIndex = transform.GetSiblingIndex();

        scaleFrame = new GameObject("Boundary Model Scale").transform;
        scaleFrame.SetParent(boundary.transform, false);
        scaleFrame.localPosition = Vector3.up * localFloorHeight;
        transform.SetParent(scaleFrame, true);
    }

    private void OnDisable()
    {
        if (boundary != null)
            boundary.SetModelCeilingScale(1f);

        // Unity cannot reparent a child while deactivating its hierarchy.
        if (gameObject.activeInHierarchy)
            RestoreModel();
    }

    private void RestoreModel()
    {
        if (scaleFrame == null)
            return;

        Transform previousFrame = scaleFrame;
        scaleFrame = null;
        transform.SetParent(originalParent, false);
        transform.SetLocalPositionAndRotation(originalPosition, originalRotation);
        transform.localScale = originalScale;
        transform.SetSiblingIndex(originalSiblingIndex);
        Destroy(previousFrame.gameObject);
    }
}
