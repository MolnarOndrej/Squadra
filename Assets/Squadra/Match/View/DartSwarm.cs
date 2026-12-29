using System.Collections.Generic;
using Squadra.Simulation;
using Squadra.Visuals;
using UnityEngine;
using Point = System.Numerics.Vector2;

namespace Squadra
{
    /// <summary>A fleet on its way, worked out once as it sets out and then sampled by match time: how its flights fly is
    /// up to <see cref="TravellingFleet"/>. A change of deadline only changes how fast that time runs. Against defenders it
    /// stops short of a landing: when it arrives, its first Darts are just within range of theirs, still in formation and
    /// moving.</summary>
    sealed class DartSwarm
    {
        // A Dart that is to set out, as it was handed to the fleet.
        struct Departure
        {
            public OrbitingDart From;
            public float Heat;
            public float Size;
            public bool Low;
            public int Wake;
        }

        // How far the first Darts of either side are apart when a battle starts.
        const float Opening = 1.25f;

        // How far from the orbit the foremost Dart still is when a fleet may land.
        const float Berth = 0.1f;

        Departure[] departures; // null if the fleet is under way already
        bool gone;
        readonly Vector2 center;
        readonly WorldOrbit orbit;
        readonly float clear; // from here on a hull no longer overlaps the world it leaves
        readonly float cooling;
        readonly double planned;
        readonly float launchRoom;
        double elapsed;
        readonly FleetFormation formation;
        readonly TravellingFleet travelling; // null if there is no way between the two worlds
        readonly FlightSample[] samples;
        readonly Vector2[] positions;
        readonly Vector2[] velocities;
        readonly Vector2[] beside;  // where a Dart is from the first one of its flight once that has formed up
        readonly float[] headings;
        readonly bool[] together;   // which flights move as one in this frame
        readonly int[] wakes;
        readonly FlightPath path;
        readonly Vector2 origin;
        readonly float course;
        readonly float distance;
        readonly WorldView target;
        readonly float room;    // from the target, where its trip was planned to end
        double duration;
        double now = -1;

        // The end moves when the target changes hands or its defenders become more.
        float standoff;
        DartCarry shift;
        double shifted;

        public Vector2 Direction => path.Direction;

        /// <summary>How long before the fleet arrives everyone flies on level, nose first, for the flights at the world to take
        /// over.</summary>
        public double LevelSeconds => travelling == null ? 0 : travelling.Schedule.LevelSeconds * duration / planned;

        public int Count => formation.Darts;

        /// <summary>The number of the flight that each Dart travels in, the foremost one first. The first Dart of a flight is its
        /// leader, and the others follow in the order of <see cref="FlightSeats"/>.</summary>
        public IReadOnlyList<int> Flights => formation.FlightNumbers;

        public Vector3 LabelPosition { get; private set; }

        public DartSwarm(Fleet fleet, int count, WorldView source, WorldView target,
            WorldState targetState, DartDisplay display, FleetStyle style, bool launching = false)
        {
            this.target = target;
            path = new FlightPath(source, target);
            course = Mathf.Atan2(Direction.y, Direction.x);
            float span = Mathf.Max(0f, Vector2.Dot(path.End - path.Start, Direction));
            formation = new FleetFormation(count);
            samples = new FlightSample[count];
            positions = new Vector2[count];
            velocities = new Vector2[count];
            beside = new Vector2[count];
            headings = new float[count];
            together = new bool[formation.Flights];
            wakes = new int[count];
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
                if (!launching) Place(fleet, targetState, display, style);
                return;
            }

            float launch = Mathf.Min(formation.Tail, span * 0.3f);
            if (launching)
            {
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
            standoff = room = Stop(fleet.Faction, targetState, display, style);
            var flip = (float)style.Look.Flight.FlipSeconds;
            var schedule = new FleetSchedule((float)duration, distance - room, formation.Flights, launching,
                IsHome(fleet.Faction, targetState), flip);
            travelling = new TravellingFleet(formation, schedule, new Point(Direction.x, Direction.y), flip, cooling);
            if (launching) return;
            FormUp();
            Place(fleet, targetState, display, style);
        }

        void FormUp()
        {
            for (int i = 0; i < Count; i++)
            {
                Point from = travelling.Beside(i);
                beside[i] = new Vector2(from.X, from.Y);
            }
        }

        // A place in the formation, from its middle.
        Vector2 Slot(int index)
        {
            Point place = formation.Place(index);
            return Direction * place.X + new Vector2(-Direction.y, Direction.x) * place.Y;
        }

        /// <summary>Has a Dart parked at the world it leaves set out. Every Dart needs it before the first frame. Only then the
        /// fleet finds out who flies with whom, and numbers its Darts by their places in the formation.</summary>
        /// <param name="wake">The number of its wake in <see cref="DartWakes"/>, which is the fleet's from now on.</param>
        public void Depart(int i, in OrbitingDart from, float heat, float size, bool low, int wake)
        {
            departures[i] = new Departure { From = from, Heat = heat, Size = Mathf.Clamp01(size), Low = low, Wake = wake };
        }

