using System.Collections.Generic;
using Squadra.Simulation;
using Squadra.Visuals;
using UnityEngine;
using Point = System.Numerics.Vector2;

namespace Squadra
{
    /// <summary>A deterministic, staggered fleet. Plan once at launch and sample by match time.
    /// A change of deadline replans only the remaining flight. Against defenders the Darts leave the formation
    /// at the end and glide into their ranks, so that the battle starts with everyone in place.</summary>
    sealed class DartSwarm
    {
        struct Departure
        {
            public DartDeparture Way;
            public float Heat;
            public float Size;
            public bool Low;
        }

        // A Dart on its way out of the formation into the ranks, or back.
        struct Bound
        {
            public Vector2 Place;
            public Vector2 Pace; // how fast it goes on from there once the fleet has arrived
            public float From; // the headings it turns from and to
            public float To;
            public bool WasLow;
            public bool Low;
            public DartCarry Carry;
        }

        // A fleet brakes down to this share of its mean speed, and glides in nose first.
        const float GlideShare = 0.8f;
        const float FastestGlide = 1.4f;

        // Of its glide, what an attacker still has as it passes its rank, when the battle starts.
        const float AttackShare = 0.75f;

        // How far from the orbit the foremost Dart still is when a fleet may land.
        const float Berth = 0.1f;

        // A fleet with time to spare builds up its speed and sheds it again over this share of the free flight.
        const double BurnShare = 0.4;
        const double LongestBurn = 1.1;

        // The share of a trip a ship may take to turn to its course, and the quickest its half-turns get.
        const double TurnShare = 0.24;
        const double QuickestFlip = 0.43;

        readonly Departure[] departures;
        readonly Vector2 center;
        readonly WorldOrbit orbit;
        readonly float clear; // from here on a hull no longer overlaps the world it leaves
        readonly float turning;
        readonly float cooling;
        readonly double planned;
        readonly float launchRoom;
        readonly FlightSettings flight;
        double elapsed;
        readonly DartTrip[] trips;
        readonly double[] startsAt;
        readonly Vector2[] offsets;
        readonly FlightSample[] samples;
        readonly FlightPath path;
        readonly int upper;
        readonly float lead;
        readonly Vector2 origin;
        readonly float course;
        readonly float distance;
        readonly WorldView target;
        readonly DartRanks ranks;
        readonly float glide;
        readonly double window; // before it arrives, the time in which it forms up
        readonly float room;    // from the target, where its trip was planned to end
        readonly Bound[] bounds;
        readonly Vector2[] here;
        readonly Vector2[] moving;
        double duration;
        double now = -1;

        // The end moves when the target changes hands or its defenders become more.
        float standoff;
        DartCarry shift;
        double shifted;

        bool ranked;
        bool carried;
        int faced;
        double since;
        int measured = -1;
        float depth;

        public Vector2 Direction => path.Direction;

        /// <summary>How far into its flight the fleet was last placed.</summary>
        public double Placed => now;

        public int Count => offsets.Length;
        public Vector3 LabelPosition { get; private set; }

        public DartSwarm(Fleet fleet, int count, WorldView source, WorldView target,
            WorldState targetState, DartDisplay display, DartRanks ranks, FleetStyle style, bool launching = false)
        {
            this.target = target;
            this.ranks = ranks;
            path = new FlightPath(source, target);
            course = Mathf.Atan2(Direction.y, Direction.x);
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
            duration = planned = fleet.Duration;
            cooling = style.Look.HeatSeconds;
            if (launching)
            {
                center = source.Position;
                orbit = source.Orbit;
                clear = source.BodyRadius + 0.6f * style.DartLength;
                departures = new Departure[count];
            }

            // Coincident worlds have no travel time. Fleet.Progress is already one,
            // so hold the formation at the target orbit until the match reports arrival.
            if (duration <= 0)
            {
                standoff = room = Standoff(fleet.Faction, targetState, display, style);
                origin = path.End - Direction * standoff;
                Place(fleet, targetState, display, style);
                return;
            }

            float launch = Mathf.Min(tail, span * 0.3f);
            flight = style.Look.Flight;
            if (launching)
            {
                // On a short trip the half-turns are quicker, so that the main drive still has time to burn. Without it
                // a ship hops on its thrusters, which stops it over the world it leaves and shows it edge-on.
                double half = flight.FlipSeconds + flight.GlideSeconds;
                double spare = duration * (1 - TurnShare) - 1.5 * flight.BurnSeconds;
                if (spare < half) flight = flight.Hurried(System.Math.Max(QuickestFlip, spare / half));
            }
            double free = duration - flight.FlipSeconds - flight.GlideSeconds;
            if (launching)
            {
                // Shorten the turn first on tight routes. Allow enough time for
                // the far side of the orbit to turn even when the trip becomes a hop.
                double turn = System.Math.Min(1.1, duration * TurnShare);
                turn = System.Math.Min(turn, System.Math.Max(0.35, (free - flight.BurnSeconds) * 0.8));
                turning = (float)turn;
                free -= turn;
                // Every Dart flies from where it is, so the formation starts out from around the world itself.
                origin = center;
                launchRoom = source.OrbitRadius + launch;
                distance = span + source.OrbitRadius;
            }
            else
            {
                origin = path.Start + Direction * launch;
                distance = span - launch;
            }
            flight = flight.WithBurn(System.Math.Min(LongestBurn, System.Math.Max(flight.BurnSeconds, free * BurnShare)));

            glide = Mathf.Min(FastestGlide, GlideShare * distance / (float)duration);
            window = System.Math.Min(flight.GlideSeconds, 0.5 * duration);
            standoff = room = Standoff(fleet.Faction, targetState, display, style);

            trips = new DartTrip[count];
            startsAt = new double[count];
            bounds = new Bound[count];
            here = new Vector2[count];
            moving = new Vector2[count];
            if (launching) return;
            for (int i = 0; i < count; i++) Plan(i);
            Place(fleet, targetState, display, style);
        }

