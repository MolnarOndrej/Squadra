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
        // From so many flights on the larger side they need two ovals.
        const int ForTwoOvals = 4;

        // How far from the world the ovals lie, and how far the first charges on two of them are from the middle.
        const float Reach = 0.92f;
        const float Beside = 0.47f;

        // Half the straights of an oval that is flown alone, and of one of two.
        const float LongHalf = 0.62f;
        const float ShortHalf = 0.4f;

        // How long after a battle has begun the first flights are to meet.
        const float FirstCharge = 0.42f;

        // How fast the attackers get up to their charge.
        const float RunIn = 1.75f;

        // How far behind each other flights keep in the orbit.
        const float Following = 0.75f;

        // How fast the first of a fleet comes in. Those with the longer way hurry.
        const float NearSpeed = 1.8f;
        const float FarSpeed = 2.1f;

        // How much slower each further one comes in than the one ahead of it, so that they draw apart.
        const float LaterSlower = 0.18f;

        const int Around = 24;
        const float LongestStep = 0.05f;

        // How many seconds more a flight takes to get to another oval for each Dart of its side on the nearer one.
        const float Spreading = 0.3f;

        // A flight this near an enemy is in the fight.
        const float InReach = 1.4f;

        // How far beside the oval a flight keeps, by turns, so that they don't all fly on one rail.
        static readonly float[] Lines = { 0f, 0.12f, -0.1f, 0.06f, -0.06f };

        readonly List<DartFlight> defending = new List<DartFlight>();
        readonly List<DartFlight> attacking = new List<DartFlight>();
        readonly Stack<DartFlight> spare = new Stack<DartFlight>();
        readonly FlightPlanner planner = new FlightPlanner();
        readonly BattleOval[] ovals = new BattleOval[2];
        int made;
        float[] keys = new float[64];
        FlownDart[] sorted = new FlownDart[64];
        FlightSpace space;
        int ovalCount;
        float opens;

        public float Clock { get; private set; }

        public IReadOnlyList<DartFlight> Defending => defending;
        public IReadOnlyList<DartFlight> Attacking => attacking;

        /// <summary>How many ovals a battle here is laid out on, or 0.</summary>
        public int Ovals => ovalCount;

        public void Set(in FlightSpace room) => space = room;

        /// <summary>Takes everyone out of their flights.</summary>
        public void Clear()
        {
            Drop(defending);
            Drop(attacking);
            ovalCount = 0;
        }

        /// <summary>Lays out a battle, in front of the side of the world that faces the attackers.</summary>
        /// <param name="axis">The way they come from, seen from the world.</param>
        /// <param name="beginsIn">Seconds until it begins, below zero once it has.</param>
        public void Prepare(float axis, float body, int defenders, int attackers, float beginsIn)
        {
            var outward = new Vector2(MathF.Cos(axis), MathF.Sin(axis));
            var flank = new Vector2(-outward.Y, outward.X);
            ovalCount = Math.Max(FlightSeats.Flights(defenders), FlightSeats.Flights(attackers)) >= ForTwoOvals ? 2 : 1;
            float half = ovalCount == 2 ? ShortHalf : LongHalf;
            Vector2 middle = (body + Reach + half) * outward;
            opens = Clock + beginsIn;
            if (ovalCount == 2)
            {
                ovals[0] = new BattleOval(middle + Beside * flank, outward, half, true);
                ovals[1] = new BattleOval(middle - Beside * flank, outward, half, false);
                return;
            }
            // A single one wheels upwards, off the count below the world.
            bool left = flank.Y >= 0f;
            ovals[0] = new BattleOval(middle - (left ? 1f : -1f) * BattleOval.Radius * flank, outward, half, left);
        }

        /// <summary>Has Darts parked in orbit set out for the battle, each flight made of neighbours.</summary>
        public void Scramble(List<FlownDart> darts)
        {
            if (darts.Count == 0) return;
            Room(darts.Count);
            float exit = Exit() + space.Way * 0.35f;
            for (int i = 0; i < darts.Count; i++)
            {
                FlownDart dart = darts[i];
                Vector2 place = space.Orbit.PlaceAt(dart.Pilot.Position, 1f);
                keys[i] = Round(space.Way * (exit - MathF.Atan2(place.Y, place.X)));
                sorted[i] = dart;
            }
            Array.Sort(keys, sorted, 0, darts.Count);
            int flights = FlightSeats.Flights(darts.Count);
            int first = 0;
            for (int f = 0; f < flights; f++)
            {
                int end = f + 1 == flights ? darts.Count : Break(first, (f + 1) * darts.Count / flights, darts.Count, flights - f - 1);
                DartFlight flight = Rent(defending, true);
                flight.Begin(FlightRoute.Round(space.Orbit, space.Ring, space.Way, exit - space.Way * keys[first]), 0f, (f & 1) != 0);
                flight.Set(space.Pace);
                for (int i = first; i < end; i++) flight.Join(sorted[i]);
                flight.Seat();
                Engage(flight);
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
                keys[i] = Vector2.Dot(darts[i].Pilot.Position, left);
            }
            Array.Sort(keys, sorted, 0, count);
            // They part where they are, so that nobody has to cross over.
            int onRight = flights / 2;
            int split = onRight * count / flights;
            Line(0, split, onRight, defends, way, speed, Clock + arrivesIn);
            Line(split, count, flights - onRight, defends, way, speed, Clock + arrivesIn);
        }

        // Makes flights of those who fly on one side, one behind the other.
        void Line(int from, int to, int flights, bool defends, Vector2 way, float speed, float arrives)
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
                flight.Arrives = arrives;
                for (int i = start; i < end; i++) flight.Join(sorted[i]);
                flight.Seat();
            }
        }

        /// <summary>Has every flight of a side that has nothing to do there yet take part in the battle.</summary>
        /// <param name="again">The battle has been laid out anew: those that are on their way already make for the new place.</param>
        public void Engage(bool defends, bool again = false)
        {
            List<DartFlight> side = defends ? defending : attacking;
            for (int i = 0; i < side.Count; i++)
                if (again || side[i].Task is FlightTask.Orbit or FlightTask.Home) Engage(side[i]);
        }

        void Engage(DartFlight flight)
        {
            if (ovalCount == 0 || flight.Count == 0) return;
            // One that has yet to get here does not fight before it does.
            float begins = MathF.Max(opens, flight.Arrives) + FirstCharge;
            List<DartFlight> side = flight.Defends ? defending : attacking;
            FlightPlan best = FlightPlan.None;
            for (int i = 0; i < ovalCount; i++)
            {
                FlightPlan plan = flight.Plan.Route.Orbits(flight.Along) ? FlightPlan.None : RunsIn(flight, side, i, begins);
                if (!plan.Found) plan = planner.ToOval(space, flight, side, ovals[i], i, Clock, begins);
                // Both sides spread over the ovals, or each would end up alone on one.
                plan.Cost += Spreading * On(side, i, flight);
                if (plan.Cost < best.Cost) best = plan;
            }
            if (!best.Found) return;
            flight.Take(best, best.Task == FlightTask.Joins ? 0.6f : best.Entry, space.Clear);
        }

        // How many Darts of a side fight or are about to on an oval, but for one flight.
        static int On(List<DartFlight> side, int oval, DartFlight but = null)
        {
            int darts = 0;
            foreach (DartFlight flight in side)
                if (flight != but && flight.Plan.Oval == oval && flight.Task is FlightTask.Joins or FlightTask.Fights) darts += flight.Count;
            return darts;
        }

        // One that flies the way of the first charge already only has to move over to it.
        FlightPlan RunsIn(DartFlight flight, List<DartFlight> side, int number, float begins)
        {
            ovals[number].At(0f, flight.Defends, out Vector2 middle, out Vector2 way);
            var nose = new Vector2(MathF.Cos(flight.Heading), MathF.Sin(flight.Heading));
            Vector2 off = flight.Position - middle;
            float from = Vector2.Dot(off, way);
            float aside = MathF.Abs(way.X * off.Y - way.Y * off.X);
            if (Vector2.Dot(nose, way) < 0.8f || from > 0f || aside > 1.3f) return FlightPlan.None;
            float arrives = MathF.Max(begins, Clock - from / RunIn);
            float turn = FlightPlanner.Turn(side, flight, ovals[number], number, arrives);
            return new FlightPlan
            {
                Route = FlightRoute.On(ovals[number], flight.Defends, from),
                Task = FlightTask.Fights,
                Cost = turn - Clock + 0.8f * aside,
                Oval = number,
                Middle = turn,
                Entry = Math.Clamp(2.6f * aside, 1f, 2.4f)
            };
        }

        /// <summary>Has every flight fly into the orbit: after a battle, or because none comes about.</summary>
        public void GoHome(bool defends)
        {
            List<DartFlight> side = defends ? defending : attacking;
            for (int i = 0; i < side.Count; i++)
                if (side[i].Task is FlightTask.Joins or FlightTask.Fights) GoHome(side[i], side, 1.7f, 0);
            MakeRoom(side);
        }

        /// <summary>Has the flights that have just come in land: some the way the orbit runs, the others round the far side.</summary>
        public void Land(bool defends)
        {
            List<DartFlight> side = defends ? defending : attacking;
            for (int i = 0; i < side.Count; i++)
            {
                DartFlight flight = side[i];
                if (!Lands(flight)) continue;
                // Those who are to pass the world where the orbit runs their way join it there.
                float aside = Aside(flight);
                int with = 0, against = 0;
                foreach (DartFlight other in side)
                {
                    if (other == flight || !(Lands(other) || other.Lands)) continue;
                    if (Aside(other) > aside) with++;
                    else against++;
                }
                flight.Lands = true;
                bool far = with > against || with == against && with > 0 && aside < 0f;
                GoHome(flight, side, (far ? FarSpeed : NearSpeed) - LaterSlower * flight.Row, far ? -1 : 1);
                // The first of a column flies on further, so that the others need not look for a way round it.
                flight.Plan.Stops += Following * flight.Behind;
            }
            foreach (DartFlight flight in side) flight.Lands = false;
            MakeRoom(side);
        }

        static bool Lands(DartFlight flight) => flight.Task == FlightTask.Orbit && !flight.Plan.Route.EndsInOrbit;

        // How far to the side where the orbit runs its way a flight is going to pass the world.
        float Aside(DartFlight flight)
        {
            return -space.Way * (MathF.Cos(flight.Heading) * flight.Position.Y - MathF.Sin(flight.Heading) * flight.Position.X);
        }

        void GoHome(DartFlight flight, List<DartFlight> side, float speed, int round)
        {
            FlightPlan plan;
            if (flight.Plan.Route.Orbits(flight.Along))
            {
                // It has not left yet.
                float at = flight.Plan.Route.AngleAt(flight.Along);
                plan = new FlightPlan
                {
                    Route = FlightRoute.Round(space.Orbit, space.Ring, space.Way, at), Task = FlightTask.Home,
                    Entry = at, Due = Clock, Cruise = speed
                };
                flight.Take(plan, 0.6f, space.Clear);
                return;
            }
            plan = round < 0 ? planner.RoundTheFarSide(space, flight, side, Clock, speed) : planner.ToOrbit(space, flight, side, Clock, speed, round);
            if (!plan.Found) plan = planner.ToOrbit(space, flight, side, Clock, speed, 0);
            if (plan.Found) flight.Take(plan, 0.6f, space.Clear);
        }

        // The first to come in fly on a little further, to leave room for those behind them.
        void MakeRoom(List<DartFlight> side)
        {
            foreach (DartFlight flight in side)
            {
                if (flight.Task != FlightTask.Home) continue;
                foreach (DartFlight other in side)
                {
                    if (other.Task != FlightTask.Home || other.Plan.Due <= flight.Plan.Due) continue;
                    if (flight.Behind > 0 && other.Row > 0) continue; // they keep apart as they are
                    float ahead = space.Ring * MathF.IEEERemainder(space.Way * (flight.Plan.Entry - other.Plan.Entry), 2f * MathF.PI);
                    if (ahead > -0.6f && ahead < 1.2f) flight.Plan.Stops += Following;
                }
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

        // What is left of a flight goes on with the next one ahead of it or behind it.
        void CloseUp(List<DartFlight> side)
        {
            int darts = 0;
            foreach (DartFlight flight in side) darts += flight.Count;
            int alone = darts > 12 ? 2 : 1;
            for (int i = 0; i < side.Count; i++)
            {
                DartFlight flight = side[i];
                if (flight.Count == 0 || flight.Count > alone || flight.Task != FlightTask.Fights) continue;
                DartFlight nearest = null;
                float least = 1.9f;
                foreach (DartFlight other in side)
                {
                    if (other == flight || other.Count == 0 || other.Task != FlightTask.Fights || other.Plan.Oval != flight.Plan.Oval
                        || other.Count + flight.Count > FlightSeats.Most) continue;
                    float ahead = Ahead(other, flight);
                    if (ahead >= least) continue;
                    least = ahead;
                    nearest = other;
                }
                if (nearest == null) continue;
                while (flight.Count > 0) nearest.Join(flight.Darts[0]);
            }
        }

        // How far a flight on the same oval is ahead of another.
        float Ahead(DartFlight flight, DartFlight of)
        {
            float ahead = BattleOval.Speed * (of.Plan.Middle - flight.Plan.Middle);
            float lap = ovals[flight.Plan.Oval].Lap;
            return ahead - lap * MathF.Floor(ahead / lap);
        }

        /// <summary>
        /// Who falls next on a side: the one just struck, or one near an enemy, from the smallest flight there is in
        /// the fight, so that one flight is finished before the next. Of two ovals, on the one with more of the side.
        /// </summary>
        public FlownDart Fallen(bool defends, int struck)
        {
            List<DartFlight> side = defends ? defending : attacking;
            List<DartFlight> foes = defends ? attacking : defending;
            FlownDart best = null;
            float least = float.PositiveInfinity;
            int fuller = ovalCount == 2 && On(side, 1) > On(side, 0) ? 1 : 0;
            foreach (DartFlight flight in side)
            {
                float thins = ovalCount == 2 && flight.Plan.Oval != fuller ? FlightSeats.Most : 0f;
                foreach (FlownDart dart in flight.Darts)
                {
                    if (!dart.Here) continue;
                    if (dart.Id == struck) return dart;
                    float apart = Nearest(foes, dart.Pilot.Position);
                    float cost = apart + (apart > InReach ? 10f : flight.Count) + thins;
                    if (cost >= least) continue;
                    least = cost;
                    best = dart;
                }
            }
            return best;
        }

        static float Nearest(List<DartFlight> flights, Vector2 to)
        {
            float least = 1e6f;
            foreach (DartFlight flight in flights)
            {
                if (Vector2.DistanceSquared(flight.Position, to) > (InReach + 1.5f) * (InReach + 1.5f) && least < 1e6f) continue;
                foreach (FlownDart dart in flight.Darts) least = MathF.Min(least, Vector2.DistanceSquared(dart.Pilot.Position, to));
            }
            return MathF.Sqrt(least);
        }

        /// <summary>How far below the world the ovals of a battle reach, not looking further aside than this.</summary>
        public float ReachBelow(float aside)
        {
            float below = 0f;
            for (int i = 0; i < ovalCount; i++)
            {
                for (int k = 0; k < 2 * Around; k++)
                {
                    ovals[i].At(ovals[i].Lap * (k / 2) / Around, (k & 1) == 0, out Vector2 at, out _);
                    if (MathF.Abs(at.X) < aside) below = MathF.Max(below, -at.Y);
                }
            }
            return below;
        }

        // Where the orbit runs the way of the first charge, in sight of the map.
        float Exit()
        {
            ovals[0].At(0f, true, out _, out Vector2 way);
            float best = 0f, most = float.NegativeInfinity;
            for (int k = 0; k < 36; k++)
            {
                float angle = 2f * MathF.PI * k / 36f;
                FlightPlanner.OnOrbit(space, angle, out Vector2 at, out float heading, out bool beyond, out float seen);
                if (seen < 0.6f || beyond && at.LengthSquared() < space.Clear * space.Clear) continue;
                float along = way.X * MathF.Cos(heading) + way.Y * MathF.Sin(heading) + 0.15f * Vector2.Dot(at, way);
                if (along <= most) continue;
                most = along;
                best = angle;
            }
            return best;
        }

        DartFlight Rent(List<DartFlight> side, bool defends)
        {
            DartFlight flight = spare.Count > 0 ? spare.Pop() : new DartFlight();
            flight.Defends = defends;
            flight.Line = Lines[made++ % Lines.Length];
            side.Add(flight);
            return flight;
        }

        void Drop(List<DartFlight> side)
        {
            foreach (DartFlight flight in side)
            {
                flight.Clear();
                spare.Push(flight);
            }
            side.Clear();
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
