using System.Collections.Generic;
using Squadra.HomeBase;
using UnityEngine;
using Random = System.Random;

namespace Squadra
{
    /// <summary>
    /// The small life of the base: trams going from stop to stop on the outer ring, carts on the ring and the roads, and
    /// the crew walking about. It reads its ways from the marks in the wheel's model (<c>Road.*.A</c> and <c>.B</c>,
    /// <c>Track</c>, <c>Stop.*</c>, <c>Walk.*</c>), so a road or a platform added there gets its traffic by itself. All of it follows
    /// from the time alone: it runs on real time, whatever the game speed, and allocates nothing.
    /// </summary>
    public sealed class BaseTraffic : MonoBehaviour
    {
        const string RoadPrefix = "Road.";
        const string DockPrefix = "Dock.";
        const string TrackName = "Track";
        const string StopPrefix = "Stop.";
        const string WalkPrefix = "Walk.";
        const float FullTurn = 2f * Mathf.PI;
        static readonly int TramStopsId = Shader.PropertyToID("_TramStops");
        // The most trams, as in HomeBaseHull.shader.
        const int MostTrams = 6;
        static readonly Matrix4x4 Outward = Matrix4x4.Rotate(Quaternion.Euler(0f, 90f, 0f));

        // How far before a road's end a cart climbs from the road onto the platform's floor, as a share of the road.
        const float Climb = 0.12f;

        // How far outside the circle walked on a platform its edge is well passed.
        const float ClearOfPlatform = 0.35f;

        // Somebody on foot, going to and fro along a part of a circle.
        struct Walker
        {
            public Vector3 Centre;
            public float Radius;
            public float From;
            public float Way;
            public StopAndGo Pace;
            public double Ahead;
        }

        struct RoadCart
        {
            public RoadLoop Loop;
            public float StartHeight;
            public float EndHeight;
            public StopAndGo Pace;
            public double Ahead;
        }

        [Tooltip("The wheel, whose model carries the marks of the roads, the track and the docks.")]
        [SerializeField] Transform wheel;
        [Tooltip("What everything here is made of; it has to allow GPU instancing.")]
        [SerializeField] Material material;

        [Header("Trams on the ring")]
        [SerializeField] GameObject tramCar;
        [Range(0, MostTrams)]
        [SerializeField] int trams = 3;
        [Range(1, 8)]
        [SerializeField] int carsInTram = 4;
        [Min(0.1f)]
        [SerializeField] float carSpacing = 0.56f;
        [Tooltip("Units a second between two stops.")]
        [Min(0.05f)]
        [SerializeField] float tramSpeed = 0.75f;
        [Tooltip("Seconds a tram takes to get up to that, and to slow down.")]
        [Min(0.1f)]
        [SerializeField] float setOffSeconds = 3f;
        [Min(0f)]
        [SerializeField] float stopSeconds = 5f;

        [Header("Carts")]
        [SerializeField] GameObject cart;
        [Tooltip("On the ring, half of them each way.")]
        [Range(0, 60)]
        [SerializeField] int ringCarts = 14;
        [Tooltip("How far from the ring's middle they drive: on the outer side, and on the inner one.")]
        [SerializeField] Vector2 ringLanes = new Vector2(9.565f, 9.183f);
        [Tooltip("Units a second. One unit is about 25 meters.")]
        [Min(0f)]
        [SerializeField] float cartSpeed = 0.42f;
        [Tooltip("The least and the most seconds a cart is loaded and unloaded at the ends of its road.")]
        [SerializeField] Vector2 cartWaits = new Vector2(6f, 14f);
        [Tooltip("Roads shorter than this have none.")]
        [Min(0.1f)]
        [SerializeField] float shortestRoad = 0.9f;
        [Tooltip("How far the middle of a lane lies from the middle of a road.")]
        [Min(0.01f)]
        [SerializeField] float roadLane = 0.13f;

        [Header("The crew")]
        [SerializeField] GameObject crewMember;
        [Tooltip("On each platform, for every unit of its radius.")]
        [Range(0f, 10f)]
        [SerializeField] float crewOnPlatform = 3f;
        [Range(0, 100)]
        [SerializeField] int crewOnRing = 26;
        [Tooltip("How far from the ring's middle they walk: on the outer side, and on the inner one.")]
        [SerializeField] Vector2 ringWalks = new Vector2(9.655f, 9.095f);
        [Min(0.001f)]
        [SerializeField] float walkSpeed = 0.055f;
        [SerializeField] int seed = 12;

        readonly List<Walker> walkers = new List<Walker>();
        readonly List<RoadCart> roadCarts = new List<RoadCart>();
        // The stops that expect a tram, and how much: their lamps light up for it.
        readonly Vector4[] tramStops = new Vector4[MostTrams];
        TrafficBatch tramBatch;
        TrafficBatch cartBatch;
        TrafficBatch crewBatch;
        RingLine line;
        float trackRadius;
        float trackHeight;
        double clock;

