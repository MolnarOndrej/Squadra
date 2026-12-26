using System;

namespace Squadra.Visuals
{
    /// <summary>What a flight is to do: the way it takes, what for, and when it is to be where.</summary>
    struct FlightPlan
    {
        // A flight that comes out of the orbit takes its time until it has to be this fast to get there when it is
        // expected: it circles on, and then flies out at an easy speed. So those who are too early don't get there too early.
        const float SetsOut = 1.6f;
        const float Easy = 0.85f;

        const float Slowest = 1.2f;
        const float Fastest = 2.4f;

        public FlightRoute Route;
        public FlightTask Task;

        /// <summary>What speaks against it.</summary>
        public float Cost;

        /// <summary>How far it turns on the way to a battle, in radians.</summary>
        public float Turning;

        /// <summary>When it is at the end of its route.</summary>
        public float Due;

        /// <summary>The oval it leads to, and when it passes the middle of its first charge there.</summary>
        public int Oval;
        public float Middle;

        /// <summary>The angle at which it joins the orbit, how fast it comes, and how far along it slows down.</summary>
        public float Entry;
        public float Cruise;
        public float Stops;

        /// <summary>How quickly it slows down to the pace of the orbit.</summary>
        public float Slowing;

        public static FlightPlan None => new FlightPlan { Cost = float.PositiveInfinity };

        public readonly bool Found => Cost < float.PositiveInfinity;

        /// <summary>
        /// Where on the orbit it is to end up once it circles with the rest: how far along the orbit it would have been at
        /// the time zero. Two flights keep as far apart there as these places are.
        /// </summary>
        /// <param name="along">How far it has come.</param>
        public readonly float Place(in FlightSpace space, float along, float clock)
        {
            float goes = MathF.Max(0f, Route.Length + Stops - along);
            float slows = (Cruise * Cruise - space.Pace * space.Pace) / (2f * Slowing);
            float takes = goes > slows
                ? (goes - slows) / Cruise + (Cruise - space.Pace) / Slowing
                : (MathF.Sqrt(space.Pace * space.Pace + 2f * Slowing * goes) - space.Pace) / Slowing;
            return space.Way * space.Ring * Entry + Stops - space.Pace * (clock + takes);
        }

        /// <summary>How fast a flight is to be that has come so far.</summary>
        /// <param name="pace">How fast Darts circle the world.</param>
        /// <param name="left">Whether it is off to the battle. One with time to spare is not yet.</param>
        public readonly float Speed(float along, float clock, float pace, ref bool left)
        {
            switch (Task)
            {
                case FlightTask.Joins when along < Route.Length:
                    float needed = (Route.Length - along) / MathF.Max(0.05f, Due - clock);
                    if (!left && needed < SetsOut && Route.LeavesOrbit) return Route.Orbits(along) ? pace : MathF.Max(Easy, pace);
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
