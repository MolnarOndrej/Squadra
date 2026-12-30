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
    /// runs the clocks of those that no owner runs while it lasts. A Dart that left stays hidden; its owner may destroy it, and
    /// its light still fades as it would have.
    ///
    /// It plays by itself (<see cref="Play"/>), or shows whatever moment it is told to (<see cref="Show"/>), forward,
    /// backward or standing still, for an animation that has a clock of its own. Such an animation calls it once in a frame.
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
        [Tooltip("How hard the Darts' engines burn on their way, before they leave and after they have arrived: 0 for Darts that drift.")]
        [SerializeField, Range(0f, 1f)] float cruise;
        [Tooltip("The camera that sees it, whose picture it bends; the main camera when there is none.")]
        [SerializeField] Camera view;
        [Tooltip("What it sounds like; silent when there is none.")]
        [SerializeField] WarpSounds sounds;

        WarpedDart[] flown = new WarpedDart[0];
        WarpJump jump;
        WarpWave wave;
        WarpTiming timing;
        WarpEffects effects;
        Light glare;
        WarpPicture picture;
        WarpPlace sharedPlace;
        bool sharedJumped;
        double shownAt;
        // From Begin to Stop.
        bool ready;
        bool begun;
        // So that no two warps look alike.
        int plays;

        /// <summary>The look; to be set before the first warp when the component is added from code.</summary>
        public WarpLook Look { get => look; set => look = value; }

        /// <summary>The camera that sees it; the main camera when there is none.</summary>
        public Camera View
        {
            get => view;
            set
            {
                if (view == value) return;

                view = value;
                if (ready) TakePicture();
            }
        }

        /// <summary>
        /// How hard the Darts' engines burn on their way, before they leave and after they have arrived: 0 for Darts that
        /// drift, 1 at full. It counts from the next warp on.
        /// </summary>
        public float Cruise { get => cruise; set => cruise = value; }

        /// <summary>What it sounds like, or null.</summary>
        public WarpSounds Sounds => sounds;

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
        }

        /// <summary>
        /// Makes ready to warp <paramref name="models"/>, which <see cref="Show"/> then does; Darts that are to arrive are
        /// hidden at once. False when something it needs is missing or there is no Dart. The first warp of a size takes a
        /// moment to prepare, so an animation does it before its scene is seen.
        /// </summary>
        public bool Begin(WarpWay direction, IReadOnlyList<GameObject> models)
        {
            Stop();
            if (look == null || !look.Complete)
            {
                Debug.LogError("Squadra: the warp lacks its look or a part of it. Run Squadra > Build Showcase Scene.", this);
                return false;
            }

            flown = Present(models, direction);
            if (flown.Length == 0) return false;

            way = direction;
            timing = look.Timing;
            jump = new WarpJump(timing, direction, cruise);
            foreach (WarpedDart dart in flown) dart.Begin();
            wave = new WarpWave(Formation(), look.WaveSecondsPerLength, look.LongestWave, look.Uneven);
            FirstJumpAt = timing.Before(direction);
            Seconds = FirstJumpAt + wave.Seconds + timing.Wake;
            for (int i = 0; i < flown.Length; i++) flown[i].Show(MomentOf(i, 0.0), 0f);

            int layer = flown[0].Layer;
            WarpDetail detail = look.DetailFor(flown.Length);
            if (effects == null || !effects.Fits(look, flown.Length, detail, layer))
            {
                effects?.Destroy();
                effects = new WarpEffects(look, flown.Length, detail, layer);
            }

            TakePicture();
            glare = MakeLight(layer);
            if (sounds != null) sounds.Begin();
            sharedJumped = false;
            shownAt = -1.0;
            ready = begun = true;
            plays++;
            return true;
        }

        // Those of them that are there.
        static WarpedDart[] Present(IReadOnlyList<GameObject> models, WarpWay direction)
        {
            var present = new List<WarpedDart>();
            if (models != null)
                foreach (GameObject model in models)
                    if (model != null) present.Add(new WarpedDart(model, direction));
            return present.ToArray();
        }

        WarpMoment MomentOf(int dart, double seconds) => jump.At(seconds - FirstJumpAt - wave.DelayOf(dart));

        void TakePicture()
        {
            picture?.End();
            picture = WarpPicture.Take(view != null ? view : Camera.main);
        }

        /// <summary>
        /// Shows the warp as it is <paramref name="seconds"/> after its first light, in this frame. From now on it no longer
        /// plays by itself.
        /// </summary>
        /// <param name="passed">
        /// How far the Darts' own effects, such as their flames, move on. At 0 the warp is looked at moment by moment, and
        /// nothing of it is heard.
        /// </param>
        public void Show(double seconds, float passed)
        {
            Playing = false;
            Draw(seconds, passed);
        }

        void Draw(double seconds, float passed)
        {
            if (!ready) return;

            if (sounds != null && passed > 0f) Sound(shownAt, seconds);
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

                WarpMoment moment = MomentOf(i, seconds);
                dart.Show(moment, passed);
                effects.Add(dart.Jump, dart.Now, moment, dart.Paint, i + 31 * plays, shares && i == wave.Leader ? WarpShare.Leader : own);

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
            if (!ready) return;

            ready = false;
            // What gathered toward a jump that will not come falls silent. After the jump sounds die away by themselves.
            if (sounds != null && shownAt < FirstJumpAt) sounds.Silence();
            foreach (WarpedDart dart in flown) dart.End();
            if (glare != null) Destroy(glare.gameObject);
            picture?.End();
            picture = null;
        }

        // Every sound whose moment lies between the two.
        void Sound(double from, double to)
        {
            if (from < 0.0 && to >= 0.0) sounds.Gather(way, PanOf(wave.Leader), (float)to);
            if (from >= LastJumpAt || to < FirstJumpAt) return;

            for (int i = 0; i < flown.Length; i++)
            {
                double at = FirstJumpAt + wave.DelayOf(i);
                if (from < at && to >= at) sounds.Jump(way, i == wave.Leader, at, PanOf(i));
            }
        }

        // From -1 at the left edge of the screen to 1 at the right.
        float PanOf(int i)
        {
            Camera eye = view != null ? view : Camera.main;
            return eye == null || flown[i].Lost ? 0f : Mathf.Clamp(2f * eye.WorldToViewportPoint(flown[i].Jump.Middle).x - 1f, -1f, 1f);
        }

        void LateUpdate()
        {
            if (!Playing) return;

            // On real time, as the base is, whatever game speed the settings hold.
            if (sounds != null) sounds.SetPace(Pace);
            float passed = Mathf.Min(Time.unscaledDeltaTime, LongestStep) * Pace;
            Draw(System.Math.Max(shownAt, 0.0) + passed, passed);
            if (shownAt >= Seconds) Stop();
        }

        void OnDisable()
        {
            Stop();
            effects?.Destroy();
            effects = null;
        }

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

        // What they share jumps with the foremost Dart and stays there, though the others still fly on to their own jumps.
        void Share(double seconds)
        {
            WarpMoment moment = jump.At(seconds - FirstJumpAt);
            if (moment.Since <= 0.0 || !sharedJumped) sharedPlace = RoundAll();
            sharedJumped = moment.Since > 0.0;
            WarpedDart leader = flown[wave.Leader];
            effects.Share(sharedPlace, leader.Now.Length, moment, leader.Paint, 31 * plays, look.Shared);
        }

        // Round the whole formation, its point as far ahead of the foremost Dart as is fit for its size.
        WarpPlace RoundAll()
        {
            WarpPlace leader = flown[wave.Leader].Jump;
            Quaternion level = Quaternion.Inverse(leader.Lies);
            Vector3 most = Vector3.zero;
            Vector3 least = Vector3.zero;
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
            return new WarpPlace(leader.Middle + leader.Lies * middle, leader.Lies, size);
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
