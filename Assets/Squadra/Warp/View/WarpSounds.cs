using Squadra.Warp;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// What a warp sounds like: space gathering, which ends in the hush before the jump, the jump itself, and in a squadron a
    /// lighter passage for each Dart that follows the first. One that arrives has sounds of its own. Each is heard from where
    /// its Dart is on the screen, at the pace the warp is shown at, and at the level of the Sound Effects setting.
    ///
    /// It follows whatever plays the warp (<see cref="SquadronWarp"/>): a sound starts as the warp passes its moment, is held
    /// while the warp stands still, and none starts while it is shown backward or moment by moment.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WarpSounds : MonoBehaviour
    {
        // One that gathers and one for the first Dart, which nothing cuts off, and those the Darts that follow take in turn.
        const int GatherVoice = 0;
        const int FirstVoice = 1;
        const int FollowingVoice = 2;
        const int VoiceCount = 12;
        // Slower than this, sounds are only a rumble.
        const float SlowestPace = 0.2f;

        [SerializeField, Range(0f, 1f)] float volume = 0.9f;
        [Tooltip("Space gathering before Darts leave. Its take ends at the jump.")]
        [SerializeField] SoundCue gather = new SoundCue(0.7f, 0f);
        [Tooltip("The first Dart leaves.")]
        [SerializeField] SoundCue leave = new SoundCue(0.9f, 0f);
        [Tooltip("Each Dart that leaves after the first.")]
        [SerializeField] SoundCue leaveNext = new SoundCue(0.4f, 0.05f);
        [Tooltip("Space opening before Darts arrive. Its take ends at the first arrival.")]
        [SerializeField] SoundCue herald = new SoundCue(0.7f, 0f);
        [Tooltip("The first Dart arrives.")]
        [SerializeField] SoundCue arrive = new SoundCue(0.9f, 0f);
        [Tooltip("Each Dart that arrives after the first.")]
        [SerializeField] SoundCue arriveNext = new SoundCue(0.4f, 0.05f);
        [Tooltip("The least seconds from one following Dart's sound to the next: those between are not heard by themselves.")]
        [SerializeField, Min(0f)] float leastApart = 0.05f;
        [Tooltip("How far to the side a sound from the edge of the screen is heard.")]
        [SerializeField, Range(0f, 1f)] float width = 0.6f;

        AudioSource[] voices;
        float[] gains;
        float[] pitches;
        int nextVoice = FollowingVoice;
        float pace = 1f;
        double nextAt;

        void Awake()
        {
            voices = new AudioSource[VoiceCount];
            gains = new float[VoiceCount];
            pitches = new float[VoiceCount];
            for (int i = 0; i < VoiceCount; i++)
            {
                AudioSource voice = gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 0f;
                voice.dopplerLevel = 0f;
                voices[i] = voice;
            }
        }

        /// <summary>A warp starts: nothing of an earlier one is heard any more.</summary>
        public void Begin()
        {
            nextAt = double.NegativeInfinity;
            pace = 1f;
            Silence();
        }

        /// <summary>Space begins to gather, <paramref name="late"/> seconds ago.</summary>
        public void Gather(WarpWay way, float pan, float late) => Play(way == WarpWay.Leaving ? gather : herald, GatherVoice, pan, late);

        /// <summary>A Dart jumps, the foremost or one that follows, <paramref name="at"/> seconds into the warp.</summary>
        public void Jump(WarpWay way, bool first, double at, float pan)
        {
            if (first)
            {
                Play(way == WarpWay.Leaving ? leave : arrive, FirstVoice, pan, 0f);
                nextAt = at + leastApart;
                return;
            }

            if (at < nextAt) return;

            nextAt = at + leastApart;
            Play(way == WarpWay.Leaving ? leaveNext : arriveNext, nextVoice, pan, 0f);
            nextVoice = nextVoice + 1 < VoiceCount ? nextVoice + 1 : FollowingVoice;
        }

        /// <summary>Plays everything at <paramref name="value"/> times its own pace, 0 to hold it.</summary>
        public void SetPace(float value)
        {
            if (value == pace) return;

            bool held = pace <= 0f;
            pace = value;
            foreach (AudioSource voice in voices)
            {
                if (value <= 0f) voice.Pause();
                else if (held) voice.UnPause();
            }
        }

        public void Silence()
        {
            if (voices == null) return;
            foreach (AudioSource voice in voices)
                if (voice != null) voice.Stop();
        }

        void Update()
        {
            float level = GameSettings.SfxVolume;
            for (int i = 0; i < voices.Length; i++)
            {
                voices[i].volume = gains[i] * level;
                if (pace > 0f) voices[i].pitch = pitches[i] * Mathf.Max(pace, SlowestPace);
            }
        }

        // A sound still playing in that voice is cut off.
        void Play(SoundCue cue, int index, float pan, float late)
        {
            AudioClip clip = cue.Next();
            if (clip == null || late >= clip.length) return;

            AudioSource voice = voices[index];
            gains[index] = volume * cue.Volume;
            pitches[index] = 1f + Random.Range(-cue.PitchJitter, cue.PitchJitter);
            voice.clip = clip;
            voice.volume = gains[index] * GameSettings.SfxVolume;
            voice.pitch = pitches[index] * Mathf.Max(pace, SlowestPace);
            voice.panStereo = pan * width;
            voice.Play();
            if (late > 0f) voice.time = late;
        }
    }
}
