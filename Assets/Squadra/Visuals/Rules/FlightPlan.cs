using System;

namespace Squadra.Visuals
{
    /// <summary>What a flight is to do: the way it takes, what for, and when it is to be where.</summary>
    struct FlightPlan
    {
        // A flight that comes out of the orbit takes its time until it has to be this fast to get there when it is
        // expected: it circles on, and then speeds up steadily to its charge, about so fast. So those who are too early don't
        // get there too early.
        const float SetsOut = 1.6f;
        const float Charges = 1.9f;

        const float Slowest = 1f;
        const float Fastest = 2.4f;

        // The same in a fight, and how quickly it makes up for being behind there or ahead.
        const float SlowestInFight = 1f;
        const float FastestInFight = 2.6f;
        const float CatchesUp = 1.8f;

        public FlightRoute Route;
        public FlightTask Task;

        /// <summary>What speaks against it.</summary>
        public float Cost;

        /// <summary>How far it turns on the way to a battle, in radians.</summary>
        public float Turning;

        /// <summary>How many seconds it is too early for its turn in a battle, or too late if that is below zero.</summary>
        public float Early;

        /// <summary>By which share it hurries for its turn now, or dawdles if that is below zero.</summary>
        public float Hurries;

        /// <summary>When it is at the end of its route.</summary>
        public float Due;

        /// <summary>
        /// Whose turn it takes in a battle, or -1 if it goes between two others, when it is at the middle of its first charge
        /// there, and whether that is on the branch that leans to the left of the way out.
        /// </summary>
        public int Turn;
        public float Middle;
        public bool Mirrored;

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
                    if (!left && needed < SetsOut && Route.LeavesOrbit) return Route.Orbits(along) ? pace : MathF.Max(2f * needed - Charges, pace);
                    left = true;
                    return Math.Clamp(needed, Slowest, Fastest);
                case FlightTask.Joins:
                case FlightTask.Fights:
                    float time = clock - Middle;
                    BattleLoops loops = Route.Loops;
                    return Math.Clamp((1f + Hurries) * loops.SpeedAfter(time) + CatchesUp * (loops.Along(time) - Route.OnLoopsAt(along)), SlowestInFight, FastestInFight);
                case FlightTask.Home:
                    float goes = MathF.Max(0f, Route.Length + Stops - along);
                    return MathF.Min(Cruise, MathF.Sqrt(pace * pace + 2f * Slowing * goes));
                default:
                    return Route.EndsInOrbit ? pace : Cruise;
            }
        }
    }
}
