using UnityEngine;

[DisallowMultipleComponent]
public sealed class BoundarySceneSequence : MonoBehaviour
{
    [SerializeField] private WalkingBoundary boundary;
    [Tooltip("順序：自由探索、S3_長廊、s3_長廊u字、s3_粉色房間、美援大樓。")]
    [SerializeField] private GameObject[] models = new GameObject[5];
    [SerializeField] private bool autoSwitchWithShrink = true;
    [Range(0f, 1f), SerializeField] private float uCorridorAt = 0.33f;
    [Range(0f, 1f), SerializeField] private float pinkRoomAt = 0.66f;
    [Range(0f, 1f), SerializeField] private float buildingAt = 1f;
    [SerializeField, HideInInspector] private int currentModel;
    public int CurrentModel => currentModel;
    public bool Automatic => autoSwitchWithShrink;
    public GameObject[] Models => models;
    private void OnEnable() { if (Application.isPlaying) Update(); else Apply(); }
    private void Update()
    {
        if (!autoSwitchWithShrink || boundary == null) return;
        float progress = boundary.ShrinkProgress;
        int next = boundary.IsExploring ? 0 : progress >= buildingAt ? 4 : progress >= pinkRoomAt ? 3 : progress >= uCorridorAt ? 2 : 1;
        if (currentModel != next) { currentModel = next; Apply(); }
        else if (models.Length > currentModel && models[currentModel] != null && !models[currentModel].activeSelf) Apply();
    }
    public void SelectModel(int index)
    {
        if (index < 0 || index >= models.Length || models[index] == null) return;
        autoSwitchWithShrink = false; currentModel = index; Apply();
    }
    // Edit-time preview preserves the automatic sequence used when Play starts.
    public void PreviewModel(int index)
    {
        if (index < 0 || index >= models.Length || models[index] == null) return;
        currentModel = index;
        Apply();
    }
    public void ResumeAutomatic() { autoSwitchWithShrink = true; if (Application.isPlaying) Update(); }
    private void Apply()
    {
        for (int i = 0; i < models.Length; i++) if (models[i] != null && models[i].activeSelf != (i == currentModel)) models[i].SetActive(i == currentModel);
    }
}
