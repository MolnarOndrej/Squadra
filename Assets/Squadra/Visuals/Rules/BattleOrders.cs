using System;
using System.Collections.Generic;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// Who fights where in a battle: on which oval each flight takes part, so that everyone has enemies there and nobody has
    /// to queue, and who waits in the orbit, goes over to the other oval or leaves early.
    /// </summary>
    internal sealed class BattleOrders
    {
        // How fast the attackers get up to their charge.
        const float RunIn = 1.75f;

        // How many seconds more a flight takes to get to another oval for each Dart of its side on the nearer one.
        const float Spreading = 0.3f;

        // The most flights a side has on one oval, which has room for one more, so that a gap shows where a side begins. The
        // attackers may have that one as well on the larger oval, as they can't wait elsewhere. Nor has a side more than this
        // many more flights on an oval than the enemy.
        const int MostOnOval = BattleOvals.ForFlights - 1;
        const int MoreThanFoes = 1;

        // Nobody joins a battle that is over so soon. Nor does anybody set out from the orbit by a way that turns by more than half round.
        const float WorthIt = 1.2f;
        const float TurnsAtMost = 3.2f;

        // Those who are too many look for a way to the other oval or home after so long, and then this often. What a good
        // way may cost at most, and by how much they lower their sights for every second they have looked.
        const float Patience = 0.3f;
        const float AsksEvery = 0.2f;
        const float GoodWay = 2.8f;
        const float GoodWayHome = 4f;
        const float Settles = 1.5f;

        // What is left of a flight joins another one if it is there within so many seconds, this far behind it. How long it
        // takes to make up for a second by flying faster, and by flying slower.
        const float Detour = 4f;
        const float Close = 0.3f;
        const float PerSecondSooner = 4f;
        const float PerSecondLater = 2f;

        // How much rather a Dart falls where many of its side fight, for each of them. So neither oval runs out of enemies
        // long before the other.
        const float ThinsOut = 0.04f;

        readonly WorldFlights flights;
        readonly BattleOvals ovals;
        readonly int[] survive = new int[2];
        readonly int[] foreseen = new int[4];
        bool begun;        // both sides are here

        internal BattleOrders(WorldFlights flights, BattleOvals ovals)
        {
            this.flights = flights;
            this.ovals = ovals;
        }

        /// <summary>When the battle ends.</summary>
        internal float Ends { get; private set; } = float.PositiveInfinity;

        /// <summary>Tells how a battle is going to end, so that those who are too many for it can leave it early.</summary>
        /// <param name="lasts">Seconds until it ends.</param>
        /// <param name="defenders">How many of the defenders are left then, and below, how many of the attackers.</param>
        internal void Expect(float lasts, int defenders, int attackers)
        {
            Ends = flights.Clock + lasts;
            survive[0] = defenders;
            survive[1] = attackers;
            // Another fleet may have changed who wins. Then those who have left already are needed again.
            if (Gone(true) > defenders) CallBack(true);
            if (Gone(false) > attackers) CallBack(false);
        }

        internal int Survivors(bool defends) => survive[defends ? 0 : 1];

        // How many flights of each side the ovals are for, before both sides are here.
        internal void Foresee(int defending, int attacking)
        {
            begun = false;
            // Nobody has left this one yet.
            CallBack(true);
            CallBack(false);
            for (int side = 0; side < 2; side++)
            {
                int flights = side == 0 ? defending : attacking;
                int main = ovals.Count < 2 ? flights : Math.Clamp((int)MathF.Round(ovals.Share(0) * flights), 1, Holds(0, side == 0));
                foreseen[2 * side] = main;
                foreseen[2 * side + 1] = Math.Max(0, flights - main);
            }
        }

        // How many flights of a side there is room for on an oval.
        int Holds(int oval, bool defends)
        {
            if (ovals.Count < 2) return int.MaxValue;
            return MostOnOval + (oval == 0 && !defends ? 1 : 0);
        }

        // How many flights of a side fight or are about to on an oval, but for one.
        int Flying(bool defends, int oval, DartFlight but = null)
        {
            int count = 0;
            foreach (DartFlight flight in flights.Side(defends))
                if (flight != but && flight.Count > 0 && flight.Plan.Oval == oval && flight.Task is FlightTask.Joins or FlightTask.Fights) count++;
            return count;
        }

        // How many flights of a side may be on an oval, seeing how many enemies are there.
        int Room(bool defends, int oval)
        {
            if (ovals.Count < 2) return int.MaxValue;
            int foes = begun ? Flying(!defends, oval) : foreseen[(defends ? 2 : 0) + oval];
            return foes == 0 ? 0 : Math.Min(Holds(oval, defends), foes + MoreThanFoes);
        }

        // Whether a flight can leave the battle: those who are out of it must be among those who are left in the end.
        bool MayLeave(DartFlight flight)
        {
            return Gone(flight.Defends) + (flight.Done ? 0 : flight.Count) <= survive[flight.Defends ? 0 : 1];
        }

        // How many Darts of a side have left the battle early.
        int Gone(bool defends)
        {
            int darts = 0;
            foreach (DartFlight flight in flights.Side(defends))
                if (flight.Done) darts += flight.Count;
            return darts;
        }

        void CallBack(bool defends)
        {
            foreach (DartFlight flight in flights.Side(defends)) flight.Done = false;
        }

        /// <summary>Has every flight of a side that has nothing to do there yet take part in the battle.</summary>
        /// <param name="again">The battle has been laid out anew: those that are on their way already make for the new place.</param>
        internal void Engage(bool defends, bool again = false)
        {
            List<DartFlight> side = flights.Side(defends);
            // The defenders come first. As long as nobody of the enemy knows where to fight, they go by how many are to.
            begun = begun && !again || flights.Attacking.Count > 0 && flights.Defending.Count > 0
                && (!defends || Flying(false, 0) + Flying(false, 1) > 0);
            for (int i = 0; i < side.Count; i++)
                if (again || side[i].Task is FlightTask.Orbit or FlightTask.Home && !side[i].Done) Engage(side[i]);
        }

        internal void Engage(DartFlight flight)
        {
            if (ovals.Count == 0 || flight.Count == 0 || flights.Clock > Ends - WorthIt && flight.Circles) return;
            // One that has yet to get here does not fight before it does.
            float first = ovals.First(flight.Defends, flights.Clock);
            float begins = MathF.Max(0f, flight.Arrives - ovals.Opens) + first;
            List<DartFlight> side = flights.Side(flight.Defends);
            FlightPlan best = FlightPlan.None;
            // A fleet goes on to the ovals the way it has parted.
            int onLeft = flight.Flank == 0 || flight.Defends ? -1 : ovals.OnTheLeft(new Vector2(MathF.Cos(flight.Heading), MathF.Sin(flight.Heading)));
            bool room = false;
            for (int i = 0; i < ovals.Count; i++) room |= Flying(flight.Defends, i, flight) < Room(flight.Defends, i);
            if (!room)
            {
                // Whoever circles here waits there until somebody is needed. Whoever comes from elsewhere can't.
                if (flight.Circles) return;
                if (MayLeave(flight) && flights.Landings.Leave(flight, side, float.PositiveInfinity)) return;
            }
            for (int i = 0; i < ovals.Count; i++)
            {
                if (room && Flying(flight.Defends, i, flight) >= Room(flight.Defends, i)) continue;
                if (onLeft >= 0 && (i == onLeft) != (flight.Flank > 0)) continue;
                FlightPlan plan = flight.Plan.Route.Orbits(flight.Along) ? FlightPlan.None : RunsIn(flight, side, i, begins);
                if (!plan.Found) plan = flights.Planner.ToOval(flights.Space, flight, side, ovals[i], i, flights.Clock, first, begins);
                // Both sides spread over the ovals, or each would end up alone on one.
                plan.Cost += Spreading * On(side, i, flight) / (ovals.Count * ovals.Share(i));
                if (plan.Cost < best.Cost) best = plan;
            }
            if (!best.Found) return;
            // Whoever waits in the orbit goes from the end of it that is near the battle. Until it is there it circles on.
            if (flight.Circles && begun && best.Turning > TurnsAtMost) return;
            flight.Take(best, best.Task == FlightTask.Joins ? 0.6f : best.Entry, flights.Space.Clear);
        }

        // One that flies the way of the first charge already only has to move over to it.
        FlightPlan RunsIn(DartFlight flight, List<DartFlight> side, int number, float begins)
        {
            ovals[number].At(0f, flight.Defends, out Vector2 middle, out Vector2 way);
            var nose = new Vector2(MathF.Cos(flight.Heading), MathF.Sin(flight.Heading));
            Vector2 off = flight.Position - middle;
            float from = Vector2.Dot(off, way);
            float aside = MathF.Abs(way.X * off.Y - way.Y * off.X);
            if (Vector2.Dot(nose, way) < BattleOvals.HeadOn || from > 0f || aside > 1.3f) return FlightPlan.None;
            float arrives = MathF.Max(begins, flights.Clock - from / RunIn);
            float turn = FlightPlanner.Turn(side, flight, ovals[number], number, ovals.First(flight.Defends, flights.Clock), arrives);
            return new FlightPlan
            {
                Route = FlightRoute.On(ovals[number], flight.Defends, from),
                Task = FlightTask.Fights,
                Cost = turn - flights.Clock + 0.8f * aside,
                Oval = number,
                Middle = turn,
                Entry = Math.Clamp(3.4f * aside, 1f, 2.6f)
            };
        }

        // Those who are too many on an oval, or without an enemy there, leave it: for the other one where there is room and an
        // enemy, or else home. Those who wait in the orbit come in as there is room.
        internal void Rearrange(List<DartFlight> side)
        {
            if (ovals.Count < 2 || !begun) return;
            for (int i = 0; i < side.Count; i++)
            {
                DartFlight flight = side[i];
                if (flight.Count == 0) continue;
                if (flight.Task == FlightTask.Orbit || flight.Task == FlightTask.Home && !flight.Done)
                {
                    if (flight.Circles && flights.Clock >= flight.Asks)
                    {
                        flight.Asks = flights.Clock + AsksEvery;
                        Engage(flight);
                    }
                    continue;
                }
                if (flight.Task != FlightTask.Fights || flight.Count <= WorldFlights.Scraps && Joins(flight, side)) continue;
                int oval = flight.Plan.Oval, other = 1 - oval;
                if (Flying(flight.Defends, oval) <= Room(flight.Defends, oval))
                {
                    flight.Alone = flights.Clock;
                    continue;
                }
                float looks = flights.Clock - flight.Alone - Patience;
                if (looks < 0f || flights.Clock < flight.Asks) continue;
                flight.Asks = flights.Clock + AsksEvery;
                if (Flying(flight.Defends, other) < Room(flight.Defends, other))
                {
                    FlightPlan plan = flights.Planner.ToOval(flights.Space, flight, side, ovals[other], other, flights.Clock, ovals.First(flight.Defends, flights.Clock), float.NegativeInfinity);
                    if (plan.Cost > GoodWay + Settles * looks) continue;
                    flight.Take(plan, 0.6f, flights.Space.Clear);
                }
                else if (MayLeave(flight)) flights.Landings.Leave(flight, side, GoodWayHome + Settles * looks);
            }
        }

        // What is left of a flight makes for the one on its oval that it gets to soonest, and takes the turn right behind it:
        // it lets it come past, or hurries after it. Once it is there it takes the seats that are free.
        bool Joins(DartFlight flight, List<DartFlight> side)
        {
            if (flight.Joins != null && Takes(flight.Joins, flight)) return true;
            flight.Joins = null;
            float lap = ovals[flight.Plan.Oval].LapSeconds, least = Detour, by = 0f;
            foreach (DartFlight other in side)
            {
                if (other == flight || !Takes(other, flight)) continue;
                float later = MathF.IEEERemainder(other.Plan.Middle + Close - flight.Plan.Middle, lap);
                float takes = later > 0f ? PerSecondLater * later : -PerSecondSooner * later;
                if (takes >= least) continue;
                least = takes;
                by = later;
                flight.Joins = other;
            }
            flight.Plan.Middle += by;
            return flight.Joins != null;
        }

        // Whether a flight on the same oval has seats for what is left of another one.
        static bool Takes(DartFlight flight, DartFlight rest)
        {
            return flight.Count > 0 && flight.Count + rest.Count <= FlightSeats.Most && flight.Plan.Oval == rest.Plan.Oval
                && flight.Task is FlightTask.Fights or FlightTask.Joins && !flight.Circles;
        }

        // How many Darts of a side fight or are about to on an oval, but for one flight.
        static int On(List<DartFlight> side, int oval, DartFlight but = null)
        {
            int darts = 0;
            foreach (DartFlight flight in side)
                if (flight != but && flight.Plan.Oval == oval && flight.Task is FlightTask.Joins or FlightTask.Fights) darts += flight.Count;
            return darts;
        }

        /// <summary>How much rather a Dart falls on the oval of a flight because of how many of its side fight there.</summary>
        internal float Crowd(DartFlight flight)
        {
            int oval = flight.Plan.Oval == 0 ? 0 : 1;
            return ovals.Count < 2 ? 0f : ThinsOut * On(flights.Side(flight.Defends), oval) / ovals.Share(oval);
        }
    }
}
