using Squadra.DodgePractice;
using Squadra.Visuals;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// Dodge Practice's sounds: one as each manoeuvre begins, a soft tick for a press that starts none, one when
    /// an Orb is earned, one each for a safe dodge, a last-call near miss and a hit, one as the streak reaches a
    /// milestone or beats the session's best, a rising sweep as a rush comes and a chord as it is cleared, and a
    /// fanfare as a level is reached. A hit is heard as the shield alone, which takes the shot: the strike, and under it
    /// the shield's hum, longer and louder the harder it was struck. Dust only crackles, without a strike. Once the hit that leaves it nearly spent has
    /// faded, the shield flickers. As it breaks its hum powers down, the order to abort is spoken and the Dart sweeps
    /// away. A near miss layers its whoosh with a
    /// shimmer, and a milestone its chime with a run of notes. Some are takes of the battlefield's effects and menus,
    /// the rest the drill's own, synthesized.
    ///
    /// The music builds with the run: a little muffled and at its own pace at the start, it opens up and quickens a
    /// touch as the streak grows, fully open from a long enough streak, and quickens a little more through every
    /// rush; a hit muffles it for a moment, and it eases back to its own pace with the streak. While practice is
    /// paused every sound holds where it is and none starts; levels follow the Sound Effects setting as it is now.
    ///
    /// Sounds are placed by lane: a threat from the left is heard on the left and one from the right on the right,
    /// those from ahead and below in the middle. A dodged shot sweeps across to the other side as it passes, a hit
    /// leans half way to its side, and a manoeuvre leans a little toward the side the Dart moves to.
    /// </summary>
    public sealed class DodgeSounds : MonoBehaviour
    {
        const int VoiceCount = 14;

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
        [Tooltip("Played when a threat strikes the Dart's shield.")]
        [SerializeField] SoundCue shieldImpact = new SoundCue(0.75f, 0.06f);
        [Tooltip("Played instead when what strikes the shield is a wide ray, or as hard as one.")]
        [SerializeField] SoundCue shieldRay = new SoundCue(0.85f, 0.04f);
        [Tooltip("Layered under everything that strikes the shield: its hum in answer, longer and louder the harder it was struck.")]
        [SerializeField] SoundCue shieldHum = new SoundCue(0.62f, 0.02f);
        [Tooltip("Seconds the shield hums after a bolt.")]
        [SerializeField, Range(0.05f, 0.65f)] float humSeconds = 0.42f;
        [Tooltip("Played instead of both when dust strikes the shield, once for all its grains: a faint electric crackle without a blow.")]
        [SerializeField] SoundCue shieldDust = new SoundCue(0.44f, 0.04f);
        [Tooltip("Seconds one crackle stands for all the dust that strikes. Dust that still strikes after them starts another.")]
        [SerializeField] float dustSeconds = 0.6f;
        [Tooltip("Played once, after the hit that leaves the shield nearly spent.")]
        [SerializeField] SoundCue shieldLow = new SoundCue(0.9f, 0f);
        [Tooltip("Seconds from the end of that hit's hum to the sound of the shield running low.")]
        [SerializeField] float shieldLowPause = 0.1f;
        [Tooltip("Played as the streak reaches a milestone or beats the session's best.")]
        [SerializeField] SoundCue milestone = new SoundCue(0.6f, 0f);
        [Tooltip("Pitch of the milestone sound.")]
        [SerializeField, Range(0.5f, 3f)] float milestonePitch = 1.25f;
        [Tooltip("Played as a rush is announced: a rising sweep.")]
        [SerializeField] SoundCue rushRiser = new SoundCue(0.5f, 0f);
        [Tooltip("Played as a rush is cleared: a bright chord.")]
        [SerializeField] SoundCue rushCleared = new SoundCue(0.55f, 0f);
        [Tooltip("Played as a level is reached: a fanfare.")]
        [SerializeField] SoundCue levelUp = new SoundCue(0.55f, 0f);

        [Header("Layers")]
        [Tooltip("Layered over a near miss: a bright shimmer.")]
        [SerializeField] SoundCue shimmer = new SoundCue(0.3f, 0.03f);
        [Tooltip("Layered over the milestone's chime: a quick run of notes.")]
        [SerializeField] SoundCue milestoneRun = new SoundCue(0.4f, 0f);

        [Header("The end of a run")]
        [Tooltip("Played as the shield breaks, over the hit that broke it.")]
        [SerializeField] SoundCue shieldBreak = new SoundCue(0.8f, 0f);
        [Tooltip("How loud the orders to abort are spoken; the orders themselves are the ending's.")]
        [SerializeField, Range(0f, 1f)] float voiceVolume = 1f;
        [Tooltip("Played as the Dart flies away.")]
        [SerializeField] SoundCue leaving = new SoundCue(0.7f, 0f);
        [Tooltip("Pitch of the Dart flying away: a departure's sweep, played slower.")]
        [SerializeField, Range(0.3f, 2f)] float leavingPitch = 0.7f;

        [Header("Music")]
        [Tooltip("How muffled the music is with no streak, from 0 for open to 1 for as dull as it gets; it opens up as the streak grows.")]
        [SerializeField, Range(0f, 1f)] float musicMuffle = 0.35f;
        [Tooltip("The streak from which the music plays fully open.")]
        [SerializeField] int musicOpenStreak = 20;
        [Tooltip("How muffled the music goes as a hit lands, easing back.")]
        [SerializeField, Range(0f, 1f)] float hitMuffle = 0.75f;
        [Tooltip("Seconds of the drill the music takes to come back from a hit's muffling, or to follow the streak all the way.")]
        [SerializeField] float musicEaseSeconds = 1.2f;
        [Tooltip("How much quicker the music plays once the streak has opened it fully: 0.04 is 4 % quicker. Its pitch rises with it.")]
        [SerializeField, Range(0f, 0.2f)] float musicStreakPace = 0.04f;
        [Tooltip("How much quicker again the music plays at the height of a rush.")]
        [SerializeField, Range(0f, 0.2f)] float musicRushPace = 0.04f;
        [Tooltip("Seconds of the drill the music's pace takes to go all the way from its own pace to its quickest, or back.")]
        [SerializeField] float musicPaceSeconds = 2f;

        [Header("Stereo")]
        [Tooltip("How far to the side a sound from a side lane is heard: 0 in the middle, 1 all the way.")]
        [SerializeField, Range(0f, 1f)] float laneWidth = 0.8f;
        [Tooltip("How far a manoeuvre's sound leans toward the side the Dart moves to.")]
        [SerializeField, Range(0f, 1f)] float manoeuvreLean = 0.3f;
        [Tooltip("Seconds a dodged shot's sound takes to sweep across to the other side.")]
        [SerializeField] float sweepSeconds = 0.3f;

        AudioSource[] voices;
        float muffled;
        float musicPace = 1f;
        float[] gains;
        float[] sweepFrom;
        float[] sweepTo;
        float[] sweepTime;
        float[] fadeSeconds; // over which a voice fades to nothing from its start, or 0 to play its sound as it is
        int nextVoice;
        AudioSource speaker; // the voice that spoke the last line
        float dustLeft; // seconds the crackle already playing still stands for whatever dust strikes
        float shieldLowIn; // seconds until the shield is heard running low, or 0 when it is not about to be
        bool paused;
        bool over;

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

        /// <summary>
        /// A threat from <paramref name="lane"/> hits as hard as <paramref name="strength"/>, 1 for a bolt: the harder,
        /// the louder and the deeper, and the longer and louder the shield hums under it. A wide ray has a sound of its
        /// own, large and deep as it is, and so does whatever is weaker than a small rock: dust, whose many grains share
        /// one crackle.
        /// </summary>
        public void Hit(DodgeLane lane, float strength)
        {
            float pan = 0.5f * PanOf(lane);
            if (strength < ShieldStrength.Rock)
            {
                if (dustLeft > 0f) return;
                dustLeft = dustSeconds;
                Play(shieldDust, 1f, pan, pan);
                return;
            }

            if (strength >= ShieldStrength.Ray) Play(shieldRay, 1f, pan, pan);
            else Play(shieldImpact, 1f / ShieldStrength.Lasting(strength), pan, pan, ShieldStrength.Loudness(strength));

            float hum = humSeconds * ShieldStrength.Humming(strength);
            Play(shieldHum, 1f, pan, pan, ShieldStrength.Loudness(strength), hum);
            // A shield about to be heard running low waits for this hit to fade as well.
            if (shieldLowIn > 0f) shieldLowIn = Mathf.Max(shieldLowIn, hum + shieldLowPause);
            muffled = Mathf.Max(muffled, hitMuffle);
        }

        /// <summary>
        /// A hit as hard as <paramref name="strength"/> left the shield nearly spent: it is heard once that hit has
        /// faded.
        /// </summary>
        public void ShieldTurnedLow(float strength)
        {
            shieldLowIn = humSeconds * ShieldStrength.Humming(strength) + shieldLowPause;
        }

        /// <summary>
        /// The shield breaks. From here on the music stays muffled: the run is over. It also steps back until the Dart
        /// leaves, so the order to abort is heard over it.
        /// </summary>
        public void ShieldBroke()
        {
            // Nothing is left to hum or to run low.
            shieldLowIn = 0f;
            for (int i = 0; i < voices.Length; i++)
                if (fadeSeconds[i] > 0f) voices[i].Stop();
            Play(shieldBreak, 1f, 0f, 0f);
            over = true;
            MusicPlayer.Duck(true);
        }

        /// <summary>A line is spoken. How many seconds it lasts, or 0 when there is no recording of it.</summary>
        public float Say(AudioClip recording)
        {
            float seconds = Play(recording, voiceVolume, 1f, 0f, 0f);
            if (seconds > 0f) speaker = voices[(nextVoice + voices.Length - 1) % voices.Length];
            return seconds;
        }

        /// <summary>The line being spoken, <paramref name="recording"/>, is broken off.</summary>
        public void StopSaying(AudioClip recording)
        {
            // Its voice may have gone on to another sound since.
            if (speaker != null && recording != null && speaker.clip == recording) speaker.Stop();
        }

        /// <summary>The Dart flies away.</summary>
        public void Leaving()
        {
            MusicPlayer.Duck(false);
            Play(leaving, leavingPitch, 0f, 0.4f);
        }

        public void Milestone()
        {
            Play(milestone, milestonePitch, 0f, 0f);
            Play(milestoneRun, 1f, 0f, 0f);
        }

        public void RushStarting() => Play(rushRiser, 1f, 0f, 0f);

        public void RushCleared() => Play(rushCleared, 1f, 0f, 0f);

        public void LevelUp() => Play(levelUp, 1f, 0f, 0f);

        /// <summary>
        /// Moves the music on through <paramref name="deltaTime"/> seconds of the drill: it opens up and quickens
        /// with the run's <paramref name="streak"/>, and opens fully and quickens more by how far into a rush's look
        /// the drill is, <paramref name="rush"/>.
        /// </summary>
        public void Flow(float deltaTime, float rush, int streak)
        {
            if (paused || voices == null) return;

            float open = musicOpenStreak > 0 ? Mathf.Clamp01((float)streak / musicOpenStreak) : 1f;
            float target = over ? hitMuffle : musicMuffle * (1f - Mathf.Max(open, rush));
            muffled = Mathf.MoveTowards(muffled, target, musicEaseSeconds > 0f ? deltaTime / musicEaseSeconds : 1f);
            MusicPlayer.SetMuffle(muffled);

            // Eased slowly, so the pace glides rather than steps: a run of dodges lifts it a little at a time, and
            // a hit lets it sink back over a couple of seconds.
            float quickest = musicStreakPace + musicRushPace;
            float paceTarget = 1f + musicStreakPace * open + musicRushPace * rush;
            float step = musicPaceSeconds > 0f && quickest > 0f ? quickest * deltaTime / musicPaceSeconds : 1f;
            musicPace = Mathf.MoveTowards(musicPace, paceTarget, step);
            MusicPlayer.SetPace(musicPace);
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
        }

        void Awake()
        {
            voices = new AudioSource[VoiceCount];
            gains = new float[VoiceCount];
            sweepFrom = new float[VoiceCount];
            sweepTo = new float[VoiceCount];
            sweepTime = new float[VoiceCount];
            fadeSeconds = new float[VoiceCount];
            for (int i = 0; i < voices.Length; i++)
                voices[i] = AddVoice();
            muffled = musicMuffle;
        }

        void OnDisable()
        {
            // However practice ends, the music plays open and at its own pace again.
            MusicPlayer.SetMuffle(0f);
            MusicPlayer.SetPace(1f);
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
            if (dustLeft > 0f) dustLeft -= step;
            if (shieldLowIn > 0f)
            {
                shieldLowIn -= step;
                if (shieldLowIn <= 0f) Play(shieldLow, 1f, 0f, 0f);
            }

            for (int i = 0; i < voices.Length; i++)
            {
                sweepTime[i] += step;
                float left = fadeSeconds[i] > 0f ? Mathf.Clamp01(1f - sweepTime[i] / fadeSeconds[i]) : 1f;
                voices[i].volume = gains[i] * left * sfx;
                if (left <= 0f && voices[i].isPlaying) voices[i].Stop();
                float t = sweepSeconds > 0f ? Mathf.Clamp01(sweepTime[i] / sweepSeconds) : 1f;
                voices[i].panStereo = Mathf.Lerp(sweepFrom[i], sweepTo[i], Mathf.SmoothStep(0f, 1f, t));
            }
        }

        // Plays a take, its place in the stereo field sweeping from one pan to the other, and fading to nothing over
        // the seconds given, if any. How many seconds the take lasts.
        float Play(SoundCue cue, float pitch, float panFrom, float panTo, float gain = 1f, float fade = 0f)
        {
            if (paused || voices == null) return 0f;

            return Play(cue.Next(), cue.Volume * gain * Random.Range(0.9f, 1f),
                pitch * (1f + Random.Range(-cue.PitchJitter, cue.PitchJitter)), panFrom, panTo, fade);
        }

        // Plays one take as it is, at its share of the drill's volume.
        float Play(AudioClip clip, float level, float pitch, float panFrom, float panTo, float fade = 0f)
        {
            if (paused || voices == null || clip == null) return 0f;

            // The next voice in turn: a sound still playing there is cut off.
            int index = nextVoice;
            nextVoice = (nextVoice + 1) % voices.Length;
            AudioSource voice = voices[index];
            gains[index] = Mathf.Min(1f, volume * level);
            voice.clip = clip;
            voice.volume = gains[index] * GameSettings.SfxVolume;
            voice.pitch = pitch;
            voice.panStereo = panFrom;
            sweepFrom[index] = panFrom;
            sweepTo[index] = panTo;
            sweepTime[index] = 0f;
            fadeSeconds[index] = fade;
            voice.Play();
            return clip.length / voice.pitch;
        }
    }
}
