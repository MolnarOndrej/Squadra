using System.Collections.Generic;
using Squadra.Simulation;
using Squadra.Visuals;
using UnityEngine;
using Point = System.Numerics.Vector2;

namespace Squadra
{
    /// <summary>A deterministic, staggered fleet. Plan once at launch and sample by match time.
    /// A change of deadline or destination replans only the remaining flight.</summary>
    sealed class DartSwarm
    {
        struct Departure
        {
            public float Angle;
            public float Radius;
            public float Speed;
            public float Laid;
            public float Heading;
            public float Roll;
            public float Heat;
            public float Size;
            public bool Low;
        }

        readonly Departure[] departures;
        readonly Vector2 center;
        readonly WorldOrbit orbit;
        readonly float clear; // from here on a hull no longer overlaps the world it leaves
        readonly double gatherShare;
        readonly float gatherSeconds;
        readonly float cooling;
        float elapsed;
        float gathering = 1f;
        readonly DartTrip[] trips;
        readonly Vector2[] offsets;
        readonly FlightSample[] samples;
        readonly FlightPath path;
        readonly int upper;
        readonly float lead;
        readonly Vector2 origin;
        readonly Quaternion course;
        readonly float distance;
        double duration;
        double plannedAt;
        float standoff;

        public Vector2 Direction => path.Direction;
        public int Count => offsets.Length;
        public Vector3 LabelPosition { get; private set; }

        public DartSwarm(Fleet fleet, int count, WorldView source, WorldView target,
            WorldState targetState, FleetStyle style, bool launching = false)
        {
            path = new FlightPath(source, target);
            course = Quaternion.AngleAxis(Mathf.Atan2(Direction.y, Direction.x) * Mathf.Rad2Deg, Vector3.forward);
            float span = Mathf.Max(0f, Vector2.Dot(path.End - path.Start, Direction));
            samples = new FlightSample[count];
            offsets = new Vector2[count];
            upper = count > 32 ? count - Mathf.RoundToInt(count * 0.41f) : count;
            Arrange(fleet.Id, style);
            // Keep the entire file clear of the two worlds, leaving room to fly on short routes.
            float tail = 0f;
            foreach (Vector2 offset in offsets)
            {
                float along = Vector2.Dot(offset, Direction);
                lead = Mathf.Max(lead, along);
                tail = Mathf.Max(tail, -along);
            }
            standoff = Standoff(fleet.Faction, targetState, style);
            duration = fleet.Duration;
            if (launching)
            {
                center = source.Position;
                orbit = source.Orbit;
                clear = source.BodyRadius + 0.6f * style.DartLength;
                departures = new Departure[count];
                cooling = style.Look.HeatSeconds;
            }

            // Coincident worlds have no travel time. Fleet.Progress is already one,
            // so hold the formation at the target orbit until the match reports arrival.
            if (duration <= 0)
            {
                origin = path.End - Direction * standoff;
                Place(fleet, targetState, style);
                return;
            }

            float launch = Mathf.Min(tail, span * 0.3f);
            origin = path.Start + Direction * launch;
            distance = span - launch;
            FlightSettings flight = style.Look.Flight;
            if (launching)
            {
                // Shorten the rendezvous first on tight routes. Allow enough time for
                // the far side of the orbit to turn even when the trip becomes a hop.
                double spare = duration - flight.FlipSeconds - flight.ArrivalSeconds - flight.BurnSeconds;
                double gather = System.Math.Min(0.9, duration * 0.24);
                gather = System.Math.Min(gather, System.Math.Max(0.35, spare * 0.8));
                gatherSeconds = (float)gather;
                gatherShare = gather / duration;
                plannedAt = gather;
            }

            trips = new DartTrip[count];
            for (int i = 0; i < count; i++)
            {
                trips[i] = new DartTrip(default, Destination(), duration - plannedAt, flight, i + 1, style.Look.HeatSeconds);
            }

            if (!launching) Place(fleet, targetState, style);
        }

        public Vector2 Slot(int index) => origin + offsets[index] - center;

        public void Depart(int i, Vector2 position, float laid, float speed, float heading, float roll, float heat,
            float size, bool low)
        {
            Vector2 offset = DartFormations.PlaceAt(orbit, position - center, laid);
            departures[i] = new Departure
            {
                Angle = Mathf.Atan2(offset.y, offset.x),
                Radius = offset.magnitude,
                Speed = speed,
                Laid = laid,
                Heading = heading,
                Roll = roll,
                Heat = heat,
                Size = Mathf.Clamp01(size),
                Low = low
            };
        }

        // Stagger adjacent files, then take slots from the centre of a tapered ellipse.
        void Arrange(int seed, FleetStyle style)
        {
            var slots = new List<Vector2>();
            int span = Mathf.CeilToInt(Mathf.Sqrt(upper));
            for (int i = -span; i <= span; i++)
                for (int j = -span; j <= span; j++)
                    slots.Add(new Vector2(style.FileSpacing * (i + 0.5f * (j & 1)) + 0.096f * Mathf.Sin(j * 2.26f),
                        style.RankSpacing * j));
            slots.Sort((a, b) => Weight(a).CompareTo(Weight(b)));
            var random = new System.Random(seed * 7919 + 17);
            float Jitter() => (float)random.NextDouble() - 0.5f;
            var normal = new Vector2(-Direction.y, Direction.x);
            int paired = 0;
            for (int i = 0; i < upper; i++)
            {
                Vector2 slot = slots[i];
                offsets[i] = Direction * (slot.x + 0.044f * Jitter()) + normal * (slot.y + 0.051f * Jitter());
                if (paired >= (i + 1) * (Count - upper) / upper) continue;
                offsets[upper + paired] = offsets[i] - Direction * (0.084f + 0.055f * Mathf.Sin(paired * 1.73f))
                    + normal * (0.087f + 0.02f * Mathf.Cos(paired * 2.4f));
                paired++;
            }
        }