        void SetOut()
        {
            gone = true;
            var order = new int[Count];
            for (int i = 0; i < Count; i++) order[i] = i;
            if (travelling != null)
            {
                var from = new OrbitingDart[Count];
                for (int i = 0; i < Count; i++) from[i] = departures[i].From;
                travelling.SetOut(orbit, from, order, clear);
                FormUp();
            }
            var placed = new Departure[Count];
            for (int i = 0; i < Count; i++)
            {
                placed[i] = departures[order[i]];
                wakes[i] = placed[i].Wake;
            }
            departures = placed;
        }

        static bool Meets(Faction faction, WorldState state) =>
            !state.Fighting && state.Darts > 0 && state.Occupant != faction;

        // Whether it comes to a world of its own where nobody fights.
        static bool IsHome(Faction faction, WorldState state) =>
            !state.Fighting && !Meets(faction, state) && (state.Occupant == faction || state.Owner == faction);

        float Standoff(Faction faction, WorldState state, DartDisplay display, FleetStyle style)
        {
            // Reinforcements come in behind the existing rows, clear even at the head of the swarm.
            if (state.Fighting && state.Arriving == faction)
                return style.FrontGap + 2f * style.RowSpacing + formation.Lead + 0.5f;
            if (!Meets(faction, state)) return formation.Lead + Berth;

            int defenders = DartFormations.StationedDots(state.Darts, display);
            return DartFormations.FrontRadius(target, defenders, style) - target.OrbitRadius + Opening + formation.Lead;
        }

        // The same, but on a short route it always flies some of the way.
        float Stop(Faction faction, WorldState state, DartDisplay display, FleetStyle style)
        {
            return Mathf.Min(0.7f * distance, Standoff(faction, state, display, style));
        }

        /// <summary>Follows the fleet to where it is by now. Once it has arrived, what it finds there changes nothing.</summary>
        public void Place(Fleet fleet, WorldState state, DartDisplay display, FleetStyle style)
        {
            if (departures != null && !gone) SetOut();
            if (fleet.Remaining > 0 && travelling != null)
            {
                if (duration != fleet.Duration) Retime(fleet);
                // Those still on their way out of orbit are to clear their world where they set out to.
                if (Clock(fleet.Elapsed) >= travelling.Away)
                {
                    if (state.Fighting || Meets(fleet.Faction, state)) travelling.Charge((float)Clock(fleet.Elapsed));
                    float gap = Stop(fleet.Faction, state, display, style);
                    if (gap != standoff) Shift(gap, 0f);
                }
            }

            now = fleet.Elapsed;
            elapsed = Clock(now);
            var time = (float)elapsed;
            // How fast its time runs, and how far the whole formation is from the way it was to take.
            float runs = duration > 0 ? (float)(planned / duration) : 1f;
            Vector2 further = Direction * Ahead(now), faster = Direction * shift.Velocity((float)(now - shifted)).X;
            Vector2 middle = default;
            float top = float.NegativeInfinity;
            for (int f = 0; f < formation.Flights; f++)
            {
                int first = formation.First(f), end = formation.First(f + 1);
                together[f] = travelling != null && travelling.Together(f, time);
                for (int i = first; i < end; i++)
                {
                    if (travelling == null)
                    {
                        positions[i] = origin + Slot(i);
                        headings[i] = course;
                    }
                    else if (together[f] && i > first)
                    {
                        samples[i] = samples[first];
                        headings[i] = headings[first];
                        positions[i] = positions[first] + beside[i];
                        velocities[i] = velocities[first];
                    }
                    else
                    {
                        samples[i] = travelling.Sample(i, time);
                        travelling.At(i, time, out Point position, out Point velocity);
                        headings[i] = travelling.Heading(i, time, velocity);
                        positions[i] = origin + new Vector2(position.X, position.Y) + further;
                        velocities[i] = new Vector2(velocity.X, velocity.Y) * runs + faster;
                    }
                    middle += positions[i];
                    top = Mathf.Max(top, positions[i].y);
                }
            }
            middle /= Count;
            // The count waits above where the formation comes past, clear of the world and the HUD,
            // instead of following the Darts around.
            float flown = Vector2.Dot(middle - origin, Direction);
            float wait = 0.5f * (launchRoom - flown + Mathf.Sqrt((launchRoom - flown) * (launchRoom - flown) + 0.2f));
            Vector2 ahead = departures != null ? Direction * wait : default;
            LabelPosition = new Vector3(middle.x + ahead.x, top + ahead.y + style.LabelGap, DartPlanes.LabelDepth);
        }

        // The time by which the fleet was planned. It runs faster or slower once the flight is retimed.
        double Clock(double time) => duration > 0 ? time / duration * planned : 0;

