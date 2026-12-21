using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WalkingExperience.Production;

[CustomEditor(typeof(EditableBoundary))]
public sealed class EditableBoundaryEditor : Editor
{
    int selectedWall, selectedDoor, previewStep, phasePreview;
    float previewProgress;
    bool showGrid = true, showTrigger = true, showTarget = true;
    bool previousToolsHidden;
    bool showProbe;
    Vector3 probe = new(0f, 1.6f, 0f);
    static readonly Color StartColor = new(0.35f, 1f, 0.55f);
    static readonly Color TargetColor = new(1f, 0.58f, 0.2f);
    static readonly Color DoorColor = new(0.2f, 0.85f, 1f);
    EditableBoundary Boundary => (EditableBoundary)target;
    void OnEnable() { previousToolsHidden = Tools.hidden; Tools.hidden = true; }
    void OnDisable() { Tools.hidden = previousToolsHidden; }

    public override void OnInspectorGUI()
    {
        var b = Boundary;
        EditorGUILayout.LabelField("網格與門洞編輯", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("綠：步驟起點　橘：觸發後　青：門洞　黃：0.3m 範圍。\n先選一面網格，再在 Scene 拖端點／中央方塊；門洞有位置與寬高控制柄。預覽不更改原始幾何。", MessageType.Info);
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("聚焦全部網格")) Frame();
            if (GUILayout.Button("回到初始預覽")) { previewStep = 0; previewProgress = 0; SceneView.RepaintAll(); }
        }
        var sequence = b.GetComponent<S1S2Interaction>();
        if (sequence)
        {
            int phase = EditorGUILayout.Popup("預覽階段", phasePreview, new[] { "全部", "S1 完整區域", "S2 走廊與小房間" });
            if (phase != phasePreview) { phasePreview = phase; if (phase > 0) { var ids = phase == 1 ? sequence.explorationWallIds : sequence.corridorWallIds; selectedWall = Mathf.Max(0,b.walls.FindIndex(w=>System.Array.IndexOf(ids,w.id)>=0)); } SceneView.RepaintAll(); }
        }
        showGrid = EditorGUILayout.Toggle("顯示完整網格", showGrid);
        showTrigger = EditorGUILayout.Toggle("顯示顯現範圍", showTrigger);
        showTarget = EditorGUILayout.Toggle("疊加限縮後位置", showTarget);
        bool nextProbe = EditorGUILayout.Toggle("測試頭部位置", showProbe);
        if (nextProbe != showProbe) { showProbe = nextProbe; SceneView.RepaintAll(); }
        int nextStep = EditorGUILayout.IntSlider("已完成限縮次數", previewStep, 0, b.steps.Count);
        float nextProgress = EditorGUILayout.Slider("下一次限縮預覽", previewProgress, 0f, 1f);
        if (nextStep != previewStep || nextProgress != previewProgress)
        { previewStep = nextStep; previewProgress = nextProgress; SceneView.RepaintAll(); }
        if (previewStep < b.steps.Count) EditorGUILayout.LabelField("預覽事件", b.steps[previewStep].name);
        else EditorGUILayout.LabelField("預覽事件", "全部限縮完成");
        if (Application.isPlaying)
        {
            EditorGUILayout.LabelField("執行中已完成", b.CompletedSteps.ToString());
            using (new EditorGUILayout.HorizontalScope())
            { if (GUILayout.Button("觸發下一次限縮")) b.CompleteNextStep(); if (GUILayout.Button("重設本次限縮")) b.ResetSteps(); }
        }
        if (b.walls.Count > 0)
        {
            selectedWall = Mathf.Clamp(selectedWall, 0, b.walls.Count - 1);
            selectedWall = EditorGUILayout.Popup("Scene 編輯網格", selectedWall, b.walls.Select((w, i) => $"{i + 1}. {w.name}").ToArray());
            var wall = b.walls[selectedWall];
            EditorGUILayout.LabelField("長度 / 高度", $"{wall.Length:F2}m / {wall.height:F2}m");
            if (wall.openings.Count > 0)
            {
                selectedDoor = EditorGUILayout.Popup("Scene 編輯門洞", Mathf.Clamp(selectedDoor, 0, wall.openings.Count - 1), wall.openings.Select(d => d.name).ToArray());
                var door = wall.openings[selectedDoor];
                EditorGUI.BeginChangeCheck();
                bool open = EditorGUILayout.Toggle("此門洞開啟（無網格）", door.enabled);
                bool nextScene = EditorGUILayout.Toggle("穿過此門切換下一場", door.nextScene);
                if (EditorGUI.EndChangeCheck()) { Undo.RecordObject(b, "Configure doorway"); door.enabled = open; door.nextScene = nextScene; Commit(); }
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("新增門洞"))
                { Undo.RecordObject(b, "Add boundary opening"); wall.openings.Add(new EditableBoundary.Opening { center = wall.Length * 0.5f }); selectedDoor = wall.openings.Count - 1; Commit(); }
                if (GUILayout.Button("新增本面限縮事件"))
                { Undo.RecordObject(b, "Add shrink step"); b.steps.Add(new EditableBoundary.ShrinkStep { name = wall.name + " 內縮", wallId = wall.id }); Commit(); }
            }
            foreach (var d in wall.openings)
                if (d.center - d.width * 0.5f < 0 || d.center + d.width * 0.5f > wall.Length || d.bottom + d.height > wall.height)
                    EditorGUILayout.HelpBox(d.name + " 超出網格面，請調整位置／寬高。", MessageType.Warning);
        }
        if (GUILayout.Button("新增網格面"))
        { Undo.RecordObject(b, "Add boundary wall"); b.walls.Add(new EditableBoundary.Wall { name = "網格 " + (b.walls.Count + 1) }); selectedWall = b.walls.Count - 1; Commit(); }
        if (previewStep > 0 || previewProgress > 0)
            EditorGUILayout.HelpBox("目前顯示限縮預覽。拖拉綠色控制柄仍編輯原始位置；橘色顯示累積結果。", MessageType.None);
        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, "m_Script", "steps");
        var steps = serializedObject.FindProperty("steps");
        EditorGUILayout.Space(); EditorGUILayout.LabelField("依序限縮事件", EditorStyles.boldLabel);
        for (int i = 0; i < steps.arraySize; i++)
        {
            var item = steps.GetArrayElementAtIndex(i);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.PropertyField(item.FindPropertyRelative("name"), new GUIContent($"事件 {i + 1}"));
                var id = item.FindPropertyRelative("wallId");
                int old = b.walls.FindIndex(w => w.id == id.stringValue);
                int chosen = EditorGUILayout.Popup("內縮網格面", old, b.walls.Select(w => w.name).ToArray());
                if (chosen >= 0 && chosen < b.walls.Count) id.stringValue = b.walls[chosen].id;
                EditorGUILayout.PropertyField(item.FindPropertyRelative("distance"), new GUIContent("內縮公尺"));
                if (GUILayout.Button("刪除此事件")) { steps.DeleteArrayElementAtIndex(i); break; }
            }
        }
        if (serializedObject.ApplyModifiedProperties()) SceneView.RepaintAll();
    }
    void Commit()
    {
        var b = Boundary; EditorUtility.SetDirty(b);
        if (PrefabUtility.IsPartOfPrefabInstance(b)) PrefabUtility.RecordPrefabInstancePropertyModifications(b);
        if (b.gameObject.scene.IsValid()) EditorSceneManager.MarkSceneDirty(b.gameObject.scene);
        Repaint(); SceneView.RepaintAll();
    }
    void Frame()
    {
        var b = Boundary; Bounds bounds = new(b.transform.position, Vector3.one);
        foreach (var w in b.walls) { bounds.Encapsulate(b.transform.TransformPoint(w.a)); bounds.Encapsulate(b.transform.TransformPoint(w.b + Vector3.up * w.height)); }
        SceneView.lastActiveSceneView?.Frame(bounds, false);
    }
    void OnSceneGUI()
    {
        var b = Boundary;
        int current = Application.isPlaying ? b.CompletedSteps : Mathf.Clamp(previewStep, 0, b.steps.Count);
        for (int i = 0; i < b.walls.Count; i++)
        {
            var w = b.walls[i];
            var sequence = b.GetComponent<S1S2Interaction>();
            if (sequence && phasePreview > 0 && System.Array.IndexOf(phasePreview == 1 ? sequence.explorationWallIds : sequence.corridorWallIds,w.id) < 0) continue;
            bool detail = i == selectedWall;
            Draw(w, current, 0f, detail ? StartColor : new Color(0.35f, 1f, 0.55f, 0.4f), showGrid && detail, detail);
            if (showTarget && current < b.steps.Count && !Mathf.Approximately(b.Offset(w,current),b.Offset(w,current,1f))) Draw(w, current, 1f, TargetColor, false, false);
            if (!Application.isPlaying && previewProgress > 0 && detail) Draw(w, current, previewProgress, Color.white, true, false);
            Vector3 origin = b.Origin(w, current);
            Vector3 center = origin + w.Along * w.Length * 0.5f + Vector3.up * w.height * 0.5f;
            Vector3 world = b.transform.TransformPoint(center);
            Handles.Label(world + Vector3.up * 0.15f, detail ? $"{i + 1} {w.name}" : (i+1).ToString());
            if (Handles.Button(world, b.transform.rotation, HandleUtility.GetHandleSize(world) * 0.06f, HandleUtility.GetHandleSize(world) * 0.08f, Handles.CubeHandleCap)) { selectedWall = i; selectedDoor = 0; Repaint(); }
            if (showTrigger && detail)
            {
                Handles.color = new Color(1f, 0.85f, 0.25f, 0.6f);
                Frame(w, origin + w.Inward * b.revealDistance);
                Frame(w, origin - w.Inward * b.revealDistance);
            }
            if (i != selectedWall || Application.isPlaying) continue;
            // Edit authored positions regardless of preview slider; never bake preview into data.
            Handles.color = StartColor;
            EditorGUI.BeginChangeCheck();
            Vector3 a = b.transform.InverseTransformPoint(Handles.PositionHandle(b.transform.TransformPoint(w.a), b.transform.rotation));
            Vector3 end = b.transform.InverseTransformPoint(Handles.PositionHandle(b.transform.TransformPoint(w.b), b.transform.rotation));
            Vector3 midpoint = (w.a + w.b) * 0.5f;
            Vector3 moved = b.transform.InverseTransformPoint(Handles.PositionHandle(b.transform.TransformPoint(midpoint), b.transform.rotation));
            Vector3 heightPoint = midpoint + Vector3.up * w.height;
            Vector3 heightMoved = b.transform.InverseTransformPoint(Handles.Slider(b.transform.TransformPoint(heightPoint), b.transform.up, HandleUtility.GetHandleSize(world) * 0.08f, Handles.CubeHandleCap, 0f));
            if (EditorGUI.EndChangeCheck())
            { Undo.RecordObject(b, "Move boundary wall"); Vector3 delta = moved - midpoint; w.a = a + delta; w.b = end + delta; w.b.y = w.a.y; if ((heightMoved-heightPoint).sqrMagnitude > 0.0000001f) w.height = Mathf.Max(0.1f, heightMoved.y-midpoint.y); Commit(); }
            Vector3 arrow = b.transform.TransformPoint((w.a + w.b) * 0.5f);
            if (w.Length > 0.01f) Handles.ArrowHandleCap(0, arrow, Quaternion.LookRotation(b.transform.TransformDirection(w.Inward)), 0.4f, EventType.Repaint);
            for (int j = 0; j < w.openings.Count; j++)
            {
                var d = w.openings[j];
                if (j != selectedDoor) continue;
                Vector3 p = w.a + w.Along * d.center + Vector3.up * (d.bottom + d.height * 0.5f);
                Handles.color = DoorColor;
                EditorGUI.BeginChangeCheck();
                Vector3 m = b.transform.InverseTransformPoint(Handles.PositionHandle(b.transform.TransformPoint(p), b.transform.rotation));
                Vector3 edge = p + w.Along * d.width * 0.5f;
                Vector3 edgeMoved = b.transform.InverseTransformPoint(Handles.Slider(b.transform.TransformPoint(edge), b.transform.TransformDirection(w.Along), HandleUtility.GetHandleSize(world) * 0.08f, Handles.CubeHandleCap, 0f));
                Vector3 top = p + Vector3.up * d.height * 0.5f;
                Vector3 topMoved = b.transform.InverseTransformPoint(Handles.Slider(b.transform.TransformPoint(top), b.transform.up, HandleUtility.GetHandleSize(world) * 0.08f, Handles.CubeHandleCap, 0f));
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(b, "Move boundary opening");
                    if ((m-p).sqrMagnitude > 0.0000001f) { d.center = Mathf.Clamp(Vector3.Dot(m - w.a, w.Along), 0f, w.Length); d.bottom = Mathf.Max(0f, m.y - w.a.y - d.height * 0.5f); }
                    if ((edgeMoved-edge).sqrMagnitude > 0.0000001f) d.width = Mathf.Max(0.1f, 2f * Vector3.Dot(edgeMoved - p, w.Along));
                    if ((topMoved-top).sqrMagnitude > 0.0000001f) d.height = Mathf.Max(0.1f, topMoved.y - w.a.y - d.bottom); Commit();
                }
            }
        }
        if (showProbe)
        {
            Vector3 moved = b.transform.InverseTransformPoint(Handles.PositionHandle(b.transform.TransformPoint(probe), b.transform.rotation));
            probe = moved;
            var sequence = b.GetComponent<S1S2Interaction>();
            var candidates = b.walls.Where(w => Application.isPlaying ? w.active : sequence == null || phasePreview == 0 || System.Array.IndexOf(phasePreview == 1 ? sequence.explorationWallIds : sequence.corridorWallIds,w.id) >= 0).ToArray();
            float nearest = candidates.Length == 0 ? float.PositiveInfinity : candidates.Min(w => b.PreviewDistance(w,probe,current,previewProgress));
            Handles.color = nearest <= b.revealDistance ? Color.green : Color.red;
            Vector3 world = b.transform.TransformPoint(probe);
            Handles.SphereHandleCap(0,world,Quaternion.identity,0.15f,EventType.Repaint);
            Handles.Label(world+Vector3.up*0.15f,$"測試頭部：{nearest:F3}m　"+(nearest <= b.revealDistance ? "網格顯現" : "網格隱藏"));
        }
    }
    void Draw(EditableBoundary.Wall w, int step, float progress, Color color, bool grid, bool labels)
    {
        Handles.color = color; var b = Boundary; Vector3 origin = b.Origin(w, step, progress); Frame(w, origin);
        if (grid) foreach (var line in b.Lines(w, step, progress)) Handles.DrawLine(b.transform.TransformPoint(line.a), b.transform.TransformPoint(line.b));
        foreach (var d in w.openings)
        {
            Vector3 start = origin + w.Along * (d.center - d.width * 0.5f) + Vector3.up * d.bottom;
            Handles.color = d.enabled ? DoorColor : Color.gray;
            Quad(start, start + w.Along * d.width, start + w.Along * d.width + Vector3.up * d.height, start + Vector3.up * d.height);
            if (labels) Handles.Label(b.transform.TransformPoint(start + Vector3.up * d.height), $"{d.name} {d.width:F2}×{d.height:F2}m" + (d.enabled ? "" : "（封閉）"));
        }
    }
    void Frame(EditableBoundary.Wall w, Vector3 a) => Quad(a, a + w.Along * w.Length, a + w.Along * w.Length + Vector3.up * w.height, a + Vector3.up * w.height);
    void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    { var t = Boundary.transform; Handles.DrawAAPolyLine(2f, t.TransformPoint(a), t.TransformPoint(b), t.TransformPoint(c), t.TransformPoint(d), t.TransformPoint(a)); }
}
