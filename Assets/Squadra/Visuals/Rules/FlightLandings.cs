using System;
using System.Collections.Generic;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// How flights come into the orbit of their world, from elsewhere or from a battle: by which way, and spread round it so
    /// that no crowd forms.
    /// </summary>
    internal sealed class FlightLandings
    {
        // How far past the place where it joins the orbit a flight may slow down at the latest, which is sooner after a
        // battle, in what steps it is tried where, and what each unit further costs. All of them land in the same place, so
        // without this they would be in one heap there.
        const float FurthestOn = 4f;
        const int LooksAgain = 2;
        const float HomeAfter = 3f;
        const float Further = 0.25f;
        const float PerUnitFurther = 0.3f;

        // How far outside those who circle here already the others pass them.
        const float Passes = 0.45f;

        // If there are at least so many to pass.
        const float PassesFrom = 2f;

        // How fast a fleet comes in: no faster than it has travelled.
        const float ComesIn = 1.6f;

        // How much slower each further one comes in than the one ahead of it, so that they draw apart. Those who break
        // out of their line one by one need less of that.
        const float LaterSlower = 0.14f;
        const float LaterBreaks = 0.05f;

        // How quickly it slows down: so gently that it is still well above the pace of the orbit as it breaks out of its
        // line, and has that pace at the end of the bend. Whoever comes from a battle is in more of a hurry.
        const float LandsGently = 0.65f;
        const float FromBattle = 1f;
        const float FromBattleSpeed = 1.75f;

        // Where a way home that is clear of the others costs more than this, a flight flies this slowly and lets them go
        // first.
        const float Dear = 12f;
        const float Waits = 1.3f;

        readonly WorldFlights flights;
        readonly List<DartFlight> homing = new List<DartFlight>();

        internal FlightLandings(WorldFlights flights) => this.flights = flights;

        /// <summary>Has every flight fly into the orbit: after a battle, or because none comes about.</summary>
        internal void GoHome(bool defends)
        {
            List<DartFlight> side = flights.Side(defends);
            // Those who fly toward the world already choose first. The others need longer anyway.
            while (true)
            {
                DartFlight next = null;
                float least = float.PositiveInfinity;
                foreach (DartFlight flight in side)
                {
                    if (!(flight.Task is FlightTask.Joins or FlightTask.Fights) || flight.Count == 0) continue;
                    float needs = flight.Position.X * MathF.Cos(flight.Heading) + flight.Position.Y * MathF.Sin(flight.Heading);
                    if (needs >= least) continue;
                    least = needs;
                    next = flight;
                }
                if (next == null) break;
                GoHome(next, side, FromBattleSpeed, FromBattle, 0);
                if (next.Task != FlightTask.Home) break;
            }
            MakeRoom(side, HomeAfter);
        }

        /// <summary>Has the flights that have just come in land: some the way the orbit runs, the others round the far side.</summary>
        internal void Land(bool defends)
        {
            List<DartFlight> side = flights.Side(defends);
            foreach (DartFlight flight in side) flight.Lands = Lands(flight);
            // The first ones to choose don't know yet what the others are going to do. So everyone looks again.
            for (int turn = 0; turn < LooksAgain; turn++)
            {
                foreach (DartFlight flight in side)
                {
                    if (!flight.Lands) continue;
                    // Those who are to pass the world where the orbit runs their way join it there.
                    float aside = Aside(flight);
                    int with = 0, against = 0;
                    foreach (DartFlight other in side)
                    {
                        if (other == flight || !other.Lands) continue;
                        if (Aside(other) > aside) with++;
                        else against++;
                    }
                    bool far = with > against || with == against && with > 0 && aside < 0f;
                    GoHome(flight, side, ComesIn - (far ? LaterBreaks : LaterSlower) * flight.Row, LandsGently, far ? -1 : 1);
                    MakeRoom(side, FurthestOn);
                }
            }
            foreach (DartFlight flight in side) flight.Lands = false;
        }

        static bool Lands(DartFlight flight) => flight.Task == FlightTask.Orbit && !flight.Plan.Route.EndsInOrbit;

        // How far to the side where the orbit runs its way a flight is going to pass the world.
        float Aside(DartFlight flight)
        {
            return -flights.Space.Way * (MathF.Cos(flight.Heading) * flight.Position.Y - MathF.Sin(flight.Heading) * flight.Position.X);
        }

        void GoHome(DartFlight flight, List<DartFlight> side, float speed, float slowing, int round)
        {
            FlightPlan plan;
            if (flight.Plan.Route.Orbits(flight.Along))
            {
                // It has not left yet.
                float at = flight.Plan.Route.AngleAt(flight.Along);
                plan = new FlightPlan
                {
                    Route = FlightRoute.Round(flights.Space.Orbit, flights.Space.Ring, flights.Space.Way, at),
                    Task = FlightTask.Home,
                    Entry = at,
                    Due = flights.Clock,
                    Cruise = speed,
                    Slowing = slowing
                };
                flight.Take(plan, 0.6f, flights.Space.Clear);
                return;
            }
            plan = round < 0 ? flights.Planner.RoundTheFarSide(flights.Space, flight, side, flights.Clock, speed, slowing) : flights.Planner.ToOrbit(flights.Space, flight, side, flights.Clock, speed, slowing, round);
            if (!plan.Found) plan = flights.Planner.ToOrbit(flights.Space, flight, side, flights.Clock, speed, slowing, 0);
            if (round == 0 && plan.Found && plan.Cost > Dear)
            {
                // The others are in its way: rather than flying round them it takes its time.
                FlightPlan slower = flights.Planner.ToOrbit(flights.Space, flight, side, flights.Clock, Waits, slowing, round);
                if (slower.Cost < plan.Cost) plan = slower;
            }
            if (plan.Found) flight.Take(plan, 0.6f, flights.Space.Clear);
        }

        // Has a flight leave the battle before it ends.
        internal bool Leave(DartFlight flight, List<DartFlight> side, float most)
        {
            bool fights = flight.Task is FlightTask.Joins or FlightTask.Fights;
            FlightPlan plan = flights.Planner.ToOrbit(flights.Space, flight, side, flights.Clock, fights ? FromBattleSpeed : ComesIn, fights ? FromBattle : LandsGently, 0);
            if (!plan.Found || plan.Cost > most) return false;
            flight.Take(plan, 0.6f, flights.Space.Clear);
            flight.Done = true;
            return true;
        }

        // Spreads those who are to circle here round the orbit: each one flies on to where it has room before it slows down.
        // Those who get there first choose first.
        void MakeRoom(List<DartFlight> side, float furthest)
        {
            homing.Clear();
            foreach (DartFlight flight in side)
            {
                if (flight.Task != FlightTask.Home || flight.Count == 0) continue;
                int i = homing.Count;
                homing.Add(flight);
                for (; i > 0 && homing[i - 1].Plan.Due > flight.Plan.Due; i--) homing[i] = homing[i - 1];
                homing[i] = flight;
            }
            foreach (DartFlight flight in homing)
            {
                flights.Planner.Crowd.Look(flights.Space, side, flight, flights.Clock);
                FlightPlan plan = flight.Plan;
                float least = float.PositiveInfinity, soonest = plan.Stops;
                for (float stops = soonest; stops <= MathF.Max(furthest, soonest); stops += Further)
                {
                    plan.Stops = stops;
                    float cost = flights.Planner.Crowding(flights.Space, plan, flight.Along, flights.Clock) + PerUnitFurther * (stops - soonest);
                    if (cost >= least) continue;
                    least = cost;
                    flight.Plan.Stops = stops;
                }
                // One that comes to an empty stretch has nobody to pass.
                if (flights.Space.Residents > 0 || flights.Planner.Passed(flights.Space, flight.Plan, flight.Along, flights.Clock) >= PassesFrom)
                    flight.Outside = -flights.Space.Way * Passes;
            }
        }
    }
}