        void Retime(Fleet fleet)
        {
            double before = fleet.Elapsed / fleet.Duration * duration, later = fleet.Elapsed - before;
            float mean = 0f;
            for (int i = 0; i < Count; i++) mean += Vector2.Dot(velocities[i], Direction) / Count;
            var kept = (float)(mean * (1 - duration / fleet.Duration));
            duration = fleet.Duration;
            now += later;
            shifted += later;
            // It comes to its new speed smoothly, and what it is ahead or behind by then fades again.
            if (Clock(fleet.Elapsed) >= travelling.Away) Shift(standoff, kept);
        }

        // The whole formation moves over to another end of its flight, on top of the way it is on. It may be faster than that
        // way has it, too.
        void Shift(float gap, float faster)
        {
            float ahead = Ahead(now);
            float speed = shift.Velocity((float)(now - shifted)).X + faster;
            standoff = gap;
            shift = new DartCarry(new Point(ahead - (room - gap), 0f), new Point(speed, 0f),
                Mathf.Clamp((float)(duration - LevelSeconds - now), 0.6f, 2f));
            shifted = now;
        }

        // How much further than planned the formation has come.
        float Ahead(double time) => room - standoff + shift.Offset((float)(time - shifted)).X;

        public Vector2 Position(int index) => positions[index];

        /// <summary>How a Dart moves, faces, turns and leans, and what its engines do, for whoever takes it over when it has
        /// arrived. The turning is in radians per second, the roll in degrees.</summary>
        public Vector2 Velocity(int index) => velocities[index];

        public float Heading(int index) => headings[index];

        public float Turning(int index) =>
            travelling == null ? 0f : travelling.Turns(index, (float)elapsed) * (float)(planned / duration);

        public float Roll(int index) => travelling?.Way(index)?.Roll((float)elapsed) ?? 0f;

        public DartThrust Thrust(int index) => samples[index].Thrust;

        /// <summary>Whether a Dart flies in the lower of the two planes.</summary>
        public bool Lower(int index) => formation.Lower(formation.Flight(index));

        public float Heat(int index)
        {
            float heat = (float)samples[index].Heat;
            if (departures == null) return heat;
            return Mathf.Max(heat, departures[index].Heat - (float)elapsed / cooling);
        }

        /// <summary>The number of a Dart's wake in <see cref="DartWakes"/>, for whoever hands the Dart over.</summary>
        public ref int Wake(int index) => ref wakes[index];

        /// <param name="trails">What the drives leave behind, or null for a formation that only stands there.</param>
        public void Draw(DartPlanes bodies, Faction faction, FleetStyle style, DartWakes trails = null)
        {
            Color paint = Palette.Of(faction).linear;
            var time = (float)elapsed;
            for (int f = 0; f < formation.Flights; f++)
            {
                int first = formation.First(f), end = formation.First(f + 1);
                bool low = formation.Lower(f);
                Quaternion shared = Level(first);
                for (int i = first; i < end; i++)
                {
                    DartDeparture way = travelling?.Way(i);
                    if (way != null && !together[f])
                    {
                        DrawLeaving(i, way, time, low, bodies, paint, style, trails);
                        continue;
                    }
                    Quaternion pose = together[f] || i == first ? shared : Level(i);
                    Vector2 position = positions[i];
                    bool behind = way != null && Behind(way, time, position);
                    DartThrust thrust = samples[i].Thrust;
                    bodies.Add(position, pose, style.DartLength, paint, low, behind, thrust, Heat(i));
                    trails?.Trail(ref wakes[i], position, pose, style.DartLength, paint, thrust.Main, behind);
                }
            }
        }

        // How a Dart lies in the plane of the map, but for turning over.
        Quaternion Level(int i) => Quaternion.AngleAxis(headings[i] * Mathf.Rad2Deg, Vector3.forward) * Flown(i);

        Quaternion Flown(int i)
        {
            System.Numerics.Quaternion q = samples[i].State.Rotation;
            return new Quaternion(q.X, q.Y, q.Z, q.W);
        }

        // A ship leaving from behind its world has to clear the edge before it is drawn in front.
        bool Behind(DartDeparture way, float time, Vector2 position) =>
            way.Behind(time, new Point(position.x - center.x, position.y - center.y));

        void DrawLeaving(int i, DartDeparture way, float time, bool low, DartPlanes bodies, Color paint, FleetStyle style,
            DartWakes trails)
        {
            Vector2 position = positions[i];
            DartThrust thrust = samples[i].Thrust;
            ref readonly Departure from = ref departures[i];
            float left = way.Gone(time);
            Quaternion pose = DartFormations.Pose(orbit, headings[i], way.Laid * (1f - left))
                * Quaternion.AngleAxis(way.Roll(time), Vector3.right) * Flown(i);
            float size = style.DartLength * Mathf.Lerp(from.Size, 1f, left);
            bool behind = Behind(way, time, position);
            bodies.Add(position, pose, size, paint, left < 0.5f ? from.Low : low, behind, thrust, Heat(i));
            trails?.Trail(ref wakes[i], position, pose, size, paint, thrust.Main, behind);
        }
    }
}
