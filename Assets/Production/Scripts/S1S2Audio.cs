using UnityEngine;

namespace WalkingExperience.Production
{
    [DefaultExecutionOrder(300)]
    public sealed class S1S2Audio : MonoBehaviour
    {
        public S1S2Interaction interaction;
        public AudioSource butterflySource;
        public AudioSource metroSource;
        [Min(0.01f)] public float butterflyFadeSeconds = 0.08f;
        public bool MetroStarted { get; private set; }
        float butterflyGain;
        bool started, paused;
        void OnEnable()
        {
            MetroStarted = started = paused = false;
            if (butterflySource) { butterflyGain = butterflySource.volume; butterflySource.Stop(); butterflySource.volume = 0f; }
            if (metroSource) metroSource.Stop();
        }
        void LateUpdate()
        {
            if (!interaction) return;
            if (!MetroStarted && interaction.Contacts >= 2 && metroSource && metroSource.gameObject.activeInHierarchy)
            { metroSource.Play(); MetroStarted = true; }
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
            if (butterflySource) { butterflySource.Stop(); butterflySource.volume = butterflyGain; }
            if (metroSource) metroSource.Stop();
        }
    }
}