        void Plan(int i)
        {
            trips[i] = new DartTrip(default, Destination(), duration - startsAt[i], flight, i + 1, cooling, glide);
        }

        /// <summary>A Dart's place in the formation, from its middle.</summary>
        public Vector2 Slot(int index) => offsets[index];

        /// <summary>Has a Dart parked at the world it leaves set out. Every Dart needs it before the first frame.</summary>
        public void Depart(int i, in OrbitingDart from, float heat, float size, bool low)
        {
            var way = new DartDeparture(orbit, from, new Point(offsets[i].x, offsets[i].y),
                new Point(Direction.x, Direction.y), Destination().Position.X, turning, clear);
            departures[i] = new Departure { Way = way, Heat = heat, Size = Mathf.Clamp01(size), Low = low };
            if (trips == null) return;
            startsAt[i] = way.LeavesAfter;
            Plan(i);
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
            return new FlightState(new Point(Mathf.Max(distance * 0.3f, distance - room), 0f), 0);
        }

        static bool Meets(Faction faction, WorldState state) =>
            !state.Fighting && state.Darts > 0 && state.Occupant != faction;

        float Standoff(Faction faction, WorldState state, DartDisplay display, FleetStyle style)
        {
            // Reinforcements come in behind the existing rows, clear even at the head of the swarm.
            if (state.Fighting && state.Arriving == faction)
                return style.FrontGap + 2f * style.RowSpacing + lead + 0.5f;
            if (!Meets(faction, state)) return lead + Berth;

            // The glide carries a Dart to its rank with its speed falling all the way. That takes it less far than
            // the formation flies meanwhile.
            int defenders = DartFormations.StationedDots(state.Darts, display);
            if (measured != defenders)
            {
                measured = defenders;
                depth = 0f;
                for (int i = 0; i < Count; i++) depth -= Vector2.Dot(Rank(i, defenders, style, out _, out _), Direction) / Count;
            }
            return depth - target.OrbitRadius - (1f - AttackShare) * glide * (float)window / 3f;
        }

        // A place among the attackers, from the target world.
        Vector2 Rank(int index, int defenders, FleetStyle style, out float angle, out bool low)
        {
            DartFormations.FormationPlace(target, index, Count, defenders, course + Mathf.PI, false, style,
                out angle, out float radius, out low);
            return DartFormations.Polar(angle, radius);
        }

        /// <summary>Follows the fleet to where it is by now. Once it has arrived, what it finds there changes nothing.</summary>
        public void Place(Fleet fleet, WorldState state, DartDisplay display, FleetStyle style)
        {
            if (fleet.Remaining > 0 && trips != null)
            {
                bool retimed = duration != fleet.Duration;
                if (retimed) Retime(fleet);
                float gap = Standoff(fleet.Faction, state, display, style);
                if (gap != standoff) Shift(gap);

                bool meets = Meets(fleet.Faction, state) && fleet.Remaining <= window;
                if (meets != ranked || (meets && (retimed || faced != measured)))
                {
                    // They form up from the very moment it is due, whenever the frame comes.
                    if (meets) FormUp(System.Math.Max(now, System.Math.Max(0, duration - window)), style);
                    else BreakRanks(now);
                }
            }

            now = fleet.Elapsed;
            // The way out of orbit keeps to its own clock when the rest of the flight is retimed.
            elapsed = Clock(now);
            Vector2 middle = default;
            float top = float.NegativeInfinity;
            for (int i = 0; i < Count; i++)
            {
                if (trips != null) samples[i] = trips[i].Sample(System.Math.Max(0, now - startsAt[i]));
                Vector2 point = ranked || carried ? Position(i) : InFormation(i);
                middle += point;
                top = Mathf.Max(top, point.y);
            }
            middle /= Count;
            // The count waits above where the formation comes past, clear of the world and the HUD,
            // instead of following the Darts around.
            float flown = Vector2.Dot(middle - origin, Direction);
            float wait = 0.5f * (launchRoom - flown + Mathf.Sqrt((launchRoom - flown) * (launchRoom - flown) + 0.2f));
            Vector2 ahead = departures != null ? Direction * wait : default;
            LabelPosition = new Vector3(middle.x + ahead.x, top + ahead.y + style.LabelGap, DartPlanes.LabelDepth);
        }

