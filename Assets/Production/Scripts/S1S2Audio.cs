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
        [Min(0.01f)] public float butterflyFadeSeconds = 0.08f;
        public bool MetroStarted { get; private set; }
        float butterflyGain;
        bool started, paused;
        EditableBoundary subscribedBoundary;
        void OnEnable()
        {
            MetroStarted = started = paused = false;
            if (butterflySource) { butterflyGain = butterflySource.volume; butterflySource.Stop(); butterflySource.volume = 0f; }
            if (boundarySource) boundarySource.Stop();
            subscribedBoundary = interaction ? interaction.boundary : null;
            if (subscribedBoundary) subscribedBoundary.GridRevealed += PlayBoundary;
            StartMetro();
        }
        void StartMetro()
        {
            if (MetroStarted || !metroSource || !metroSource.isActiveAndEnabled || !metroSource.clip) return;
            if (!metroSource.isPlaying) metroSource.Play();
            MetroStarted = true;
        }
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
            if (subscribedBoundary) subscribedBoundary.GridRevealed -= PlayBoundary;
            subscribedBoundary = null;
            if (boundarySource) boundarySource.Stop();
            if (butterflySource) { butterflySource.Stop(); butterflySource.volume = butterflyGain; }
            if (metroSource) metroSource.Stop();
        }
    }
}
