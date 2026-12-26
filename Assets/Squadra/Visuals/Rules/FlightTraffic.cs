using System;
using System.Collections.Generic;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// Where the other flights of a side are going to be during the next few seconds, so that one that looks for its
    /// way can keep clear of them.
    /// </summary>
    sealed class FlightTraffic
    {
        const int Moments = 26;

        // The middle of a flight is this far behind its leader. The middles of two are to stay this far apart.
        const float Middle = 0.22f;
        const float Apart = 0.8f;

        // What a second right on top of another flight costs.
        const float PerSecond = 14f;

        Vector2[] places = new Vector2[16 * Moments];
        int flights;
        float now;
        float every;
        FlightSpace space;

        /// <summary>Looks ahead at all flights but one that have been told already what to do.</summary>
        /// <param name="seconds">How far ahead.</param>
        public void Look(in FlightSpace room, List<DartFlight> side, DartFlight self, float clock, float seconds)
        {
            space = room;
            now = clock;
            every = seconds / Moments;
            flights = 0;
            if (places.Length < side.Count * Moments) places = new Vector2[2 * side.Count * Moments];
            foreach (DartFlight flight in side)
            {
                if (flight == self || flight.Count == 0 || flight.Task == FlightTask.Orbit) continue;
                bool left = flight.Left;
                float along = flight.Along;
                for (int i = 0; i < Moments; i++) places[flights * Moments + i] = Next(flight.Plan, i, ref along, ref left);
                flights++;
            }
        }

        /// <summary>What it costs to come close to others on a way.</summary>
        /// <param name="most">Beyond this it no longer matters how much.</param>
        public float Cost(in FlightPlan plan, float most)
        {
            float cost = 0f;
            float along = 0f;
            bool left = false;
            for (int i = 0; i < Moments && cost < most; i++)
            {
                Vector2 at = Next(plan, i, ref along, ref left);
                for (int f = 0; f < flights; f++)
                {
                    float apart = Vector2.DistanceSquared(places[f * Moments + i], at);
                    if (apart >= Apart * Apart) continue;
                    float close = 1f - MathF.Sqrt(apart) / Apart;
                    cost += PerSecond * every * close * close;
                }
            }
            return cost;
        }

        // Where the middle of a flight is at a moment. Beyond the world it is out of everyone's way.
        Vector2 Next(in FlightPlan plan, int moment, ref float along, ref bool left)
        {
            FlightPoint point = plan.Route.Sharp(along - Middle);
            float speed = plan.Speed(along, now + moment * every, space.Pace, ref left);
            if (plan.Route.Orbits(along)) speed = space.Pace + (speed - space.Pace) * 0.9f;
            along += speed * every;
            return point.Beyond ? new Vector2(1e4f, 1e4f) + point.Position : point.Position;
        }
    }
}