        double Clock(double time) => duration > 0 ? time / duration * planned : 0;

        void Retime(Fleet fleet)
        {
            double before = fleet.Elapsed / fleet.Duration * duration;
            for (int i = 0; i < Count; i++)
            {
                double flown = System.Math.Max(0, before - startsAt[i]);
                startsAt[i] = System.Math.Max(fleet.Elapsed, startsAt[i] / duration * fleet.Duration);
                trips[i] = trips[i].Retime(flown, fleet.Duration - startsAt[i], Destination());
            }
            double left = duration - now;
            duration = fleet.Duration;
            double later = fleet.Elapsed - before;
            now += later;
            // Those among the ranks are still where they were, with more time to get there, or less.
            for (int i = 0; ranked && i < Count; i++) bounds[i].Place += bounds[i].Pace * (float)(duration - now - left);
            since += later;
            shifted += later;
        }

        // The whole formation moves over to another end of its flight, on top of the trips it is on.
        void Shift(float gap)
        {
            float ahead = Ahead(now);
            float speed = shift.Velocity((float)(now - shifted)).X;
            standoff = gap;
            shift = new DartCarry(new Point(ahead - (room - gap), 0f), new Point(speed, 0f),
                Mathf.Clamp((float)(duration - window - now), 0.6f, 2f));
            shifted = now;
        }

        // How much further than planned the formation has come.
        float Ahead(double time) => room - standoff + shift.Offset((float)(time - shifted)).X;

        // Every Dart heads for a rank near it, and is there when the fleet arrives.
        void FormUp(double at, FleetStyle style)
        {
            for (int i = 0; i < Count; i++)
            {
                here[i] = At(i, at, out moving[i]);
                Vector2 offset = here[i] - target.Position;
                ranks.Start(i, Mathf.Atan2(offset.y, offset.x), offset.magnitude, Lower(i));
                Vector2 rank = Rank(i, measured, style, out float angle, out bool low);
                ranks.Target(i, angle, rank.magnitude, low);
            }
            ranks.Assign(Count);
            float seconds = Mathf.Max(0.5f, (float)(duration - at));
            for (int i = 0; i < Count; i++)
            {
                Vector2 place = target.Position + Rank(ranks.Slot(i), measured, style, out float angle, out bool low);
                Vector2 pace = AttackShare * glide * DartFormations.Polar(angle, -1f);
                Head(i, at, place, pace, angle + Mathf.PI, low, seconds, true);
            }
            ranked = carried = true;
            faced = measured;
            since = at;
        }

        // There is nobody left to fight. Everyone goes back to where the formation has come meanwhile.
        void BreakRanks(double at)
        {
            for (int i = 0; i < Count; i++)
            {
                here[i] = At(i, at, out moving[i]);
                Vector2 place = Flying(i, at, out Vector2 velocity);
                Head(i, at, place, velocity, course, i >= upper, 1f, false);
            }
            ranked = false;
            carried = true;
            since = at;
        }

        void Head(int i, double at, Vector2 place, Vector2 velocity, float heading, bool low, float seconds, bool arrives)
        {
            float from = Facing(i, at);
            // The place among the ranks is where it is to be when the fleet arrives.
            Vector2 offset = here[i] - (arrives ? place + velocity * (float)(at - duration) : place);
            Vector2 speed = moving[i] - velocity;
            bounds[i] = new Bound
            {
                Place = place,
                Pace = velocity,
                From = from,
                To = from + Mathf.DeltaAngle(from * Mathf.Rad2Deg, heading * Mathf.Rad2Deg) * Mathf.Deg2Rad,
                WasLow = Lower(i),
                Low = low,
                Carry = new DartCarry(new Point(offset.x, offset.y), new Point(speed.x, speed.y), seconds)
            };
        }

