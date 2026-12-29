using System;
using System.Collections.Generic;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// Who takes part in a battle: every flight that finds a turn in it and an enemy there, so that nobody has to queue. The
    /// others wait in the orbit until somebody is needed, or leave early.
    /// </summary>
    internal sealed class BattleOrders
    {
        // How fast the attackers get up to their charge.
        const float RunIn = 1.75f;

        // The most flights of the defenders in the largest battle: one turn stays free, so that a gap shows where they begin.
        // The attackers may have that one as well, as they can't wait elsewhere. Nor has a side more than this many more flights
        // in it than the enemy.
        const int MostDefending = BattleGround.Most - 1;
        const int MoreThanFoes = 1;

        // A flight that comes straight at a battle flies on into the charge if it is no more than so much too early for its
        // turn, or else if there is no better way.
        const float TooEarly = 0.4f;

        // Nobody joins a battle that is over so soon. Nor does anybody who circles here set out for one that has begun by a way
        // that turns by more than this, in radians: it waits for a better moment.
        const float WorthIt = 1.2f;
        const float TurnsAtMost = 4.2f;

        // Those who are too many look for a way home after so long, and then this often. What a good way may cost at most, and by
        // how much they lower their sights for every second they have looked.
        const float Patience = 0.3f;
        const float AsksEvery = 0.1f;
        const float GoodWayHome = 4f;

        // One of a fleet that comes in while the battle is full turns for the orbit only if the way there costs no more than this.
        // Otherwise it would cut through those who join, and it had rather join as well.
        const float WayBack = 4f;
        const float Settles = 1.5f;

        // What the way over to another flight may cost for what is left of one. How many seconds behind that one it comes in, or
        // before it, and over what distance it turns onto that way.
        const float Detour = 8f;
        internal const float Close = 0.15f;
        const float Closes = 1.2f;

        // The two flights that are to meet as the battle ends are spared as long as others can fall: this much speaks against them.
        const float Spared = 12f;

        // How much rather somebody falls where the whole side is than where nobody else is.
        const float ThinsOut = 2f;

        readonly WorldFlights flights;
        readonly BattleGround ground;
        readonly int[] survive = new int[2];
        readonly int[] foreseen = new int[2];
        bool begun;        // both sides are here

        internal BattleOrders(WorldFlights flights, BattleGround ground)
        {
            this.flights = flights;
            this.ground = ground;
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

        // How many flights of each side there are going to be, before both sides are here.
        internal void Foresee(int defending, int attacking)
        {
            begun = false;
            // Nobody has left this one yet.
            CallBack(true);
            CallBack(false);
            foreseen[0] = defending;
            foreseen[1] = attacking;
        }

        // How many flights of a side fight or are about to, but for one.
        int Flying(bool defends, DartFlight but = null)
        {
            int count = 0;
            foreach (DartFlight flight in flights.Side(defends))
                if (flight != but && flight.Count > 0 && flight.Task is FlightTask.Joins or FlightTask.Fights) count++;
            return count;
        }

        // How many flights of a side may take part, seeing how many enemies there are.
        int Room(bool defends)
        {
            if (flights.Small) return int.MaxValue;
            int foes = begun ? Flying(!defends) : foreseen[defends ? 1 : 0];
            return foes == 0 ? 0 : Math.Min(defends ? Math.Min(ground.Room, MostDefending) : ground.Room, foes + MoreThanFoes);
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
            begun = begun && !again || flights.Attacking.Count > 0 && flights.Defending.Count > 0 && (!defends || Flying(false) > 0);
            for (int i = 0; i < side.Count; i++)
                if (again || side[i].Task is FlightTask.Orbit or FlightTask.Home && !side[i].Done) Engage(side[i]);
        }

        internal void Engage(DartFlight flight)
        {
            if (ground.Turns == 0 || flight.Count == 0 || flights.Clock > Ends - WorthIt && flight.Circles) return;
            // One that has yet to get here does not fight before it does.
            float begins = MathF.Max(0f, flight.Arrives - ground.Opens) + ground.First(flight.Defends);
            List<DartFlight> side = flights.Side(flight.Defends);
            if (Flying(flight.Defends, flight) >= Room(flight.Defends))
            {
                // Whoever circles here waits there until somebody is needed. Whoever comes from elsewhere can't.
                if (flight.Circles) return;
                if (MayLeave(flight) && flights.Landings.Leave(flight, side, WayBack)) return;
            }
            // A fleet goes on to the branches the way it has parted. Those of the left come in from the left.
            var way = new Vector2(MathF.Cos(flight.Heading), MathF.Sin(flight.Heading));
            int branch = flight.Flank == 0 || flight.Defends || !ground.Faces(way) ? -1 : flight.Flank > 0 ? 0 : 1;
            FlightPlan best = FlightPlan.None;
            if (Flying(true) + Flying(false) == 0)
            {
                // Whoever comes first chooses the branch on which the battle begins.
                int begin = ground.Begins;
                for (int i = 0; i < 2; i++)
                {
                    ground.Begins = i;
                    FlightPlan plan = Joining(flight, side, begins, branch);
                    if (plan.Cost >= best.Cost) continue;
                    best = plan;
                    begin = i;
                }
                ground.Begins = begin;
            }
            else best = Joining(flight, side, begins, branch);
            // Whoever waits in the orbit goes from the end of it that is near the battle. Until it is there it circles on.
            if (!best.Found) return;
            flight.Take(best, best.Task == FlightTask.Joins ? 0.6f : best.Entry, flights.Space.Clear);
        }

        // The best way into the battle for a flight.
        FlightPlan Joining(DartFlight flight, List<DartFlight> side, float begins, int branch)
        {
            FlightPlan best = FlightPlan.None;
            if (!flight.Plan.Route.Orbits(flight.Along))
            {
                for (int leans = 0; leans < 2; leans++)
                {
                    if (branch >= 0 && leans != branch) continue;
                    FlightPlan plan = RunsIn(flight, side, leans, begins);
                    if (plan.Cost < best.Cost) best = plan;
                }
            }
            if (best.Found && best.Early < TooEarly) return best;
            FlightPlan other = flights.Planner.ToLoops(flights.Space, flight, side, ground, flights.Clock, begins, branch,
                flight.Circles && begun ? TurnsAtMost : float.PositiveInfinity);
            return other.Cost < best.Cost ? other : best;
        }

        // One that flies the way of a charge already only has to move over to it.
        FlightPlan RunsIn(DartFlight flight, List<DartFlight> side, int leans, float begins)
        {
            BattleLoops loops = ground.LoopsFor(begins, leans > 0, flight.Line);
            loops.At(0f, flight.Defends, out Vector2 middle, out Vector2 way);
            var nose = new Vector2(MathF.Cos(flight.Heading), MathF.Sin(flight.Heading));
            Vector2 off = flight.Position - middle;
            float from = Vector2.Dot(off, way);
            float aside = MathF.Abs(way.X * off.Y - way.Y * off.X);
            if (Vector2.Dot(nose, way) < BattleGround.HeadOn || from > 0f || aside > 1.3f) return FlightPlan.None;
            float arrives = MathF.Max(begins, flights.Clock - from / RunIn);
            float charges = ground.Turn(side, flight, arrives, leans, out int turn, out _);
            float early = charges - arrives;
            // Without a turn of its own nobody tells it later that it is too early.
            if (turn < 0) arrives = charges;
            return new FlightPlan
            {
                Route = FlightRoute.On(ground.LoopsFor(arrives, leans > 0, flight.Line), flight.Defends, from),
                Task = FlightTask.Fights,
                Cost = FlightPlanner.PerSecondToCharge * (arrives - flights.Clock) + 0.8f * aside + FlightPlanner.PerSecondEarly * early,
                Early = early,
                Turn = turn,
                Middle = arrives,
                Mirrored = leans > 0,
                Entry = Math.Clamp(3.4f * aside, 1f, 2.6f)
            };
        }

        // Those who are too many leave a battle for home. Those who wait in the orbit come in as there is room.
        internal void Rearrange(List<DartFlight> side)
        {
            if (flights.Small || ground.Turns == 0 || !begun) return;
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
                if (flight.Task == FlightTask.Fights && flight.Count <= WorldFlights.Scraps && !ground.IsLast(flight) && Joins(flight, side)) continue;
                // One that has yet to get into the battle has not looked for a way home either.
                if (flight.Task != FlightTask.Fights || Flying(flight.Defends) <= Room(flight.Defends))
                {
                    flight.Alone = flights.Clock;
                    continue;
                }
                float looks = flights.Clock - flight.Alone - Patience;
                if (looks < 0f || flights.Clock < flight.Asks) continue;
                flight.Asks = flights.Clock + AsksEvery;
                if (MayLeave(flight)) flights.Landings.Leave(flight, side, GoodWayHome + Settles * looks);
            }
        }

        // What is left of a flight makes for the one that it has the easiest way to, wherever on the loops that is, and comes in
        // right behind it or before it. Once it is there it takes the seats that are free.
        bool Joins(DartFlight flight, List<DartFlight> side)
        {
            if (flight.Joins != null && Takes(flight.Joins, flight)) return true;
            flight.Joins = null;
            if (flights.Clock < flight.Asks) return false;
            flight.Asks = flights.Clock + AsksEvery;
            // One that others are on their way to waits for them.
            foreach (DartFlight other in side)
                if (other.Count > 0 && other.Joins == flight) return false;
            var best = new FlightPlan { Cost = Detour };
            DartFlight joins = null;
            foreach (DartFlight other in side)
            {
                if (other == flight || other.Joins != null || !Takes(other, flight)) continue;
                for (int i = 0; i < 2; i++)
                {
                    FlightPlan plan = flights.Planner.ToFlight(flight, other, i == 0 ? Close : -Close, flights.Clock);
                    if (plan.Cost >= best.Cost) continue;
                    best = plan;
                    joins = other;
                }
            }
            if (joins == null) return false;
            flight.Take(best, Closes, flights.Space.Clear);
            flight.Joins = joins;
            return true;
        }

        // Whether a flight has seats for what is left of another one.
        static bool Takes(DartFlight flight, DartFlight rest)
        {
            return flight.Count > 0 && flight.Count + rest.Count <= FlightSeats.Most
                && flight.Task is FlightTask.Fights or FlightTask.Joins && !flight.Circles;
        }

        /// <summary>What speaks against losing somebody of a flight, besides how many there are of it.</summary>
        internal float Spares(DartFlight flight)
        {
            List<DartFlight> side = flights.Side(flight.Defends);
            if (ground.IsLast(flight) && !BattleGround.IsAlone(flight, side)
                && !ground.OthersMeet(flights.Side(true), flights.Side(false), flights.Clock, Ends)) return Spared;
            // They fall where there are more of them, so that neither loop is empty long before the other.
            int here = 0, all = 0;
            bool left = ground.IsLeft(flight);
            foreach (DartFlight mate in side)
            {
                if (!(mate.Task is FlightTask.Fights or FlightTask.Joins)) continue;
                all += mate.Count;
                if (ground.IsLeft(mate) == left) here += mate.Count;
            }
            return all == 0 || flights.Small ? 0f : -ThinsOut * here / all;
        }
    }
}
