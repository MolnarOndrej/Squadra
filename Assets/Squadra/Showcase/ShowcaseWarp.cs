using System.Collections.Generic;
using Squadra.Visuals;
using Squadra.Warp;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// Warps the Showcase's Dart, alone or at the head of a squadron of its copies that fly in an arrow: away, after which
    /// they come back by themselves, or in. It can be slowed down and held at any moment.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ShowcaseWarp : MonoBehaviour
    {
        /// <summary>The most Darts it shows: an arrow of seven rows.</summary>
        public const int MostDarts = 49;

        [SerializeField] SquadronWarp warp;
        [Tooltip("Seconds that nobody is there, between leaving and coming back.")]
        [SerializeField, Min(0f)] float awaySeconds = 0.8f;
        [Tooltip("How far a row lies behind the one before it, and how far a Dart lies from the one beside it, in Dart lengths.")]
        [SerializeField] Vector2 apart = new Vector2(1.35f, 0.95f);

        readonly List<GameObject> darts = new List<GameObject>();
        readonly List<IFlightControl> engines = new List<IFlightControl>();
        readonly List<IClockControl> clocks = new List<IClockControl>();
        readonly List<IPaintControl> paints = new List<IPaintControl>();
        GameObject source;
        double moment;
        double away;
        bool held;

        /// <summary>Whether the model can warp: only what has an engine does.</summary>
        public bool Offered => warp != null && darts.Count > 0;

        /// <summary>How many Darts there are.</summary>
        public int Darts => darts.Count;

        /// <summary>The length of one, in the world.</summary>
        public float Length { get; private set; }

        /// <summary>How far from the middle there is anything of them to see, in the world.</summary>
        public float Reach { get; private set; }

        /// <summary>True from the first light until every Dart is back.</summary>
        public bool Running { get; private set; }

        /// <summary>How fast it is shown: 1 as it is meant to be.</summary>
        public float Pace { get; set; } = 1f;

        /// <summary>The seconds since the foremost Dart's jump of what is shown.</summary>
        public float Moment => (float)(moment - warp.FirstJumpAt);

        /// <summary>The first and the last of those seconds.</summary>
        public float Earliest => (float)-warp.FirstJumpAt;

        public float Latest => (float)(warp.Seconds - warp.FirstJumpAt);

        /// <summary>Takes over the model shown, made from <paramref name="made"/>, alone at first.</summary>
        public void Take(GameObject model, GameObject made, float modelLength, Camera view)
        {
            Release();
            if (model.GetComponentInChildren<IFlightControl>() == null) return;

            source = made;
            Length = modelLength;
            if (warp != null) warp.View = view;
            Add(model);
            Arrange();
        }

        /// <summary>Lets go of the model, which its owner takes away together with its copies.</summary>
        public void Release()
        {
            if (warp != null) warp.Stop();
            Running = false;
            Reach = 0f;
            darts.Clear();
            engines.Clear();
            clocks.Clear();
            paints.Clear();
        }

        /// <summary>Sets how many Darts there are, ending a warp under way. False when there were as many already.</summary>
        public bool SetDarts(int count)
        {
            if (!Offered) return false;

            count = Mathf.Clamp(count, 1, MostDarts);
            if (count == darts.Count) return false;

            End();
            for (int i = darts.Count - 1; i >= count; i--)
            {
                Destroy(darts[i]);
                darts.RemoveAt(i);
                engines.RemoveAt(i);
                clocks.RemoveAt(i);
                paints.RemoveAt(i);
            }

            while (darts.Count < count) AddCopy();
            Arrange();
            return true;
        }

        /// <summary>Warps the Darts, from the first light on.</summary>
        public void Play(WarpWay way)
        {
            if (!Offered) return;

            End();
            held = false;
            Begin(way);
        }

        /// <summary>Holds the warp under way at a moment, in seconds since the foremost Dart's jump; until it is played again.</summary>
        public void Hold(float seconds)
        {
            if (!Running || away > 0.0) return;

            held = true;
            moment = warp.FirstJumpAt + seconds;
        }

        /// <summary>Moves on by a frame. The copies do what the model does.</summary>
        public void Tick(float passed, DartThrust thrust, float heat)
        {
            if (darts.Count > 1) FollowModel(passed, thrust, heat);
            if (!Running) return;

            if (warp.Sounds != null) warp.Sounds.SetPace(held ? 0f : Pace);
            float step = held ? 0f : passed * Pace;
            if (away > 0.0)
            {
                away -= step;
                if (away <= 0.0) Begin(WarpWay.Arriving);
                return;
            }

            moment += step;
            warp.Show(moment, step);
            foreach (IClockControl clock in clocks) clock?.Advance(step);
            if (held || moment < warp.Seconds) return;

            warp.Stop();
            if (warp.Way == WarpWay.Leaving) away = Mathf.Max(awaySeconds, 0.001f);
            else Running = false;
        }

        void Begin(WarpWay way)
        {
            moment = 0.0;
            away = 0.0;
            Running = warp.Begin(way, darts);
        }

        // Every Dart is back at once.
        void End()
        {
            warp.Stop();
            if (warp.Sounds != null) warp.Sounds.Silence();
            Running = false;
            away = 0.0;
            foreach (GameObject dart in darts) dart.SetActive(true);
        }

        void FollowModel(float passed, DartThrust thrust, float heat)
        {
            Color paint = paints[0] != null ? paints[0].Paint : default;
            for (int i = 1; i < darts.Count; i++)
            {
                if (paints[i] != null && paints[i].Paint != paint) paints[i].Paint = paint;
                if (Running) continue;

                engines[i].ShowThrust(thrust, heat);
                clocks[i]?.Advance(passed);
            }
        }

        void AddCopy()
        {
            GameObject model = darts[0];
            GameObject copy = Instantiate(source, model.transform.parent);
            copy.name = source.name + " " + (darts.Count + 1);
            foreach (Transform part in copy.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = model.layer;
            Add(copy);
            clocks[darts.Count - 1]?.TakeClock();
        }

        void Add(GameObject dart)
        {
            darts.Add(dart);
            engines.Add(dart.GetComponentInChildren<IFlightControl>(true));
            clocks.Add(dart.GetComponentInChildren<IClockControl>(true));
            paints.Add(dart.GetComponentInChildren<IPaintControl>(true));
        }

        // An arrow whose rows have 1, 3, 5... Darts, its middle where a Dart alone lies. The models fly along +X.
        void Arrange()
        {
            Vector3 middle = Vector3.zero;
            for (int i = 0; i < darts.Count; i++) middle += PlaceOf(i);
            middle /= darts.Count;
            float farthest = 0f;
            for (int i = 0; i < darts.Count; i++)
            {
                Vector3 from = PlaceOf(i) - middle;
                darts[i].transform.localPosition = from * Length;
                farthest = Mathf.Max(farthest, from.magnitude);
            }

            // What a warp pushes away spreads farther than the Darts, and fades.
            Reach = (farthest + 1.5f) * Length;
        }

        Vector3 PlaceOf(int i)
        {
            var row = (int)Mathf.Sqrt(i);
            int beside = i - row * row;
            // From the middle of the row outward, to one side and the other.
            int side = (beside + 1) / 2 * (beside % 2 == 0 ? 1 : -1);
            // A little higher or lower, each in its own way, as nobody holds a place to a hair.
            float height = 0.12f * Mathf.Sin(row * 2.1f + side * 1.7f);
            return new Vector3(-apart.x * row - 0.25f * Mathf.Abs(side), apart.y * side, row == 0 ? 0f : height);
        }
    }
}