        void Start()
        {
            Transform track = wheel != null ? wheel.Find(TrackName) : null;
            if (track == null || material == null || tramCar == null || cart == null || crewMember == null)
            {
                Debug.LogError("Squadra: the base's traffic lacks its models or the wheel's marks. Run Squadra > Build Base of Operations Scene.", this);
                enabled = false;
                return;
            }

            var random = new Random(seed);
            Vector3 onTrack = track.localPosition;
            trackRadius = new Vector2(onTrack.x, onTrack.z).magnitude;
            trackHeight = onTrack.y;
            List<float> stops = FindStops();
            if (stops.Count > 1) line = new RingLine(stops, trackRadius, tramSpeed, setOffSeconds, stopSeconds);
            else trams = 0;
            FindRoads(random);
            SendCrew(random);

            var within = new Bounds(wheel.position, Vector3.one * 60f);
            tramBatch = new TrafficBatch(tramCar, material, trams * carsInTram, within, true);
            cartBatch = new TrafficBatch(cart, material, ringCarts + roadCarts.Count, within, true);
            crewBatch = new TrafficBatch(crewMember, material, walkers.Count, within, false);
            // Somewhere in the middle of the day, not with everybody setting off at once.
            clock = 1000.0 + random.NextDouble() * 1000.0;
        }

        // Where the roads meet the ring, so the trams stop where somebody wants to get on.
        List<float> FindStops()
        {
            var stops = new List<float>();
            foreach (Transform mark in wheel)
                if (mark.name.StartsWith(StopPrefix, System.StringComparison.Ordinal)) stops.Add(Angle(mark.localPosition));
            return stops;
        }

        static float Angle(Vector3 point) => Mathf.Atan2(point.z, point.x);

        void FindRoads(Random random)
        {
            foreach (Transform start in wheel)
            {
                if (!start.name.StartsWith(RoadPrefix, System.StringComparison.Ordinal) || !start.name.EndsWith(".A", System.StringComparison.Ordinal))
                    continue;

                Transform end = wheel.Find(start.name.Substring(0, start.name.Length - 1) + "B");
                if (end == null) continue;

                Vector3 a = start.localPosition;
                Vector3 b = end.localPosition;
                var loop = new RoadLoop(new System.Numerics.Vector2(a.x, a.z), new System.Numerics.Vector2(b.x, b.z), roadLane);
                if (Vector3.Distance(a, b) < shortestRoad) continue;

                // Out to the far end, round to the lane back and a wait there, and the same again the other way.
                float ride = 0.5f * loop.Length / (cartSpeed * Range(random, 0.7f, 0.9f));
                roadCarts.Add(new RoadCart
                {
                    Loop = loop,
                    StartHeight = a.y,
                    EndHeight = b.y,
                    Pace = new StopAndGo(ride, Range(random, cartWaits.x, cartWaits.y)),
                    Ahead = Range(random, 0f, 500f),
                });
            }
        }

        void SendCrew(Random random)
        {
            for (int i = 0; i < crewOnRing; i++)
                AddWalker(random, Vector3.zero, i % 2 == 0 ? ringWalks.x : ringWalks.y);
            foreach (Transform walk in wheel)
            {
                if (!walk.name.StartsWith(WalkPrefix, System.StringComparison.Ordinal)) continue;

                // The mark lies on the circle they walk, at the height of the floor there.
                Transform dock = wheel.Find(DockPrefix + walk.name.Substring(WalkPrefix.Length));
                if (dock == null) continue;

                Vector3 middle = dock.localPosition;
                Vector3 there = walk.localPosition;
                float radius = Flat(there - middle).magnitude;
                middle.y = there.y;
                int count = Mathf.RoundToInt(crewOnPlatform * radius);
                for (int i = 0; i < count; i++) AddWalker(random, middle, radius);
            }
        }

        void AddWalker(Random random, Vector3 centre, float radius)
        {
            float distance = Mathf.Min(Range(random, 0.25f, 1.6f), radius);
            float from = Range(random, 0f, FullTurn);
            float way = distance / radius;
            // The ring round the citadel runs into a platform, whose floor lies higher: nobody walks on under it.
            for (int tries = 0; tries < 20 && RunsIntoPlatform(centre, radius, from, way); tries++) from = Range(random, 0f, FullTurn);
            walkers.Add(new Walker
            {
                Centre = centre,
                Radius = radius + Range(random, -0.012f, 0.012f),
                From = from,
                Way = way,
                Pace = new StopAndGo(distance / (walkSpeed * Range(random, 0.8f, 1.15f)), Range(random, 2f, 14f)),
                Ahead = Range(random, 0f, 500f),
            });
        }

