using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WalkingExperience.Production
{
    public sealed class ProductionSceneFlow : MonoBehaviour
    {
        [Serializable] public sealed class Chapter { public string name; public string scenePath; }
        public Transform headset;
        public Renderer fadeScreen;
        public Chapter[] chapters = Array.Empty<Chapter>();
        [Range(0.05f, 1f)] public float fadeSeconds = 0.25f;
        public bool preloadNext = true;
        public int CurrentIndex { get; private set; } = -1;
        public bool Busy { get; private set; }
        public int ReadyNextIndex { get; private set; } = -1;
        public string LastError { get; private set; }
        public bool LastSwitchWasPreloaded { get; private set; }
        public double LastActivationMilliseconds { get; private set; }
        public float LastTransitionSeconds { get; private set; }
        public float MaximumTransitionFrameMilliseconds { get; private set; }
        readonly Dictionary<int, ProductionStage> loaded = new();
        public ProductionStage ActiveStage => loaded.TryGetValue(CurrentIndex,out var stage)?stage:null;
        bool loading;
        MaterialPropertyBlock fadeBlock;
        float fade;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        void Awake() { fadeBlock = new MaterialPropertyBlock(); SetFade(1f); }
        IEnumerator Start() { if (chapters.Length > 0) yield return Switch(0); }
        void Update() { if (Busy) MaximumTransitionFrameMilliseconds = Mathf.Max(MaximumTransitionFrameMilliseconds, Time.unscaledDeltaTime * 1000f); }
        public bool GoTo(int index)
        {
            if (Busy || index < 0 || index >= chapters.Length || index == CurrentIndex) return false;
            StartCoroutine(Switch(index)); return true;
        }
        public void NextScene() { GoTo(CurrentIndex + 1); }
        public bool GoToClosedDoorStage(int index,Transform doorAnchor,Transform guide)
        {
            if(Busy||!doorAnchor||index<0||index>=chapters.Length||index==CurrentIndex)return false;
            StartCoroutine(Switch(index,true,doorAnchor.position,doorAnchor.rotation,guide?guide.position:Vector3.zero,guide?guide.rotation:Quaternion.identity,guide));return true;
        }
        void SetFade(float value)
        {
            fade = value;
            if (!fadeScreen) return;
            fadeScreen.enabled = value > 0.001f;
            fadeBlock.SetColor(BaseColor, new Color(0f, 0f, 0f, value)); fadeScreen.SetPropertyBlock(fadeBlock);
        }
        IEnumerator FadeTo(float target)
        {
            float start = fade, elapsed = 0f;
            while (elapsed < fadeSeconds)
            { elapsed += Time.unscaledDeltaTime; SetFade(Mathf.Lerp(start, target, Mathf.Clamp01(elapsed / Mathf.Max(0.01f, fadeSeconds)))); yield return null; }
            SetFade(target);
        }
        IEnumerator Load(int index)
        {
            if (loaded.TryGetValue(index, out var cached) && cached) yield break;
            loading = true;
            Scene scene = SceneManager.GetSceneByPath(chapters[index].scenePath);
            if (!scene.isLoaded)
            {
                AsyncOperation operation = null;
                try { operation = SceneManager.LoadSceneAsync(chapters[index].scenePath, LoadSceneMode.Additive); }
                catch (Exception e) { LastError = e.Message; }
                if (operation == null) { loading = false; yield break; }
                yield return operation;
                scene = SceneManager.GetSceneByPath(chapters[index].scenePath);
            }
            ProductionStage stage = null;
            if (scene.IsValid() && scene.isLoaded)
                foreach (var root in scene.GetRootGameObjects()) if (root.TryGetComponent(out ProductionStage found)) { stage = found; break; }
            if (!stage) { LastError = "內容場景缺少 ProductionStage：" + chapters[index].scenePath; loading = false; yield break; }
            stage.Hide(); stage.Prepare(this); loaded[index] = stage; loading = false;
        }
        IEnumerator Remove(int index)
        {
            if (!loaded.TryGetValue(index, out var stage)) yield break;
            loaded.Remove(index);
            if (stage) { stage.Hide(); var operation = SceneManager.UnloadSceneAsync(stage.gameObject.scene); if (operation != null) yield return operation; }
        }
        IEnumerator Switch(int index,bool closedDoor=false,Vector3 doorPosition=default,Quaternion doorRotation=default,Vector3 guidePosition=default,Quaternion guideRotation=default,bool hasGuide=false)
        {
            Busy = true; LastError = null; MaximumTransitionFrameMilliseconds = 0f;
            float started = Time.realtimeSinceStartup;
            LastSwitchWasPreloaded = loaded.ContainsKey(index);
            if(!closedDoor)yield return FadeTo(1f);
            while (loading) yield return null;
            var stale = new List<int>(loaded.Keys);
            foreach (int key in stale) if (key != CurrentIndex && key != index) yield return Remove(key);
            yield return Load(index);
            if (!loaded.TryGetValue(index, out var next) || !next)
            { Busy = false; yield return FadeTo(0f); yield break; }
            int previous = CurrentIndex;
            if (loaded.TryGetValue(previous, out var old) && old) old.Hide();
            var clock = System.Diagnostics.Stopwatch.StartNew();
            if(closedDoor)
            {
                next.ShowAtDoor(doorPosition,doorRotation);
                var s3=next.GetComponentInChildren<S3Experience>();if(s3&&hasGuide)s3.AdoptButterflyPose(guidePosition,guideRotation);
            }
            else next.Show(headset);
            clock.Stop(); LastActivationMilliseconds = clock.Elapsed.TotalMilliseconds;
            CurrentIndex = index; ReadyNextIndex = -1;
            yield return null;
            if (previous >= 0 && previous != index) yield return Remove(previous);
            // Asset release happens while the view is covered, never during visible walking.
            if (previous >= 0&&!closedDoor) yield return Resources.UnloadUnusedAssets();
            if(!closedDoor)yield return FadeTo(0f);
            LastTransitionSeconds = Time.realtimeSinceStartup - started; Busy = false;
            if (preloadNext && index + 1 < chapters.Length) StartCoroutine(Preload(index + 1));
        }
        internal void EnterAlignedRoom(int index)
        {
            if(Busy || !loaded.TryGetValue(index,out var stage)||!stage.content.activeSelf)return;
            StartCoroutine(CommitRoom(index,stage));
        }
        IEnumerator CommitRoom(int index,ProductionStage stage)
        {
            Busy=true;
            int old=CurrentIndex;
            CurrentIndex=index;
            ReadyNextIndex=-1;
            loaded[old].Hide();
            stage.Show(null);
            yield return Remove(old);
            Busy=false;
            if(preloadNext && index+1<chapters.Length)StartCoroutine(Preload(index+1));
        }
        internal ProductionStage EntranceStage(int index)
        {
            if(Busy||index!=CurrentIndex+1||index>=chapters.Length)return null;
            if(loaded.TryGetValue(index,out var next))return next;
            if(!loading && LastError==null)StartCoroutine(Load(index));
            return null;
        }
        IEnumerator Preload(int index)
        {
            yield return null;
            // A manual request may have begun in the frame between finishing and preloading.
            if (Busy || CurrentIndex + 1 != index) yield break;
            yield return Load(index);
            if (loaded.ContainsKey(index) && CurrentIndex + 1 == index) ReadyNextIndex = index;
        }
    }
}
