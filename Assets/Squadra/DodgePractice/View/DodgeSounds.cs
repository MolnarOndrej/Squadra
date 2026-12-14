using Squadra.DodgePractice;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// Dodge Practice's sounds: one as each manoeuvre begins, a soft tick for a press that starts none, one when
    /// an Orb is earned, one each for a safe dodge, a last-call near miss and a hit, and one as the streak reaches a
    /// milestone or beats the session's best. The scene's placeholders
    /// are takes of the battlefield's effects. While practice is paused
    /// every sound holds where it is and none starts; levels follow the Sound Effects setting as it is now.
    ///
    /// Sounds are placed by lane: a threat from the left is heard on the left and one from the right on the right,
    /// those from ahead and below in the middle. A dodged shot sweeps across to the other side as it passes, a hit
    /// leans half way to its side, and a manoeuvre leans a little toward the side the Dart moves to.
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
        [Tooltip("Played as the streak reaches a milestone or beats the session's best.")]
        [SerializeField] SoundCue milestone = new SoundCue(0.6f, 0f);
        [Tooltip("Pitch of the milestone sound.")]
        [SerializeField, Range(0.5f, 3f)] float milestonePitch = 1.25f;

        [Header("Stereo")]
        [Tooltip("How far to the side a sound from a side lane is heard: 0 in the middle, 1 all the way.")]
        [SerializeField, Range(0f, 1f)] float laneWidth = 0.8f;
        [Tooltip("How far a manoeuvre's sound leans toward the side the Dart moves to.")]
        [SerializeField, Range(0f, 1f)] float manoeuvreLean = 0.3f;
        [Tooltip("Seconds a dodged shot's sound takes to sweep across to the other side.")]
        [SerializeField] float sweepSeconds = 0.3f;

        AudioSource[] voices;
        float[] gains;
        float[] sweepFrom;
        float[] sweepTo;
        float[] sweepTime;
        int nextVoice;
        bool paused;

        /// <summary>How many manoeuvre sounds have started, for checks.</summary>
        public int ManoeuvreCount { get; private set; }

        /// <summary>How many Orb sounds have started, for checks.</summary>
        public int OrbCount { get; private set; }

        /// <summary>How many dropped-press ticks have started, for checks.</summary>
        public int DroppedCount { get; private set; }

        public void Manoeuvre(DodgeManoeuvre move)
        {
            ManoeuvreCount++;
            float pan = move == DodgeManoeuvre.RollLeft ? -manoeuvreLean : move == DodgeManoeuvre.RollRight ? manoeuvreLean : 0f;
            Play(manoeuvre, manoeuvrePitch, pan, pan);
        }

        public void Dropped()
        {
            DroppedCount++;
            Play(dropped, 1f, 0f, 0f);
        }

        public void OrbEarned()
        {
            OrbCount++;
            Play(orb, 1f, 0f, 0f);
        }

        public void Dodged(DodgeLane lane) => Play(dodge, 1f, PanOf(lane), -PanOf(lane));

        public void NearMiss(DodgeLane lane) => Play(nearMiss, nearMissPitch, PanOf(lane), -PanOf(lane));

        public void Hit(DodgeLane lane) => Play(hit, 1f, 0.5f * PanOf(lane), 0.5f * PanOf(lane));

        public void Milestone() => Play(milestone, milestonePitch, 0f, 0f);

        float PanOf(DodgeLane lane)
        {
            switch (lane)
            {
                case DodgeLane.Left: return -laneWidth;
                case DodgeLane.Right: return laneWidth;
                default: return 0f;
            }
        }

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
            sweepFrom = new float[VoiceCount];
            sweepTo = new float[VoiceCount];
            sweepTime = new float[VoiceCount];
            for (int i = 0; i < voices.Length; i++)
                voices[i] = AddVoice();
        }

        AudioSource AddVoice()
        {
            AudioSource voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0f;
            voice.dopplerLevel = 0f;
            return voice;
        }

        void Update()
        {
            if (paused) return;

            float sfx = GameSettings.SfxVolume;
            float step = Time.unscaledDeltaTime;
            for (int i = 0; i < voices.Length; i++)
            {
                voices[i].volume = gains[i] * sfx;
                sweepTime[i] += step;
                float t = sweepSeconds > 0f ? Mathf.Clamp01(sweepTime[i] / sweepSeconds) : 1f;
                voices[i].panStereo = Mathf.Lerp(sweepFrom[i], sweepTo[i], Mathf.SmoothStep(0f, 1f, t));
            }
        }

        // Plays a take, its place in the stereo field sweeping from one pan to the other.
        void Play(SoundCue cue, float pitch, float panFrom, float panTo)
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
            voice.panStereo = panFrom;
            sweepFrom[index] = panFrom;
            sweepTo[index] = panTo;
            sweepTime[index] = 0f;
            voice.Play();
        }
    }
}