        bool RunsIntoPlatform(Vector3 centre, float radius, float from, float way)
        {
            foreach (Transform walk in wheel)
            {
                if (!walk.name.StartsWith(WalkPrefix, System.StringComparison.Ordinal)) continue;

                Transform dock = wheel.Find(DockPrefix + walk.name.Substring(WalkPrefix.Length));
                if (dock == null || Flat(dock.localPosition - centre).magnitude < 0.01f) continue;

                float reach = Flat(walk.localPosition - dock.localPosition).magnitude + ClearOfPlatform;
                for (int i = 0; i <= 4; i++)
                {
                    float angle = from + way * i / 4f;
                    var point = new Vector3(centre.x + Mathf.Cos(angle) * radius, 0f, centre.z + Mathf.Sin(angle) * radius);
                    if (Flat(point - dock.localPosition).magnitude < reach) return true;
                }
            }

            return false;
        }

        static Vector2 Flat(Vector3 way) => new Vector2(way.x, way.z);

        static float Range(Random random, float from, float to) => from + (to - from) * (float)random.NextDouble();

        void Update()
        {
            clock += Time.unscaledDeltaTime;
            Matrix4x4 at = wheel.localToWorldMatrix;
            DriveTrams(at);
            DriveCarts(at);
            WalkCrew(at);
            tramBatch.Draw();
            cartBatch.Draw();
            crewBatch.Draw();
        }

        void DriveTrams(Matrix4x4 at)
        {
            for (int t = 0; t < trams; t++)
            {
                double now = clock + t * line.RoundSeconds / trams;
                float head = line.At(now);
                float stop = line.StopNear(now, out float there);
                tramStops[t] = at.MultiplyPoint3x4(new Vector3(Mathf.Cos(stop) * trackRadius, 0f, Mathf.Sin(stop) * trackRadius));
                tramStops[t].w = there;
                for (int c = 0; c < carsInTram; c++)
                    tramBatch.Places[t * carsInTram + c] = at * OnCircle(trackRadius, trackHeight, head - c * carSpacing / trackRadius, 1f);
            }

            Shader.SetGlobalVectorArray(TramStopsId, tramStops);
        }

        void OnDestroy()
        {
            // Other scenes draw the same hull.
            System.Array.Clear(tramStops, 0, tramStops.Length);
            Shader.SetGlobalVectorArray(TramStopsId, tramStops);
        }

        void DriveCarts(Matrix4x4 at)
        {
            for (int i = 0; i < ringCarts; i++)
            {
                bool outer = i % 2 == 0;
                float radius = outer ? ringLanes.x : ringLanes.y;
                float way = outer ? 1f : -1f;
                // Not quite evenly spaced, so they don't look like a chain.
                float start = (i + 0.35f * Mathf.Sin(i * 2.4f)) / Mathf.Max(ringCarts, 1) * FullTurn;
                float gone = Mathf.Repeat((float)(clock * cartSpeed / radius % FullTurn), FullTurn);
                cartBatch.Places[i] = at * OnCircle(radius, 0f, start + way * gone, way);
            }

            for (int i = 0; i < roadCarts.Count; i++)
            {
                RoadCart one = roadCarts[i];
                one.Loop.At(one.Pace.At(clock + one.Ahead, 2) * 0.5f * one.Loop.Length, out System.Numerics.Vector2 point,
                    out System.Numerics.Vector2 way, out float share);
                float height = one.StartHeight * Mathf.SmoothStep(1f, 0f, share / Climb)
                    + one.EndHeight * Mathf.SmoothStep(1f, 0f, (1f - share) / Climb);
                cartBatch.Places[ringCarts + i] = at * Matrix4x4.TRS(new Vector3(point.X, height, point.Y),
                    Quaternion.LookRotation(new Vector3(way.X, 0f, way.Y)), Vector3.one);
            }
        }

        void WalkCrew(Matrix4x4 at)
        {
            for (int i = 0; i < walkers.Count; i++)
            {
                Walker one = walkers[i];
                float leg = one.Pace.At(clock + one.Ahead, 2);
                bool back = leg > 1f;
                float share = back ? 2f - leg : leg;
                float angle = one.From + share * one.Way;
                Matrix4x4 step = OnCircle(one.Radius, 0f, angle, back ? -1f : 1f);
                // Standing still, they look out over the edge.
                if (share <= 0f || share >= 1f) step *= Outward;
                crewBatch.Places[i] = at * Matrix4x4.Translate(one.Centre) * step;
            }
        }

        // A place on a circle round the middle, facing along it: anticlockwise from above for a way of 1.
        static Matrix4x4 OnCircle(float radius, float height, float angle, float way)
        {
            float c = Mathf.Cos(angle);
            float s = Mathf.Sin(angle);
            return Matrix4x4.TRS(new Vector3(c * radius, height, s * radius), Quaternion.LookRotation(new Vector3(-s * way, 0f, c * way)), Vector3.one);
        }
    }
}
