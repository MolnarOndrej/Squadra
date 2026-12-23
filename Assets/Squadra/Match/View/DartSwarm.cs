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
        public int Count => trips.Length;
        public Vector3 LabelPosition { get; private set; }

        public DartSwarm(Fleet fleet, int count, WorldView source, WorldView target,
            WorldState targetState, FleetStyle style)
        {
            path = new FlightPath(source, target);
            course = Quaternion.AngleAxis(Mathf.Atan2(Direction.y, Direction.x) * Mathf.Rad2Deg, Vector3.forward);
            float span = Mathf.Max(0f, Vector2.Dot(path.End - path.Start, Direction));
            trips = new DartTrip[count];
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
            float launch = Mathf.Min(tail, span * 0.3f);
            origin = path.Start + Direction * launch;
            distance = span - launch;
            standoff = Standoff(fleet.Faction, targetState, style);
            duration = fleet.Duration;
            FlightSettings flight = style.Look.Flight;
            for (int i = 0; i < count; i++)
            {
                trips[i] = new DartTrip(default, Destination(), duration, flight, i + 1, style.Look.HeatSeconds);
            }
            Place(fleet, targetState, style);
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
            float gap = Standoff(fleet.Faction, target, style);
            if ((duration != fleet.Duration || standoff != gap) && fleet.Remaining > 0)
            {
                standoff = gap;
                double now = System.Math.Max(0, fleet.Elapsed / fleet.Duration * duration - plannedAt);
                for (int i = 0; i < Count; i++)
                    trips[i] = trips[i].Retime(now, fleet.Remaining, Destination());
                duration = fleet.Duration;
                plannedAt = fleet.Elapsed;
            }

            float x = 0f;
            float top = float.NegativeInfinity;
            for (int i = 0; i < Count; i++)
            {
                samples[i] = trips[i].Sample(fleet.Elapsed - plannedAt);
                Vector2 point = Position(i);
                x += point.x;
                top = Mathf.Max(top, point.y);
            }
            LabelPosition = new Vector3(x / Count, top + style.LabelGap, DartPlanes.LabelDepth);
        }

        public Vector2 Position(int index)
        {
            Point p = samples[index].State.Position;
            return origin + offsets[index] + Direction * p.X;
        }

        public bool Lower(int index) => index >= upper;
        public float Heat(int index) => (float)samples[index].Heat;

        public void Draw(DartPlanes bodies, Faction faction, FleetStyle style)
        {
            Color paint = Palette.Of(faction).linear;
            for (int i = 0; i < Count; i++)
            {
                var q = samples[i].State.Rotation;
                bodies.Add(Position(i), course * new Quaternion(q.X, q.Y, q.Z, q.W), style.DartLength, paint,
                    Lower(i), samples[i].Thrust, Heat(i));
            }
        }
    }
}
