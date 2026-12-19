using UnityEngine;

[DisallowMultipleComponent, DefaultExecutionOrder(100)]
public sealed class BoundaryModelScaler : MonoBehaviour
{
    [SerializeField] private WalkingBoundary boundary;
    [Header("跟著邊界限縮的軸")]
    [SerializeField] private bool scaleX = true;
    [SerializeField] private bool scaleY = true;
    [SerializeField] private bool scaleZ = true;
    [SerializeField] private float floorWorldHeight;
    [Min(0f), SerializeField] private float shrinkDuration = 5f;
    private Vector3 originalPosition, originalScale, fromScale, targetScale, currentScale = Vector3.one;
    private Quaternion originalRotation;
    private float elapsed;
    private bool captured;
    private Vector3 SelectAxes(Vector2 value) => new(scaleX ? value.x : 1f, scaleY ? Mathf.Min(value.x, value.y) : 1f, scaleZ ? value.y : 1f);
    private void OnEnable()
    {
        if (!captured) { originalPosition = transform.localPosition; originalScale = transform.localScale; originalRotation = transform.localRotation; captured = true; }
        currentScale = fromScale = targetScale = boundary != null && Application.isPlaying ? SelectAxes(boundary.CurrentModelScale) : Vector3.one;
        elapsed = shrinkDuration;
    }
    private void LateUpdate()
    {
        if (boundary == null || !boundary.isActiveAndEnabled) { Restore(); return; }
        Vector3 target = SelectAxes(boundary.TargetModelScale);
        if (target != targetScale) { fromScale = currentScale; targetScale = target; elapsed = 0f; }
        elapsed += Time.deltaTime;
        float fraction = shrinkDuration > 0f ? Mathf.Clamp01(elapsed / shrinkDuration) : 1f;
        currentScale = Vector3.Lerp(fromScale, targetScale, Mathf.SmoothStep(0f, 1f, fraction));
        // The model's parent is a boundary-aligned scene root; no temporary reparenting.
        Vector3 floor = boundary.transform.position; floor.y = floorWorldHeight;
        Vector3 pivot = transform.parent != null ? transform.parent.InverseTransformPoint(floor) : floor;
        transform.localPosition = pivot + Vector3.Scale(originalPosition - pivot, currentScale);
        transform.localScale = Vector3.Scale(originalScale, currentScale);
        transform.localRotation = originalRotation;
        boundary.SetModelCeilingScale(currentScale.y, boundary.transform.InverseTransformPoint(floor).y);
    }
    private void Restore()
    {
        if (!captured) return;
        transform.localPosition = originalPosition; transform.localScale = originalScale; transform.localRotation = originalRotation;
    }
    private void OnDisable() { Restore(); if (boundary != null) boundary.SetModelCeilingScale(1f); }
}