        static float Weight(Vector2 v)
        {
            float across = 1.68f * v.y / Mathf.Clamp(1f + 0.52f * v.x, 0.38f, 1.24f);
            return v.x * v.x + across * across;
        }

        // Plan on local +X so the two half-turns are pure pitches even on a diagonal course.
        FlightState Destination()
        {
            return new FlightState(new Point(Mathf.Max(distance * 0.3f, distance - standoff), 0f), 0);
        }

        float Standoff(Faction faction, WorldState target, FleetStyle style)
        {
            if (target.Fighting)
            {
                if (target.Arriving != faction) return lead;
                // Reinforcements wait behind the existing rows, clear even at the head of the swarm.
                return style.FrontGap + 2f * style.RowSpacing + lead + 0.5f;
            }
            return target.Darts > 0 && target.Occupant != faction ? lead + style.FrontGap + style.RowSpacing : lead;
        }

        public void Place(Fleet fleet, WorldState target, FleetStyle style)
        {
            elapsed = (float)fleet.Elapsed;
            double launch = gatherShare * fleet.Duration;
            gathering = launch > 0 ? Mathf.Clamp01((float)(fleet.Elapsed / launch)) : 1f;
            float gap = Standoff(fleet.Faction, target, style);
            if ((duration != fleet.Duration || standoff != gap) && fleet.Remaining > 0)
            {
                standoff = gap;
                double now = System.Math.Max(0, fleet.Elapsed / fleet.Duration * duration - plannedAt);
                plannedAt = System.Math.Max(fleet.Elapsed, launch);
                for (int i = 0; i < Count; i++)
                    trips[i] = trips[i].Retime(now, fleet.Duration - plannedAt, Destination());
                duration = fleet.Duration;
            }

            float x = 0f;
            float top = float.NegativeInfinity;
            for (int i = 0; i < Count; i++)
            {
                if (trips != null) samples[i] = trips[i].Sample(System.Math.Max(0, fleet.Elapsed - plannedAt));
                // Reserve the count above the outgoing file. Following the highest ship
                // around the far side would sweep the label across the world and HUD.
                Vector2 point = gathering < 1f ? origin + offsets[i] : Position(i);
                x += point.x;
                top = Mathf.Max(top, point.y);
            }
            LabelPosition = new Vector3(x / Count, top + style.LabelGap, DartPlanes.LabelDepth);
        }

        public Vector2 Position(int index) => Position(index, out _);

        // A ship leaving from behind its world has to clear the edge before it is drawn in front.
        Vector2 Position(int index, out bool behind)
        {
            behind = false;
            if (gathering < 1f)
            {
                Departure from = departures[index];
                Vector2 slot = Slot(index);
                float turn = Mathf.DeltaAngle(from.Angle * Mathf.Rad2Deg, Mathf.Atan2(slot.y, slot.x) * Mathf.Rad2Deg);
                float t = Mathf.SmoothStep(0f, 1f, gathering);
                float carry = gatherSeconds * gathering * (1f - gathering) * (1f - gathering);
                float angle = from.Angle + from.Speed * carry + turn * Mathf.Deg2Rad * t;
                // Clear the limb before moving out to the leading ranks.
                float outward = Mathf.Lerp(t, t * t, Mathf.Abs(turn) / 180f);
                float laid = from.Laid * (1f - t);
                // On a short route the last ranks form up over the world. They come round its edge first.
                if (from.Laid > 0f && slot.magnitude < clear)
                {
                    laid = from.Laid * (1f - Mathf.SmoothStep(0f, 1f, gathering / 0.6f));
                    outward = Mathf.SmoothStep(0f, 1f, (gathering - 0.5f) / 0.5f);
                }
                Vector2 place = DartFormations.Polar(angle, Mathf.Lerp(from.Radius, slot.magnitude, outward));
                behind = DartFormations.Behind(orbit, place, laid);
                return center + DartFormations.Seen(orbit, place, laid);
            }
            Point p = samples[index].State.Position;
            return origin + offsets[index] + Direction * p.X;
        }

        public bool Lower(int index) => index >= upper;

        public float Heat(int index)
        {
            float heat = (float)samples[index].Heat;
            if (departures == null) return heat;
            return Mathf.Max(heat, departures[index].Heat - elapsed / cooling);
        }

        public void Draw(DartPlanes bodies, Faction faction, FleetStyle style)
        {
            Color paint = Palette.Of(faction).linear;
            float headingDegrees = Mathf.Atan2(Direction.y, Direction.x) * Mathf.Rad2Deg;
            for (int i = 0; i < Count; i++)
            {
                if (gathering < 1f)
                {
                    Departure from = departures[i];
                    float t = Mathf.SmoothStep(0f, 1f, gathering);
                    float heading = Mathf.LerpAngle(from.Heading * Mathf.Rad2Deg, headingDegrees, t);
                    Quaternion pose = DartFormations.Pose(orbit, heading * Mathf.Deg2Rad, from.Laid * (1f - t))
                        * Quaternion.AngleAxis(from.Roll * (1f - t), Vector3.right);
                    Vector2 position = Position(i, out bool behind);
                    bodies.Add(position, pose, style.DartLength * Mathf.Lerp(from.Size, 1f, t),
                        paint, t < 0.5f ? from.Low : Lower(i), behind, default, Heat(i));
                    continue;
                }

                var q = samples[i].State.Rotation;
                bodies.Add(Position(i), course * new Quaternion(q.X, q.Y, q.Z, q.W), style.DartLength, paint,
                    Lower(i), false, samples[i].Thrust, Heat(i));
            }
        }
    }
}
