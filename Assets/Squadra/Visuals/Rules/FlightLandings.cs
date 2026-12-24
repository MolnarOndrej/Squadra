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
        // battle. How much of the orbit may be filled with flights that make room for each other, and how near to each other
        // two count as in the same place.
        const float FurthestOn = 4f;
        const int LooksAgain = 2;
        const float HomeAfter = 0.8f;
        const float Filled = 0.92f;
        const float MostRoom = 1.2f;
        const float Same = 0.3f;

        // How far outside those who circle here already the others pass them.
        const float Passes = 0.3f;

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
            flight.Outside = flights.Space.Residents > 0 ? -flights.Space.Way * Passes : 0f;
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

        // Spreads those who are to circle here round the orbit: whoever has another one too close behind it flies on further
        // before it slows down.
        void MakeRoom(List<DartFlight> side, float furthest)
        {
            float round = 2f * MathF.PI * flights.Space.Ring;
            homing.Clear();
            foreach (DartFlight flight in side)
            {
                if (flight.Task != FlightTask.Home || flight.Count == 0) continue;
                float place = flight.Plan.Place(flights.Space, flight.Along, flights.Clock);
                flight.EndsUp = place - round * MathF.Floor(place / round);
                int i = homing.Count;
                homing.Add(flight);
                for (; i > 0 && Ahead(homing[i - 1], flight); i--) homing[i] = homing[i - 1];
                homing[i] = flight;
            }
            int count = homing.Count;
            if (count < 2) return;
            // Whoever has the widest gap behind it comes last, and gives way to nobody if that can be.
            int first = 0;
            float widest = 0f;
            for (int i = 0; i < count; i++)
            {
                float gap = homing[i].EndsUp - homing[(i + count - 1) % count].EndsUp + (i == 0 ? round : 0f);
                if (gap <= widest) continue;
                widest = gap;
                first = i;
            }
            float room = MathF.Min(MostRoom, Filled * round / count), last = float.NegativeInfinity;
            for (int k = 0; k < 2 * count; k++)
            {
                DartFlight flight = homing[(first + k) % count];
                float at = flight.EndsUp + round * ((first + k) / count);
                float push = last + room - at;
                last = MathF.Max(at, last + room);
                if (push < 0.02f || flight.Plan.Stops >= furthest) continue;
                flight.EndsUp += push;
                flight.Plan.Stops = MathF.Min(furthest, flight.Plan.Stops + push / (1f - flights.Space.Pace / flight.Plan.Cruise));
            }
        }

        // Whether one is further round the orbit than another. Of two in the same place it is the first to get there.
        static bool Ahead(DartFlight one, DartFlight other)
        {
            float ahead = one.EndsUp - other.EndsUp;
            return MathF.Abs(ahead) < Same ? one.Plan.Due < other.Plan.Due : ahead > 0f;
        }
    }
}
