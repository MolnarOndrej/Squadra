using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// Plays the menu's interface cues for moving focus, selecting, going back, opening a dialog
    /// and adjusting a volume slider.
    /// The screens and the menu navigation decide which cue an action gets; this component only plays it.
    /// </summary>
    public sealed class MenuAudio : MonoBehaviour
    {
        const double SliderTickGap = 0.075;

        [SerializeField] AudioClip hover;
        [SerializeField] AudioClip select;
        [SerializeField] AudioClip back;
        [SerializeField] MenuAudioStyle style;

        AudioSource source;
        double nextSliderTick;

        /// <summary>How many cues of each kind have played since the scene loaded. Read by play tests.</summary>
        public int HoverCount { get; private set; }
        public int SelectCount { get; private set; }
        public int BackCount { get; private set; }
        public int DialogOpenCount { get; private set; }

        public void Hover()
        {
            HoverCount++;
            if (style != null) Play(hover, style.HoverLevel);
        }

        public void Select()
        {
            SelectCount++;
            Play(select);
        }

        public void Back()
        {
            BackCount++;
            Play(back);
        }

        public void DialogOpen()
        {
            DialogOpenCount++;
            if (style != null) Play(style.DialogOpen, style.DialogOpenLevel);
        }

        public void SliderTick(float level)
        {
            double now = Time.unscaledTimeAsDouble;
            if (style == null || now < nextSliderTick) return;

            // Dragging can change the value every frame, even when the game is paused.
            nextSliderTick = now + SliderTickGap;
            Play(style.SliderTick, level);
        }

        void Awake()
        {
            if (style == null)
                Debug.LogError("Squadra: Menu Audio needs a style.", this);

            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
        }

        void Play(AudioClip clip, float level = 1f)
        {
            if (clip == null || source == null || style == null) return;
            source.PlayOneShot(clip, style.Volume * level * GameSettings.SfxVolume);
        }
    }
}
