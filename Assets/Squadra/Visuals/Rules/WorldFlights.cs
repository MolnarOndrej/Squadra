using System;
using System.Collections.Generic;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// The flights at one world: who flies with whom, and what each flight is up to. In a battle both sides fly the
    /// same ovals, in opposite directions, one flight behind the other, so that they charge at each other again and
    /// again. Defenders come out of their orbit for it, one flight after another, and whoever is left flies back
    /// into it. Nothing here is left to chance.
    /// </summary>
    public sealed class WorldFlights
    {
        const float LongestStep = 0.05f;

        // So few are the rest of a flight. They join another one that is no further off, nor further to the side, as they
        // would have to fly too fast round its bends, and that flies about the same way, as the cosine of the angle.
        internal const int Scraps = 2;
        const float Joinable = 1.3f;
        const float FromBeside = 0.45f;
        const float SameWay = 0.6f;

        // How far beside the oval a flight keeps, by turns, so that they don't all fly on one rail.
        static readonly float[] Lines = { 0f, 0.06f, -0.05f, 0.03f, -0.03f };

        readonly List<DartFlight> defending = new List<DartFlight>();
        readonly List<DartFlight> attacking = new List<DartFlight>();
        readonly Stack<DartFlight> spare = new Stack<DartFlight>();
        readonly BattleOvals ovals = new BattleOvals();
        readonly BattleOrders orders;
        int made;
        float[] keys = new float[64];
        FlownDart[] sorted = new FlownDart[64];
        FlightSpace space;

        public WorldFlights()
        {
            orders = new BattleOrders(this, ovals);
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
        internal float IntoBattle => Clock - ovals.Opens;

        public IReadOnlyList<DartFlight> Defending => defending;
        public IReadOnlyList<DartFlight> Attacking => attacking;

        internal List<DartFlight> Side(bool defends) => defends ? defending : attacking;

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

        /// <summary>How many Darts circle here in no flight. That changes as they set out and come back.</summary>
        public int Residents { set => space.Residents = value; }

        public void Set(in FlightSpace room)
        {
            space = room;
            Planner.Know(space);
        }

        /// <summary>Lays out a battle, in front of the side of the world that faces the attackers.</summary>
        /// <param name="axis">The way they come from, seen from the world.</param>
        /// <param name="beginsIn">Seconds until it begins, below zero once it has.</param>
        /// <param name="lasts">Seconds from its beginning to its end.</param>
        public void Prepare(float axis, float body, int defenders, int attackers, float beginsIn, float lasts)
        {
            int defending = FlightSeats.Flights(defenders), attacking = FlightSeats.Flights(attackers);
            ovals.Lay(space, axis, body, defending, attacking, Math.Min(defenders, attackers), Clock + beginsIn, lasts);
            orders.Foresee(defending, attacking);
        }

        /// <summary>
        /// Whether there are enough ovals for a battle of so many Darts. Where a small battle has grown, it has to be laid out
        /// anew. One that has shrunk stays as it is.
        /// </summary>
        public bool HasOvalsFor(int defenders, int attackers)
        {
            return ovals.Count >= BattleOvals.For(FlightSeats.Flights(defenders), FlightSeats.Flights(attackers));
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

        /// <summary>How far below the world the ovals of a battle reach, not looking further aside than this.</summary>
        public float ReachBelow(float aside) => ovals.ReachBelow(aside);

        /// <summary>Has Darts parked in orbit set out for the battle, each flight made of neighbours.</summary>
        public void Scramble(List<FlownDart> darts)
        {
            if (darts.Count == 0) return;
            Room(darts.Count);
            float exit = ovals.Exit(space) + space.Way * 0.35f;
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
                if (ovals.Count > 1 && f + 1 < flights) end = Break(first, end, darts.Count, flights - f - 1);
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
        public void Enter(List<FlownDart> darts, bool defends, Vector2 way, float speed, float arrivesIn = 0f)
        {
            int count = darts.Count;
            if (count == 0) return;
            Room(count);
            way /= MathF.Max(1e-3f, way.Length());
            var left = new Vector2(-way.Y, way.X);
            int flights = FlightSeats.Flights(count);
            for (int i = 0; i < count; i++)
            {
                sorted[i] = darts[i];
                sorted[i].Starts();
                keys[i] = Vector2.Dot(darts[i].Pilot.Position, left);
            }
            Array.Sort(keys, sorted, 0, count);
            // They part where they are, so that nobody has to cross over: as many to the left as the oval there takes.
            int oval = defends ? -1 : ovals.OnTheLeft(way);
            if (!defends && ovals.Count == 1)
            {
                Line(0, count, flights, 0, defends, way, speed, Clock + arrivesIn);
                return;
            }
            int onRight = flights - (int)MathF.Round((oval < 0 ? 0.5f : ovals.Share(oval)) * flights + 0.01f);
            if (flights > 1) onRight = Math.Clamp(onRight, 1, flights - 1);
            int split = onRight * count / flights;
            Line(0, split, onRight, -1, defends, way, speed, Clock + arrivesIn);
            Line(split, count, flights - onRight, 1, defends, way, speed, Clock + arrivesIn);
        }

        // Makes flights of those who fly on one side, one behind the other.
        void Line(int from, int to, int flights, int flank, bool defends, Vector2 way, float speed, float arrives)
        {
            for (int i = from; i < to; i++) keys[i] = -Vector2.Dot(sorted[i].Pilot.Position, way);
            Array.Sort(keys, sorted, from, to - from);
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
            }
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
                ovals.KeepTime(defending, attacking, Clock, seconds / steps);
                ovals.KeepTime(attacking, defending, Clock, seconds / steps);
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
            if (ovals.Count == 1) return;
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
            }
        }

        // Whether all of a flight are close to the way another one has just come.
        static bool Trails(DartFlight flight, DartFlight other)
        {
            foreach (FlownDart dart in flight.Members)
            {
                other.Find(dart.Pilot.Position, out float back, out float aside);
                if (back > Joinable || MathF.Abs(aside) > FromBeside) return false;
            }
            return true;
        }

        /// <summary>How many Darts of a side are going to be left of the battle.</summary>
        internal int Survivors(bool defends) => orders.Survivors(defends);

        /// <summary>How many seconds are left of the battle.</summary>
        internal float Lasts => orders.Ends - Clock;

        /// <summary>How much rather a Dart falls on the oval of a flight because of how many of its side fight there.</summary>
        internal float Crowd(DartFlight flight) => orders.Crowd(flight);

        /// <summary>Whether the battle is flown on one oval only.</summary>
        internal bool Small => ovals.Count == 1;

        DartFlight Rent(List<DartFlight> side, bool defends)
        {
            DartFlight flight = spare.Count > 0 ? spare.Pop() : new DartFlight();
            flight.Defends = defends;
            flight.Line = ovals.Count == 1 ? 0f : Lines[made++ % Lines.Length];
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
