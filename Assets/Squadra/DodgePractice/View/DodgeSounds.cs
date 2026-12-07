using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// Dodge Practice's sounds: one as each manoeuvre begins, a soft tick for a press that starts none, one when
    /// an Orb is earned, and one each for a safe dodge, a last-call near miss and a hit. The scene's placeholders are takes of the battlefield's effects. While practice is paused
    /// every sound holds where it is and none starts; levels follow the Sound Effects setting as it is now.
    /// </summary>
    public sealed class DodgeSounds : MonoBehaviour
    {
        const int VoiceCount = 8;

        [SerializeField, Range(0f, 1f)] float volume = 0.85f;
        [Tooltip("Played once as each manoeuvre begins.")]
        [SerializeField] SoundCue manoeuvre = new SoundCue(0.35f, 0.06f);
        [Tooltip("Pitch of the manoeuvre sound: its takes are longer sweeps, played faster.")]
        [SerializeField, Range(0.5f, 3f)] float manoeuvrePitch = 1.6f;
        [Tooltip("Played when a press is dropped: too early in a move to wait for it, or replaced while waiting.")]
        [SerializeField] SoundCue dropped = new SoundCue(0.3f, 0.05f);
        [Tooltip("Played once when an Orb is earned.")]
        [SerializeField] SoundCue orb = new SoundCue(0.7f, 0f);
        [Tooltip("Played when a threat misses the Dart.")]
        [SerializeField] SoundCue dodge = new SoundCue(0.25f, 0.1f);
        [Tooltip("Played when a threat is dodged in its last call, a near miss, instead of the dodge sound.")]
        [SerializeField] SoundCue nearMiss = new SoundCue(0.45f, 0.05f);
        [Tooltip("Pitch of the near-miss sound: lower and longer than a dodge's, a whoosh.")]
        [SerializeField, Range(0.3f, 2f)] float nearMissPitch = 0.6f;
        [Tooltip("Played when a threat hits the Dart.")]
        [SerializeField] SoundCue hit = new SoundCue(0.55f, 0.08f);

        AudioSource[] voices;
        float[] gains;
        int nextVoice;
        bool paused;

        /// <summary>How many manoeuvre sounds have started, for checks.</summary>
        public int ManoeuvreCount { get; private set; }

        /// <summary>How many Orb sounds have started, for checks.</summary>
        public int OrbCount { get; private set; }

        /// <summary>How many dropped-press ticks have started, for checks.</summary>
        public int DroppedCount { get; private set; }

        public void Manoeuvre()
        {
            ManoeuvreCount++;
            Play(manoeuvre, manoeuvrePitch);
        }

        public void Dropped()
        {
            DroppedCount++;
            Play(dropped, 1f);
        }

        public void OrbEarned()
        {
            OrbCount++;
            Play(orb, 1f);
        }

        public void Dodged() => Play(dodge, 1f);

        public void NearMiss() => Play(nearMiss, nearMissPitch);

        public void Hit() => Play(hit, 1f);

        /// <summary>Holds every sound while paused, and lets them carry on afterwards.</summary>
        public void SetPaused(bool value)
        {
            if (value == paused || voices == null) return;

            paused = value;
            foreach (AudioSource voice in voices)
            {
                if (value) voice.Pause();
                else voice.UnPause();
            }
        }

        void Awake()
        {
            voices = new AudioSource[VoiceCount];
            gains = new float[VoiceCount];
            for (int i = 0; i < voices.Length; i++)
            {
                AudioSource voice = gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 0f;
                voice.dopplerLevel = 0f;
                voices[i] = voice;
            }
        }

        void Update()
        {
            if (paused) return;

            float sfx = GameSettings.SfxVolume;
            for (int i = 0; i < voices.Length; i++)
                voices[i].volume = gains[i] * sfx;
        }

        void Play(SoundCue cue, float pitch)
        {
            if (paused || voices == null) return;

            AudioClip clip = cue.Next();
            if (clip == null) return;

            // The next voice in turn: a sound still playing there is cut off.
            int index = nextVoice;
            nextVoice = (nextVoice + 1) % voices.Length;
            AudioSource voice = voices[index];
            gains[index] = volume * cue.Volume * Random.Range(0.9f, 1f);
            voice.clip = clip;
            voice.volume = gains[index] * GameSettings.SfxVolume;
            voice.pitch = pitch * (1f + Random.Range(-cue.PitchJitter, cue.PitchJitter));
            voice.Play();
        }
    }
}
