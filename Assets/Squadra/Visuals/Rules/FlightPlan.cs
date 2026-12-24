using System;

namespace Squadra.Visuals
{
    /// <summary>What a flight is to do: the way it takes, what for, and when it is to be where.</summary>
    struct FlightPlan
    {
        // From this speed on a flight in its orbit waits no longer to set out.
        const float SetsOut = 1.6f;

        const float Slowest = 1.2f;
        const float Fastest = 2.4f;

        // How quickly one that comes home slows down to the pace of the orbit.
        const float Slowing = 0.95f;

        public FlightRoute Route;
        public FlightTask Task;

        /// <summary>What speaks against it.</summary>
        public float Cost;

        /// <summary>When it is at the end of its route.</summary>
        public float Due;

        /// <summary>The oval it leads to, and when it passes the middle of its first charge there.</summary>
        public int Oval;
        public float Middle;

        /// <summary>The angle at which it joins the orbit, how fast it comes, and how far along it slows down.</summary>
        public float Entry;
        public float Cruise;
        public float Stops;

        public static FlightPlan None => new FlightPlan { Cost = float.PositiveInfinity };

        public readonly bool Found => Cost < float.PositiveInfinity;

        /// <summary>How fast a flight is to be that has come so far.</summary>
        /// <param name="pace">How fast Darts circle the world.</param>
        /// <param name="left">Whether it has set out from the orbit. One with time to spare stays there for a while.</param>
        public readonly float Speed(float along, float clock, float pace, ref bool left)
        {
            switch (Task)
            {
                case FlightTask.Joins when along < Route.Length:
                    float needed = (Route.Length - along) / MathF.Max(0.05f, Due - clock);
                    if (!left && needed < SetsOut && Route.Orbits(along)) return pace;
                    left = true;
                    return Math.Clamp(needed, Slowest, Fastest);
                case FlightTask.Joins:
                case FlightTask.Fights:
                    float time = clock - Middle;
                    BattleOval oval = Route.Oval;
                    return Math.Clamp(oval.SpeedAfter(time) + 1.8f * (oval.Along(time) - Route.OnOvalAt(along)), 1f, Fastest);
                case FlightTask.Home:
                    float goes = MathF.Max(0f, Route.Length + Stops - along);
                    return MathF.Min(Cruise, MathF.Sqrt(pace * pace + 2f * Slowing * goes));
                default:
                    return Route.EndsInOrbit ? pace : Cruise;
            }
        }
    }
}
