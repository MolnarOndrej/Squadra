using System.Collections.Generic;
using Squadra.Warp;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// Takes a squadron of Darts, or a single one, through a warp: away from here, or out of it here. The jump runs through
    /// the formation from the foremost Dart back; a squadron also shares one bow wave.
    ///
    /// The Darts are close-up models, front along +X and top along -Z, which their owner places and flies as it likes: the
    /// warp follows each until its jump and takes place where it is by then. It hides and shows them, burns their engines and
    /// runs their clocks while it lasts. A Dart that left stays hidden.
    ///
    /// It plays by itself (<see cref="Play"/>), or shows whatever moment it is told to (<see cref="Show"/>), forward,
    /// backward or standing still, for an animation that has a clock of its own.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SquadronWarp : MonoBehaviour
    {
        // A scene that has just loaded can have a long first frame, which must not eat the beginning.
        const float LongestStep = 0.1f;

        [SerializeField] WarpLook look;
        [Tooltip("The Darts to warp, unless whoever plays it brings others.")]
        [SerializeField] GameObject[] darts = new GameObject[0];
        [SerializeField] WarpWay way = WarpWay.Leaving;
        [SerializeField] bool playsOnStart;
        [Tooltip("The camera that sees it, whose picture it bends; the main camera when there is none.")]
        [SerializeField] Camera view;

        WarpedDart[] flown = new WarpedDart[0];
        WarpJump jump;
        WarpWave wave;
        WarpTiming timing;
        WarpEffects effects;
        Light glare;
        WarpPicture picture;
        double clock;
        double shownAt;
        bool begun;

        /// <summary>The look; to be set before the first warp when the component is added from code.</summary>
        public WarpLook Look { get => look; set => look = value; }

        /// <summary>The camera that sees it; the main camera when there is none.</summary>
        public Camera View { get => view; set => view = value; }

        /// <summary>How fast it plays by itself: 1 as it is meant to, less for slow motion, 0 to hold it.</summary>
        public float Pace { get; set; } = 1f;

        /// <summary>True while it plays by itself.</summary>
        public bool Playing { get; private set; }

        /// <summary>Which way the last warp begun goes.</summary>
        public WarpWay Way => way;

        /// <summary>The seconds from the first light to the last.</summary>
        public double Seconds { get; private set; }

        /// <summary>The seconds from the first light to the foremost Dart's jump.</summary>
        public double FirstJumpAt { get; private set; }

        /// <summary>The seconds from the first light to the last Dart's jump.</summary>
        public double LastJumpAt => wave != null ? FirstJumpAt + wave.Seconds : 0.0;

        /// <summary>The seconds since the first light of what is shown now.</summary>
        public double Now => shownAt;

        void Start()
        {
            if (playsOnStart && !begun) Play(way);
        }

        /// <summary>Warps the Darts set in the scene.</summary>
        public void Play(WarpWay direction) => Play(direction, darts);

        /// <summary>Warps <paramref name="models"/>, from the first light on.</summary>
        public void Play(WarpWay direction, IReadOnlyList<GameObject> models)
        {
            Playing = Begin(direction, models);
            clock = 0.0;
        }

        /// <summary>
        /// Makes ready to warp <paramref name="models"/>, which <see cref="Show"/> then does. False when something it needs is
        /// missing.
        /// </summary>
        public bool Begin(WarpWay direction, IReadOnlyList<GameObject> models)
        {
            Stop();
            if (look == null || !look.Complete)
            {
                Debug.LogError("Squadra: the warp lacks its look or a part of it. Run Squadra > Build Showcase Scene.", this);
                return false;
            }

            if (models == null || models.Count == 0) return false;

            way = direction;
            timing = look.Timing;
            jump = new WarpJump(timing, direction);
            flown = new WarpedDart[models.Count];
            for (int i = 0; i < flown.Length; i++)
            {
                flown[i] = new WarpedDart(models[i]);
                flown[i].Begin();
            }

            wave = new WarpWave(Formation(), look.WaveSecondsPerLength, look.LongestWave);
            FirstJumpAt = timing.Before(direction);
            Seconds = FirstJumpAt + wave.Seconds + timing.Wake;
            effects = new WarpEffects(look, flown.Length, look.Close, models[0].layer);
            picture = WarpPicture.Take(view != null ? view : Camera.main);
            effects.HasPicture = picture != null;
            glare = MakeLight(models[0].layer);
            begun = true;
            return true;
        }

        /// <summary>Shows the warp as it is <paramref name="seconds"/> after its first light.</summary>
        /// <param name="passed">How far the Darts' own effects, such as their flames, move on.</param>
        public void Show(double seconds, float passed)
        {
            if (effects == null) return;

            shownAt = seconds;
            bool shares = flown.Length >= look.SharesFrom && look.Shared > 0f;
            WarpShare own = shares ? look.OwnInSquadron : WarpShare.Alone;
            Vector3 glareAt = Vector3.zero;
            float glareSum = 0f;
            float brightest = 0f;
            for (int i = 0; i < flown.Length; i++)
            {
                WarpedDart dart = flown[i];
                if (dart.Lost) continue;

                WarpMoment moment = jump.At(seconds - FirstJumpAt - wave.DelayOf(i));
                dart.Show(moment, passed);
                effects.Add(dart.Jump, dart.Now, moment, dart.Paint, i, 1f, own);

                float shine = Shine(moment);
                glareAt += FocusOf(dart.Jump) * shine;
                glareSum += shine;
                brightest = Mathf.Max(brightest, shine);
            }

            if (shares) Share(seconds);
            effects.Draw();
            glare.enabled = brightest > 0.001f;
            if (!glare.enabled) return;

            glare.transform.position = glareAt / glareSum;
            glare.intensity = look.LightAtJump * brightest;
        }

        /// <summary>Ends it at once. A Dart that is not there at that moment stays hidden.</summary>
        public void Stop()
        {
            Playing = false;
            if (effects == null) return;

            effects.Destroy();
            effects = null;
            if (glare != null) Destroy(glare.gameObject);
            picture?.End();
            picture = null;
        }

        void LateUpdate()
        {
            if (!Playing) return;

            // On real time, as the base is, whatever game speed the settings hold.
            float passed = Mathf.Min(Time.unscaledDeltaTime, LongestStep) * Pace;
            clock += passed;
            Show(clock, passed);
            if (clock >= Seconds) Stop();
        }

        void OnDisable() => Stop();

        // Each Dart's place in the formation, as the first one lies: to the right and ahead.
        System.Numerics.Vector2[] Formation()
        {
            WarpPlace first = flown[0].Now;
            Quaternion level = Quaternion.Inverse(first.Lies);
            var places = new System.Numerics.Vector2[flown.Length];
            for (int i = 0; i < places.Length; i++)
            {
                Vector3 from = level * (flown[i].Now.Middle - first.Middle) / Mathf.Max(first.Length, 1e-4f);
                places[i] = new System.Numerics.Vector2(from.x, from.z);
            }

            return places;
        }

        // The bow wave of them all lies round the whole formation, its point as far ahead of the foremost Dart as is fit for
        // its size, and jumps with that Dart.
        void Share(double seconds)
        {
            WarpPlace leader = flown[wave.Leader].Jump;
            Quaternion level = Quaternion.Inverse(leader.Lies);
            var most = new Vector3(0f, 0f, 0f);
            var least = new Vector3(0f, 0f, 0f);
            foreach (WarpedDart dart in flown)
            {
                if (dart.Lost) continue;
                Vector3 from = level * (dart.Jump.Middle - leader.Middle);
                most = Vector3.Max(most, from);
                least = Vector3.Min(least, from);
            }

            // One and a half lengths of room beside the outermost, and the shell reaches back to the last.
            float size = Mathf.Max(0.62f * (most.x - least.x) + leader.Length, 0.62f * (most.z - least.z) + leader.Length);
            Vector3 middle = 0.5f * (most + least);
            middle.z = most.z + leader.Length - 0.75f * size;
            var place = new WarpPlace(leader.Middle + leader.Lies * middle, leader.Lies, size);
            effects.Share(place, leader.Length, jump.At(seconds - FirstJumpAt), flown[wave.Leader].Paint, look.Shared);
        }

        Vector3 FocusOf(in WarpPlace place) => place.Middle + place.Lies * Vector3.forward * (place.Length * (way == WarpWay.Leaving ? 0.95f : -0.8f));

        // How brightly the point ahead of a Dart lights what is near, from 0 to 1 at the jump.
        static float Shine(in WarpMoment moment)
        {
            if (!moment.Shown) return 0f;
            var since = (float)moment.Since;
            if (since < 0f) return 0.05f * moment.Gather * moment.Gather + 0.12f * moment.Hush;
            return Mathf.Exp(-since / 0.09f) + 0.06f * Mathf.Exp(-since / 0.5f);
        }

        Light MakeLight(int layer)
        {
            var light = new GameObject("Warp Light") { layer = layer, hideFlags = HideFlags.DontSave }.AddComponent<Light>();
            light.transform.SetParent(transform, false);
            light.type = LightType.Point;
            light.color = look.LightColor;
            light.range = look.LightRange * flown[0].Now.Length;
            light.shadows = LightShadows.None;
            light.enabled = false;
            return light;
        }
    }
}
