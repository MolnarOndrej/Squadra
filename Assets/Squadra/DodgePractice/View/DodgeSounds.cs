using Squadra.DodgePractice;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// Dodge Practice's sounds: one as each manoeuvre begins, a soft tick for a press that starts none, one when
    /// an Orb is earned, one each for a safe dodge, a last-call near miss and a hit, one as the streak reaches a
    /// milestone or beats the session's best, a rising sweep as a rush comes and a chord as it is cleared. A hit
    /// layers its explosion with the shield's impact and a low thump, a near miss its whoosh with a shimmer, and a
    /// milestone its chime with a run of notes. Some are takes of the battlefield's effects and menus, the rest the
    /// drill's own, synthesized in the editor.
    ///
    /// The Dart's engine hums throughout, higher as the world's pace rises and a little more in a rush; it sinks as
    /// the drill slows for a last-call dodge and further while it stands still for a hit. The music is a little
    /// muffled at the start of a run and opens up as the streak grows, fully from a long enough streak and through
    /// every rush; a hit muffles it for a moment. While practice is paused every sound holds where it is and none
    /// starts; levels follow the Sound Effects setting as it is now.
    ///
    /// Sounds are placed by lane: a threat from the left is heard on the left and one from the right on the right,
    /// those from ahead and below in the middle. A dodged shot sweeps across to the other side as it passes, a hit
    /// leans half way to its side, and a manoeuvre leans a little toward the side the Dart moves to.
    /// </summary>
    public sealed class DodgeSounds : MonoBehaviour
    {
        const int VoiceCount = 14;
        // Real seconds the engine's pitch takes to follow the pace and the drill's rate.
        const float EnginePitchSeconds = 0.06f;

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
        [Tooltip("Played as a rush is announced: a rising sweep.")]
        [SerializeField] SoundCue rushRiser = new SoundCue(0.5f, 0f);
        [Tooltip("Played as a rush is cleared: a bright chord.")]
        [SerializeField] SoundCue rushCleared = new SoundCue(0.55f, 0f);

        [Header("Layers")]
        [Tooltip("Layered over a hit: the shield's impact.")]
        [SerializeField] SoundCue shieldImpact = new SoundCue(0.45f, 0.06f);
        [Tooltip("Layered over a hit: a low thump.")]
        [SerializeField] SoundCue hitThump = new SoundCue(0.6f, 0.05f);
        [Tooltip("Layered over a near miss: a bright shimmer.")]
        [SerializeField] SoundCue shimmer = new SoundCue(0.3f, 0.03f);
        [Tooltip("Layered over the milestone's chime: a quick run of notes.")]
        [SerializeField] SoundCue milestoneRun = new SoundCue(0.4f, 0f);

        [Header("Engine")]
        [Tooltip("The Dart's engine hum: a loop.")]
        [SerializeField] AudioClip engineHum;
        [SerializeField, Range(0f, 1f)] float engineVolume = 0.22f;
        [Tooltip("How much higher the hum plays for each step of the world's pace above the base: 0.3 is 30 % higher at twice the base pace.")]
        [SerializeField, Range(0f, 1f)] float enginePitchPerPace = 0.3f;
        [Tooltip("How much higher and louder the hum is at the height of a rush.")]
        [SerializeField, Range(0f, 1f)] float engineRush = 0.12f;
        [Tooltip("How far the hum's pitch sinks while the drill stands still, as for a hit, from 0 for not at all to 1 for all the way.")]
        [SerializeField, Range(0f, 0.9f)] float engineSink = 0.5f;

        [Header("Music")]
        [Tooltip("How muffled the music is with no streak, from 0 for open to 1 for as dull as it gets; it opens up as the streak grows.")]
        [SerializeField, Range(0f, 1f)] float musicMuffle = 0.35f;
        [Tooltip("The streak from which the music plays fully open.")]
        [SerializeField] int musicOpenStreak = 20;
        [Tooltip("How muffled the music goes as a hit lands, easing back.")]
        [SerializeField, Range(0f, 1f)] float hitMuffle = 0.75f;
        [Tooltip("Seconds of the drill the music takes to come back from a hit's muffling, or to follow the streak all the way.")]
        [SerializeField] float musicEaseSeconds = 1.2f;

        [Header("Stereo")]
        [Tooltip("How far to the side a sound from a side lane is heard: 0 in the middle, 1 all the way.")]
        [SerializeField, Range(0f, 1f)] float laneWidth = 0.8f;
        [Tooltip("How far a manoeuvre's sound leans toward the side the Dart moves to.")]
        [SerializeField, Range(0f, 1f)] float manoeuvreLean = 0.3f;
        [Tooltip("Seconds a dodged shot's sound takes to sweep across to the other side.")]
        [SerializeField] float sweepSeconds = 0.3f;

        AudioSource[] voices;
        AudioSource engine;
        float enginePitch = 1f;
        float muffled;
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

        public void NearMiss(DodgeLane lane)
        {
            Play(nearMiss, nearMissPitch, PanOf(lane), -PanOf(lane));
            Play(shimmer, 1f, 0f, 0f);
        }

        public void Hit(DodgeLane lane)
        {
            float pan = 0.5f * PanOf(lane);
            Play(hit, 1f, pan, pan);
            Play(shieldImpact, 1f, pan, pan);
            Play(hitThump, 1f, 0f, 0f);
            muffled = Mathf.Max(muffled, hitMuffle);
        }

        public void Milestone()
        {
            Play(milestone, milestonePitch, 0f, 0f);
            Play(milestoneRun, 1f, 0f, 0f);
        }

        public void RushStarting() => Play(rushRiser, 1f, 0f, 0f);

        public void RushCleared() => Play(rushCleared, 1f, 0f, 0f);

        /// <summary>
        /// Moves the drill's lasting sounds on through <paramref name="deltaTime"/> seconds of the drill. The engine
        /// hums at the world's <paramref name="pace"/>, higher by how far into a rush's look the drill is,
        /// <paramref name="rush"/>, and sinks as the drill's <paramref name="rate"/> falls below 1. The music opens
        /// up with the run's <paramref name="streak"/> and through a rush.
        /// </summary>
        public void Flow(float deltaTime, float rate, float pace, float rush, int streak)
        {
            if (paused || voices == null) return;

            if (engineHum != null)
            {
                if (!engine.isPlaying)
                {
                    engine.clip = engineHum;
                    engine.Play();
                }

                // Eased on real time, so the hit's moment standing still bends the pitch rather than jumping it.
                float lift = enginePitchPerPace * Mathf.Max(0f, pace - 1f) + engineRush * rush;
                float pitch = (1f + lift) * (1f - engineSink * (1f - Mathf.Clamp01(rate)));
                enginePitch = Mathf.Lerp(enginePitch, pitch, 1f - Mathf.Exp(-Time.unscaledDeltaTime / EnginePitchSeconds));
                engine.pitch = enginePitch;
                engine.volume = volume * engineVolume * (1f + engineRush * rush) * GameSettings.SfxVolume;
            }

            float open = musicOpenStreak > 0 ? Mathf.Clamp01((float)streak / musicOpenStreak) : 1f;
            float target = musicMuffle * (1f - Mathf.Max(open, rush));
            muffled = Mathf.MoveTowards(muffled, target, musicEaseSeconds > 0f ? deltaTime / musicEaseSeconds : 1f);
            MusicPlayer.SetMuffle(muffled);
        }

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

            if (value) engine.Pause();
            else engine.UnPause();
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
            engine = AddVoice();
            engine.loop = true;
            muffled = musicMuffle;
        }

        void OnDisable()
        {
            // However practice ends, the music plays open again.
            MusicPlayer.SetMuffle(0f);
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
