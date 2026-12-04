using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// Plays the menu's interface cues: one when the pointer enters a button or a keyboard move reaches a
    /// control, one when a button or tab is activated or the map page changes, and a different one for
    /// going back or cancelling a dialog.
    /// The screens and the menu navigation decide which cue an action gets; this component only plays it.
    /// </summary>
    public sealed class MenuAudio : MonoBehaviour
    {
        [SerializeField] AudioClip hover;
        [SerializeField] AudioClip select;
        [SerializeField] AudioClip back;
        [SerializeField] MenuAudioStyle style;

        AudioSource source;

        /// <summary>How many cues of each kind have played since the scene loaded. Read by play tests.</summary>
        public int HoverCount { get; private set; }
        public int SelectCount { get; private set; }
        public int BackCount { get; private set; }

        public void Hover()
        {
            HoverCount++;
            Play(hover, isHover: true);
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

        void Awake()
        {
            if (style == null)
                Debug.LogError("Squadra: Menu Audio needs a style.", this);

            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
        }

        void Play(AudioClip clip, bool isHover = false)
        {
            if (clip == null || source == null || style == null) return;
            float level = isHover ? style.HoverLevel : 1f;
            source.PlayOneShot(clip, style.Volume * level * GameSettings.SfxVolume);
        }
    }
}