        // Where a Dart is at a time, and how fast it moves.
        Vector2 At(int i, double time, out Vector2 velocity)
        {
            Vector2 position;
            if (ranked)
            {
                velocity = bounds[i].Pace;
                position = InRank(i, time);
            }
            else position = Flying(i, time, out velocity);
            if (!carried) return position;
            var past = (float)(time - since);
            Point offset = bounds[i].Carry.Offset(past);
            Point speed = bounds[i].Carry.Velocity(past);
            velocity += new Vector2(speed.X, speed.Y);
            return position + new Vector2(offset.X, offset.Y);
        }

        Vector2 InRank(int i, double time) => bounds[i].Place + bounds[i].Pace * (float)(time - duration);

        // The same for its place in the formation.
        Vector2 Flying(int i, double time, out Vector2 velocity)
        {
            const double Moment = 1.0 / 64;
            Vector2 position = Flying(i, time);
            velocity = (position - Flying(i, time - Moment)) / (float)Moment;
            return position;
        }

        Vector2 Flying(int i, double time)
        {
            return InFormation(i, trips[i].Sample(System.Math.Max(0, time - startsAt[i])).State.Position.X + Ahead(time),
                Clock(System.Math.Max(0, time)));
        }

        Vector2 InFormation(int index, float flown, double clock)
        {
            if (departures == null) return origin + offsets[index] + Direction * flown;
            Point position = departures[index].Way.Position((float)clock, flown);
            return center + new Vector2(position.X, position.Y);
        }

        Vector2 InFormation(int index) => origin + offsets[index] + Direction * Flown(index);

        float Flown(int index) => samples[index].State.Position.X + Ahead(now);

        public Vector2 Position(int index)
        {
            Vector2 position = ranked ? InRank(index, now) : InFormation(index, Flown(index), elapsed);
            if (!carried) return position;
            Point offset = bounds[index].Carry.Offset((float)(now - since));
            return position + new Vector2(offset.X, offset.Y);
        }

        /// <summary>How fast a Dart moves, for whoever takes it over when it has arrived.</summary>
        public Vector2 Velocity(int index)
        {
            if (trips == null) return default;
            At(index, now, out Vector2 velocity);
            return velocity;
        }

        /// <summary>The way a Dart faces on the map, but for its half-turns.</summary>
        public float Heading(int index) => Facing(index, now);

        float Facing(int index, double time)
        {
            if (carried)
            {
                ref readonly Bound bound = ref bounds[index];
                return Mathf.Lerp(bound.From, bound.To, bound.Carry.Share((float)(time - since)));
            }
            return departures == null ? course : departures[index].Way.Heading((float)Clock(time), Flown(index));
        }

        // A ship leaving from behind its world has to clear the edge before it is drawn in front.
        bool Behind(int index, Vector2 position)
        {
            if (departures == null) return false;
            position -= center;
            return departures[index].Way.Behind((float)elapsed, new Point(position.x, position.y));
        }

        public bool Lower(int index)
        {
            if (!carried) return index >= upper;
            return bounds[index].Carry.Share((float)(now - since)) < 0.5f ? bounds[index].WasLow : bounds[index].Low;
        }

        public float Heat(int index)
        {
            float heat = (float)samples[index].Heat;
            if (departures == null) return heat;
            return Mathf.Max(heat, departures[index].Heat - (float)elapsed / cooling);
        }

        public void Draw(DartPlanes bodies, Faction faction, FleetStyle style)
        {
            Color paint = Palette.Of(faction).linear;
            for (int i = 0; i < Count; i++)
            {
                Vector2 position = Position(i);
                System.Numerics.Quaternion q = samples[i].State.Rotation;
                var flown = new Quaternion(q.X, q.Y, q.Z, q.W);
                if (departures == null)
                {
                    Quaternion level = Quaternion.AngleAxis(Heading(i) * Mathf.Rad2Deg, Vector3.forward);
                    bodies.Add(position, level * flown, style.DartLength, paint, Lower(i), false, samples[i].Thrust, Heat(i));
                    continue;
                }

                ref readonly Departure from = ref departures[i];
                float time = (float)elapsed;
                float turned = from.Way.Turned(time);
                Quaternion pose = DartFormations.Pose(orbit, Heading(i), from.Way.Laid * (1f - turned))
                    * Quaternion.AngleAxis(from.Way.Roll(time), Vector3.right) * flown;
                bodies.Add(position, pose, style.DartLength * Mathf.Lerp(from.Size, 1f, turned), paint,
                    turned < 0.5f ? from.Low : Lower(i), Behind(i, position), turned < 1f ? from.Way.Thrust(time) : samples[i].Thrust,
                    Heat(i));
            }
        }
    }
}
