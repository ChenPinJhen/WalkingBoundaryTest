using UnityEngine;

namespace WalkingExperience.Production
{
    [DefaultExecutionOrder(300)]
    public sealed class S1S2Audio : MonoBehaviour
    {
        public S1S2Interaction interaction;
        public AudioSource butterflySource;
        public AudioSource metroSource;
        [Tooltip("每面網格從隱藏變成顯示時播放一次，沿用此音源的 Clip、音量與 Mixer。")]
        public AudioSource boundarySource;
        [Header("D4 開完後切換背景")]
        public ButterflyDoorGate d4Gate;
        public AudioSource s1Background;
        public AudioSource s2Background;
        public bool S2BackgroundStarted { get; private set; }
        [Min(0.01f)] public float butterflyFadeSeconds = 0.08f;
        public bool MetroStarted { get; private set; }
        float butterflyGain;
        bool started, paused;
        EditableBoundary subscribedBoundary;
        void OnEnable()
        {
            MetroStarted = started = paused = false;
            S2BackgroundStarted=false;
            if(s2Background)s2Background.Stop();
            if(s1Background&&s1Background.isActiveAndEnabled&&!s1Background.isPlaying)s1Background.Play();
            if(d4Gate)d4Gate.Opened+=SwitchBackground;
            if (butterflySource) { butterflyGain = butterflySource.volume; butterflySource.Stop(); butterflySource.volume = 0f; }
            if (boundarySource) boundarySource.Stop();
            subscribedBoundary = interaction ? interaction.boundary : null;
            if (subscribedBoundary) subscribedBoundary.GridRevealed += PlayBoundary;
            if(interaction && interaction.d2DoorGrid)interaction.d2DoorGrid.Revealed+=PlayDoorGrid;
            StartMetro();
        }
        void SwitchBackground()
        {
            if(S2BackgroundStarted)return;
            if(s1Background)s1Background.Stop();
            if(s2Background&&s2Background.isActiveAndEnabled&&s2Background.clip)
            {s2Background.Play();S2BackgroundStarted=true;}
        }
        void StartMetro()
        {
            if (MetroStarted || !metroSource || !metroSource.isActiveAndEnabled || !metroSource.clip) return;
            if (!metroSource.isPlaying) metroSource.Play();
            MetroStarted = true;
        }
        void PlayDoorGrid(S3GridPlane grid)=>PlayBoundary(grid.name);
        void PlayBoundary(string wallId)
        {
            if (boundarySource && boundarySource.isActiveAndEnabled && boundarySource.clip)
                boundarySource.PlayOneShot(boundarySource.clip);
        }
        void LateUpdate()
        {
            StartMetro();
            if (!interaction) return;
            if (!butterflySource) return;
            bool moving = interaction.IsTravelling;
            if (moving && !butterflySource.isPlaying)
            {
                if (started && paused) butterflySource.UnPause(); else { butterflySource.Play(); started = true; }
                paused = false;
            }
            butterflySource.volume = Mathf.MoveTowards(butterflySource.volume, moving ? butterflyGain : 0f,
                butterflyGain * Time.unscaledDeltaTime / Mathf.Max(0.01f, butterflyFadeSeconds));
            if (!moving && started && !paused && butterflySource.volume <= 0.0001f)
            { butterflySource.Pause(); paused = true; }
        }
        void OnDisable()
        {
            if(d4Gate)d4Gate.Opened-=SwitchBackground;
            if(s1Background)s1Background.Stop();
            if(s2Background)s2Background.Stop();
            if (subscribedBoundary) subscribedBoundary.GridRevealed -= PlayBoundary;
            if(interaction && interaction.d2DoorGrid)interaction.d2DoorGrid.Revealed-=PlayDoorGrid;
            subscribedBoundary = null;
            if (boundarySource) boundarySource.Stop();
            if (butterflySource) { butterflySource.Stop(); butterflySource.volume = butterflyGain; }
            if (metroSource) metroSource.Stop();
        }
    }
}
