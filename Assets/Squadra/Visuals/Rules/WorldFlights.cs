using System;
using System.Collections.Generic;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// The flights at one world: who flies with whom, and what each flight is up to. In a battle both sides fly the
    /// same two crossing loops, in opposite directions, one flight behind the other, so that they charge at each other
    /// again and again. Defenders come out of their orbit for it, one flight after another, and whoever is left flies
    /// back into it. Nothing here is left to chance.
    /// </summary>
    public sealed class WorldFlights
    {
        const float LongestStep = 0.05f;

        // So few are the rest of a flight. They join another one that is no further off, nor further to the side, as they
        // would have to fly too fast round its bends, and that flies no more than a sixth of a turn another way, as the cosine
        // of the angle: otherwise they would fly on across it, far to the inside of its bend, where they would all but stand still.
        internal const int Scraps = 2;
        const float Joinable = 3f;
        const float FromBeside = 0.45f;
        const float OffTheWay = 0.2f; // and no further than this from where it has come
        const float SameWay = 0.5f;

        // A flight that comes from elsewhere flies on at least so fast.
        const float Slowest = 0.3f;

        // How far to its left a flight keeps on the loops of a battle, by turns, so that they don't all fly on one rail.
        const float LeftLine = 0.15f;
        const float RightLine = -0.13f;

        readonly List<DartFlight> defending = new List<DartFlight>();
        readonly List<DartFlight> attacking = new List<DartFlight>();
        readonly Stack<DartFlight> spare = new Stack<DartFlight>();
        readonly BattleGround ground = new BattleGround();
        readonly BattleOrders orders;
        int made;
        float[] keys = new float[64];
        FlownDart[] sorted = new FlownDart[64];
        FlightSpace space;

        public WorldFlights()
        {
            orders = new BattleOrders(this, ground);
            Landings = new FlightLandings(this);
            Losses = new BattleLosses(this);
            Guns = new BattleGuns(this);
        }

        public float Clock { get; private set; }

        /// <summary>Who falls in a battle here, and by whose bolt.</summary>
        public BattleLosses Losses { get; }

        /// <summary>Who else fires in it.</summary>
        public BattleGuns Guns { get; }

        /// <summary>For how many seconds the battle has gone on.</summary>
        internal float IntoBattle => Clock - ground.Opens;

        public IReadOnlyList<DartFlight> Defending => defending;
        public IReadOnlyList<DartFlight> Attacking => attacking;

        internal List<DartFlight> Side(bool defends) => defends ? defending : attacking;

        /// <summary>When the next ones of the defenders, and of the attackers, are to fall for whom nobody has been found yet.</summary>
        internal List<float>[] Falls { get; } = { new List<float>(), new List<float>() };

        /// <summary>When two flights of both sides pass each other, next to a moment.</summary>
        internal float Meets(float at) => ground.Meets(defending, attacking, at);

        /// <summary>How many Darts of a side fly here.</summary>
        internal int Darts(bool defends)
        {
            int darts = 0;
            foreach (DartFlight flight in Side(defends)) darts += flight.Count;
            return darts;
        }

        /// <summary>How flights get into the orbit.</summary>
        internal FlightLandings Landings { get; }

        internal FlightPlanner Planner { get; } = new FlightPlanner();

        /// <summary>The room there is round the world.</summary>
        internal ref readonly FlightSpace Space => ref space;

        /// <summary>Tells who circles here in no flight, by their angles in the orbit. That changes as they set out and come back.</summary>
        public void Reside(IReadOnlyList<float> angles)
        {
            space.Residents = angles.Count;
            Planner.Crowd.Reside(angles, Clock);
        }

        public void Set(in FlightSpace room)
        {
            space = room;
            Planner.Crowd.Know(space);
        }

        /// <summary>Lays out a battle, in front of the side of the world that faces the attackers.</summary>
        /// <param name="axis">The way they come from, seen from the world.</param>
        /// <param name="beginsIn">Seconds until it begins, below zero once it has.</param>
        public void Prepare(float axis, float body, int defenders, int attackers, float beginsIn)
        {
            int ours = Flights(true, defenders), theirs = Flights(false, attackers);
            ground.Lay(space, axis, body, ours, theirs, Clock + beginsIn);
            orders.Foresee(ours, theirs);
        }

        // In how many flights so many of a side fight. Fleets that have come one after another may have more than they had to.
        int Flights(bool defends, int darts)
        {
            int flights = 0;
            foreach (DartFlight flight in Side(defends))
                if (flight.Count > Scraps && !flight.Circles && flight.Task != FlightTask.Home) flights++;
            return Math.Max(flights, FlightSeats.Flights(darts));
        }

        /// <summary>
        /// Whether the loops are large enough for a battle of so many Darts. Where a small battle has grown, it has to be laid
        /// out anew. One that has shrunk stays as it is.
        /// </summary>
        public bool HasRoomFor(int defenders, int attackers)
        {
            return ground.Room >= BattleGround.For(Flights(true, defenders), Flights(false, attackers));
        }

        /// <summary>Tells how a battle is going to end, so that those who are too many for it can leave it early.</summary>
        /// <param name="lasts">Seconds until it ends.</param>
        /// <param name="defenders">How many of the defenders are left then, and below, how many of the attackers.</param>
        public void Expect(float lasts, int defenders, int attackers) => orders.Expect(lasts, defenders, attackers);

        /// <summary>Has every flight of a side that has nothing to do there yet take part in the battle.</summary>
        /// <param name="again">The battle has been laid out anew: those that are on their way already make for the new place.</param>
        public void Engage(bool defends, bool again = false) => orders.Engage(defends, again);

        /// <summary>Has every flight fly into the orbit: after a battle, or because none comes about.</summary>
        public void GoHome(bool defends) => Landings.GoHome(defends);

        /// <summary>Has the flights that have just come in land: some the way the orbit runs, the others round the far side.</summary>
        public void Land(bool defends) => Landings.Land(defends);

        /// <summary>How far below the world the loops of a battle reach, not looking further aside than this.</summary>
        public float ReachBelow(float aside) => ground.ReachBelow(aside);

        /// <summary>Has Darts parked in orbit set out for the battle, each flight made of neighbours.</summary>
        public void Scramble(List<FlownDart> darts)
        {
            if (darts.Count == 0) return;
            Room(darts.Count);
            float exit = ground.Exit(space) + space.Way * 0.35f;
            for (int i = 0; i < darts.Count; i++)
            {
                FlownDart dart = darts[i];
                Vector2 place = space.Orbit.PlaceAt(dart.Pilot.Position, 1f);
                keys[i] = Round(space.Way * (exit - MathF.Atan2(place.Y, place.X)));
                sorted[i] = dart;
                dart.Starts();
            }
            Array.Sort(keys, sorted, 0, darts.Count);
            int flights = FlightSeats.Flights(darts.Count);
            int first = 0;
            for (int f = 0; f < flights; f++)
            {
                int end = (f + 1) * darts.Count / flights;
                // Of two in a small battle the second one is the larger: it is the one that meets the enemy as the last one falls.
                if (!Small && f + 1 < flights) end = Break(first, end, darts.Count, flights - f - 1);
                DartFlight flight = Rent(defending, true);
                flight.Begin(FlightRoute.Round(space.Orbit, space.Ring, space.Way, exit - space.Way * keys[first]), 0f, (f & 1) != 0);
                flight.Set(space.Pace);
                for (int i = first; i < end; i++) flight.Join(sorted[i]);
                flight.Seat();
                orders.Engage(flight);
                first = end;
            }
        }

        // Rather between two that are far apart, but so that the others have room for the rest.
        int Break(int first, int about, int count, int others)
        {
            int best = about;
            float widest = 0f;
            for (int i = Math.Max(Math.Max(first + 2, about - 1), count - others * FlightSeats.Most); i <= Math.Min(Math.Min(first + FlightSeats.Most, count - 2), about + 1); i++)
            {
                float gap = keys[i] - keys[i - 1];
                if (gap <= widest) continue;
                widest = gap;
                best = i;
            }
            return best;
        }

        /// <summary>Has Darts that have come from elsewhere fly on in flights, one or two abreast.</summary>
        /// <param name="way">The way they fly.</param>
        /// <param name="arrivesIn">Seconds until they are really here.</param>
        /// <param name="flights">
        /// The number of the flight each of them has travelled in, the foremost one's first, or null if they have yet to be put
        /// into flights. Of a flight the leader comes first here, and the others in the order of their seats.
        /// </param>
        public void Enter(List<FlownDart> darts, bool defends, Vector2 way, float speed, float arrivesIn = 0f, IReadOnlyList<int> flights = null)
        {
            int count = darts.Count;
            if (count == 0) return;
            Room(count);
            way /= MathF.Max(1e-3f, way.Length());
            var left = new Vector2(-way.Y, way.X);
            if (flights != null)
            {
                Enter(darts, flights, defends, way, left, Clock + arrivesIn);
                return;
            }
            int number = FlightSeats.Flights(count);
            for (int i = 0; i < count; i++)
            {
                sorted[i] = darts[i];
                sorted[i].Starts();
                keys[i] = Vector2.Dot(darts[i].Pilot.Position, left);
            }
            Array.Sort(keys, sorted, 0, count);
            // They part where they are, so that nobody has to cross over. A few come one behind the other.
            if (!Parts(defends, number + attacking.Count))
            {
                Line(0, count, number, 0, defends, way, speed, Clock + arrivesIn);
                return;
            }
            int onRight = number / 2, split = onRight * count / number;
            Line(0, split, onRight, -1, defends, way, speed, Clock + arrivesIn);
            Line(split, count, number - onRight, 1, defends, way, speed, Clock + arrivesIn);
        }

        // Whole flights fly on as they have travelled, each as fast as it was. Those on the left keep to the left.
        void Enter(List<FlownDart> darts, IReadOnlyList<int> travelled, bool defends, Vector2 way, Vector2 left, float arrives)
        {
            List<DartFlight> side = defends ? defending : attacking;
            int before = side.Count;
            for (int number = 0, found = 0; found < darts.Count; number++)
            {
                DartFlight flight = null;
                FlownDart leader = null;
                float speed = 0f;
                for (int i = 0; i < darts.Count; i++)
                {
                    if (travelled[i] != number) continue;
                    found++;
                    darts[i].Starts();
                    speed += Vector2.Dot(darts[i].Pilot.Velocity, way);
                    if (flight == null)
                    {
                        flight = Rent(side, defends);
                        leader = darts[i];
                        // The second seat tells which way round they sit.
                        int second = i + 1;
                        while (second < darts.Count && travelled[second] != number) second++;
                        bool mirrored = second < darts.Count && Vector2.Dot(darts[second].Pilot.Position - leader.Pilot.Position, left) < 0f;
                        flight.Begin(FlightRoute.Straight(leader.Pilot.Position, MathF.Atan2(way.Y, way.X)), Vector2.Dot(leader.Pilot.Velocity, way), mirrored);
                        flight.Arrives = arrives;
                    }
                    flight.Join(darts[i]);
                }
                if (flight != null) flight.Set(MathF.Max(Slowest, speed / flight.Count));
            }

            // As many fly on to the left as to the right. A few come one behind the other.
            int flights = side.Count - before;
            bool parts = flights > 1 && Parts(defends, attacking.Count);
            for (int i = 0; i < flights; i++)
            {
                DartFlight flight = side[before + i];
                int toRight = 0;
                for (int k = 0; k < flights; k++)
                {
                    float further = Vector2.Dot(flight.Position - side[before + k].Position, left);
                    if (further > 0f || further == 0f && k < i) toRight++;
                }
                flight.Flank = !parts ? 0 : toRight < flights / 2 ? -1 : 1;
            }
            for (int i = 0; i < flights; i++)
            {
                DartFlight flight = side[before + i];
                for (int k = 0; k < flights; k++)
                {
                    if (k == i || side[before + k].Flank != flight.Flank) continue;
                    if (k < i) flight.Row++;
                    else flight.Behind++;
                }
                for (int k = 0; k < i; k++)
                    if (side[before + k].Flank == flight.Flank && side[before + k].Row == flight.Row - 1) Beside(side[before + k], flight, left);
            }
        }

        // Whether a fleet parts to both sides. A battle that is still small may be about to grow with it, by how many attackers there
        // are, in flights.
        bool Parts(bool defends, int flights) => defends || !Small || flights > BattleGround.Few;

        // Makes flights of those who fly on one side, one behind the other.
        void Line(int from, int to, int flights, int flank, bool defends, Vector2 way, float speed, float arrives)
        {
            for (int i = from; i < to; i++) keys[i] = -Vector2.Dot(sorted[i].Pilot.Position, way);
            Array.Sort(keys, sorted, from, to - from);
            DartFlight before = null;
            for (int f = 0; f < flights; f++)
            {
                int start = from + f * (to - from) / flights, end = from + (f + 1) * (to - from) / flights;
                Vector2 middle = default;
                for (int i = start; i < end; i++) middle += sorted[i].Pilot.Position / (end - start);
                Vector2 lead = middle + (-keys[start] - Vector2.Dot(middle, way)) * way;
                DartFlight flight = Rent(defends ? defending : attacking, defends);
                flight.Begin(FlightRoute.Straight(lead, MathF.Atan2(way.Y, way.X)), speed, (f & 1) != 0);
                flight.Row = f;
                flight.Behind = flights - 1 - f;
                flight.Flank = flank;
                flight.Arrives = arrives;
                for (int i = start; i < end; i++) flight.Join(sorted[i]);
                flight.Seat();
                if (f > 0) Beside(before, flight, new Vector2(-way.Y, way.X));
                before = flight;
            }
        }

        // Of two that follow each other, every second one keeps to the other line, and to the one it is nearer to already.
        static void Beside(DartFlight one, DartFlight next, Vector2 left)
        {
            if ((next.Row & 1) == 0) return;
            bool toLeft = Vector2.Dot(one.Position - next.Position, left) >= 0f;
            one.Line = toLeft ? LeftLine : RightLine;
            next.Line = toLeft ? RightLine : LeftLine;
        }

        /// <summary>Has the flight of a Dart take the other side from now on, as when a world has changed hands.</summary>
        public void Side(FlownDart dart, bool defends)
        {
            DartFlight flight = dart.Flight;
            if (flight == null || flight.Defends == defends) return;
            (defends ? attacking : defending).Remove(flight);
            (defends ? defending : attacking).Add(flight);
            flight.Defends = defends;
        }

        /// <summary>Flies everyone on.</summary>
        public void Fly(float seconds)
        {
            if (!(seconds > 0f)) return;
            // A long frame takes the same ways as many short ones.
            int steps = Math.Max(1, (int)MathF.Ceiling(seconds / LongestStep));
            for (int i = 0; i < steps; i++)
            {
                Clock += seconds / steps;
                orders.Rearrange(defending);
                orders.Rearrange(attacking);
                ground.KeepTime(defending, attacking, Falls, Clock, orders.Ends, seconds / steps);
                Fly(defending, seconds / steps);
                Fly(attacking, seconds / steps);
            }
        }

        void Fly(List<DartFlight> side, float seconds)
        {
            CloseUp(side);
            for (int i = side.Count - 1; i >= 0; i--)
            {
                if (side[i].Count > 0) continue;
                spare.Push(side[i]);
                side.RemoveAt(i);
            }
            foreach (DartFlight flight in side) flight.Fly(space, Clock, seconds);
        }

        /// <summary>True once a flight circles its world with the rest, so that its Darts can take their places.</summary>
        public static bool Parked(DartFlight flight)
        {
            if (flight.Task == FlightTask.Orbit) return flight.Plan.Route.EndsInOrbit;
            return flight.Back;
        }

        // What is left of a flight takes the empty seats of the nearest one ahead that flies the same way, or has the nearest
        // one behind close up to it.
        void CloseUp(List<DartFlight> side)
        {
            if (Small) return;
            for (int i = 0; i < side.Count; i++)
            {
                DartFlight flight = side[i];
                if (flight.Count == 0 || flight.Count > Scraps || !(flight.Task is FlightTask.Fights or FlightTask.Home) || flight.Circles) continue;
                DartFlight nearest = null;
                bool follows = false;
                float least = Joinable;
                foreach (DartFlight other in side)
                {
                    if (other == flight || other.Count == 0 || other.Task != flight.Task || other.Count + flight.Count > FlightSeats.Most || other.Circles) continue;
                    float apart = Vector2.Distance(other.Position, flight.Position);
                    if (apart >= least || MathF.Cos(other.Heading - flight.Heading) < SameWay) continue;
                    bool ahead = Trails(flight, other);
                    if (!ahead && !Trails(other, flight)) continue;
                    least = apart;
                    nearest = other;
                    follows = ahead;
                }
                if (nearest == null) continue;
                DartFlight from = follows ? flight : nearest, to = follows ? nearest : flight;
                while (from.Count > 0) to.Join(from.Members[0]);
                // It has got the one it was on its way to, or is whole again and keeps to its own turn.
                if (to.Joins == from || to.Count > Scraps) to.Joins = null;
            }
        }

        // Whether all of a flight are close to the way another one has just come.
        static bool Trails(DartFlight flight, DartFlight other)
        {
            foreach (FlownDart dart in flight.Members)
            {
                Vector2 at = dart.Pilot.Position;
                other.Find(at, out float back, out float aside);
                if (back > Joinable || MathF.Abs(aside) > FromBeside) return false;
                // The way begins at the leader. One that is out in front of it would have to wait there for the others.
                if (Vector2.DistanceSquared(other.Soon(back, aside, 0f), at) > OffTheWay * OffTheWay) return false;
            }
            return true;
        }

        /// <summary>How many Darts of a side are going to be left of the battle.</summary>
        internal int Survivors(bool defends) => orders.Survivors(defends);

        /// <summary>How many seconds are left of the battle.</summary>
        internal float Lasts => orders.Ends - Clock;

        /// <summary>What speaks against losing somebody of a flight, besides how many there are of it.</summary>
        internal float Spares(DartFlight flight) => orders.Spares(flight);

        /// <summary>Whether so few fight that every flight keeps its turn to the end.</summary>
        internal bool Small => ground.Room == BattleGround.Few;

        DartFlight Rent(List<DartFlight> side, bool defends)
        {
            DartFlight flight = spare.Count > 0 ? spare.Pop() : new DartFlight();
            flight.Defends = defends;
            flight.Line = (made++ & 2) == 0 ? LeftLine : RightLine;
            side.Add(flight);
            return flight;
        }

        void Room(int count)
        {
            if (keys.Length >= count) return;
            keys = new float[2 * count];
            sorted = new FlownDart[2 * count];
        }

        static float Round(float angle) => angle - 2f * MathF.PI * MathF.Floor(angle / (2f * MathF.PI));
    }
}
