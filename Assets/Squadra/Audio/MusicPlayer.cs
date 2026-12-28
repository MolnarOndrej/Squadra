using Squadra.Audio;
using Squadra.Pause;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// Plays the menu and gameplay playlists through one source that survives scene loads. A scene can muffle the
    /// music and quicken it, as Dodge Practice does as its streak builds up; choosing a playlist, as every scene
    /// does as it opens, plays it open and at its own pace again.
    /// </summary>
    [AutoStaticsCleanup]
    public sealed partial class MusicPlayer : MonoBehaviour
    {
        const string Soundtracks = "Soundtracks/";
        const float Volume = 0.3f;
        const float MenuGapSeconds = 10f;
        const float FadeInSeconds = 3f;
        const float DuckedLevel = 0.3f;
        const float DuckSeconds = 0.5f;
        const float SwitchSeconds = 0.6f;
        const float PauseSeconds = 0.25f;
        // The cutoff of the music's low-pass filter when fully muffled; open, the filter is off.
        const float MuffledCutoff = 350f;
        const float OpenCutoff = 22000f;

        static MusicPlayer current;

        MusicPlaylist<AudioClip> menu;
        MusicPlaylist<AudioClip> regular;
        MusicPlaylist<AudioClip> epic;
        MusicPlaylist<AudioClip> playing;
        MusicPlaylist<AudioClip> requested;
        AudioSource source;
        AudioLowPassFilter lowPass;
        float muffle;
        float fade;
        float level = 1f;
        float pauseLevel = 1f;
        float silence;
        bool switching;
        bool visitedMenu;
        bool ducked;
        bool paused;

        /// <summary>The track on the source, or null when the current pool is empty.</summary>
        public static AudioClip CurrentTrack => current != null ? current.source.clip : null;

        /// <summary>
        /// Plays the menu's music: a fresh track after a mission, and the one already playing on the way between the main
        /// menu and the base.
        /// </summary>
        public static void PlayMenu()
        {
            MusicPlayer player = GetOrCreate();
            if (player.requested != null && player.requested == player.menu)
            {
                player.Select(player.menu);
                return;
            }

            if (player.visitedMenu) player.menu.Reset();
            if (player.requested != null && player.requested != player.menu)
            {
                player.regular.Reset();
                player.epic.Reset();
            }

            player.visitedMenu = true;
            player.Select(player.menu, restart: true);
        }

        public static void PlayMission(bool epicMusic)
        {
            MusicPlayer player = GetOrCreate();
            player.Select(epicMusic ? player.epic : player.regular);
        }

        static MusicPlayer GetOrCreate()
        {
            if (current != null) return current;

            var player = new GameObject("Music").AddComponent<MusicPlayer>();
            player.Initialize();
            current = player;
            return player;
        }

        void Initialize()
        {
            DontDestroyOnLoad(gameObject);
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.priority = 0;
            source.volume = 0f;
            lowPass = gameObject.AddComponent<AudioLowPassFilter>();
            lowPass.enabled = false;

            var random = new System.Random();
            AudioClip[] menuTracks = Resources.LoadAll<AudioClip>(Soundtracks + "Menu");
            if (menuTracks.Length == 0)
            {
                AudioClip fallback = Resources.Load<AudioClip>(Soundtracks + "MenuTheme");
                if (fallback != null) menuTracks = new[] { fallback };
            }

            menu = new MusicPlaylist<AudioClip>(menuTracks, random);
            regular = new MusicPlaylist<AudioClip>(Resources.LoadAll<AudioClip>(Soundtracks + "Regular"), random);
            epic = new MusicPlaylist<AudioClip>(Resources.LoadAll<AudioClip>(Soundtracks + "Epic"), random);
        }

        void OnDestroy()
        {
            if (current == this) current = null;
        }

        void Select(MusicPlaylist<AudioClip> playlist, bool restart = false)
        {
            ducked = false;
            paused = false;
            Muffle(0f);
            source.pitch = 1f;
            if (!restart && requested == playlist) return;

            requested = playlist;
            switching = true;
            if (!source.isPlaying) StartPlaylist();
        }

        void StartPlaylist()
        {
            switching = false;
            playing = requested;
            fade = 0f;
            source.volume = 0f;
            StartTrack();
        }

        void StartTrack()
        {
            silence = 0f;
            source.Stop();
            playing.TryTakeNext(out AudioClip track);
            source.clip = track;
            if (track != null) source.Play();
        }

        void Update()
        {
            float deltaTime = Time.unscaledDeltaTime;
            if (switching)
            {
                fade = source.isPlaying ? Mathf.MoveTowards(fade, 0f, deltaTime / SwitchSeconds) : 0f;
                if (fade <= 0f) StartPlaylist();
            }
            else
            {
                fade = Mathf.MoveTowards(fade, 1f, deltaTime / FadeInSeconds);
                if (source.clip != null && !source.isPlaying)
                {
                    silence += deltaTime;
                    if (playing != menu || silence >= MenuGapSeconds) StartTrack();
                }
            }

            level = Mathf.MoveTowards(level, ducked ? DuckedLevel : 1f, deltaTime / DuckSeconds);
            pauseLevel = Mathf.MoveTowards(pauseLevel, AudioMix.MusicFactor(paused), deltaTime / PauseSeconds);
            source.volume = Volume * fade * level * pauseLevel * GameSettings.MusicVolume;
        }

        /// <summary>Lowers the music under a match result or a spoken order, or brings it back.</summary>
        public static void Duck(bool ducked)
        {
            if (current != null) current.ducked = ducked;
        }

        /// <summary>
        /// Muffles the music by <paramref name="amount"/>, from 0 for open to 1 for as dull as it gets, at once:
        /// the caller eases it. Choosing a playlist plays it open again.
        /// </summary>
        public static void SetMuffle(float amount)
        {
            if (current != null) current.Muffle(amount);
        }

        /// <summary>
        /// Plays the music at <paramref name="pace"/> times its own speed, its pitch rising or falling with it, at
        /// once: the caller eases it. Choosing a playlist plays it at its own pace again.
        /// </summary>
        public static void SetPace(float pace)
        {
            if (current != null) current.source.pitch = Mathf.Clamp(pace, 0.5f, 2f);
        }

        void Muffle(float amount)
        {
            muffle = Mathf.Clamp01(amount);
            lowPass.enabled = muffle > 0.001f;
            lowPass.cutoffFrequency = OpenCutoff * Mathf.Pow(MuffledCutoff / OpenCutoff, muffle);
        }

        /// <summary>Changes the paused mix while the track keeps playing.</summary>
        public static void SetPaused(bool paused)
        {
            if (current != null) current.paused = paused;
        }

        public static bool Paused => current != null && current.paused;
        public static float Level => current != null ? current.source.volume : 0f;
        public static float Position => CurrentTrack != null ? current.source.time : 0f;
    }
}
