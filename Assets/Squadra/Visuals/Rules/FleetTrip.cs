using System;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// How one flight of a fleet comes along its course by the <see cref="FleetSchedule"/>: how far, how fast, with how much
    /// thrust, and which way up. It speeds up to the speed that takes it to its place in the formation in time, and keeps to
    /// it until it charges or brakes.
    /// </summary>
    public readonly struct FleetTrip
    {
        // The drive isn't quite out while it coasts.
        const float Glimmer = 0.08f;

        // How much of the drive shows for a push of 1. In battle the same drives run at 0.3 to 0.75.
        const float Shows = 0.95f;

        // A flight that turns over brakes no weaker than this, even if it was hardly too fast.
        const float LeastBrake = 0.45f;

        // It leaves its Darts this much of the range between the slowest and the fastest speed to close up with, at either end.
        const float Room = 0.1f;

        // If nobody takes it over it slows down in this share of the time that is left.
        const float Slows = 0.6f;

        static readonly Quaternion TailFirst = new Quaternion(0f, 1f, 0f, 0f);
        static readonly FlightTurn Over = new FlightTurn(Quaternion.Identity, TailFirst);
        static readonly FlightTurn Upright = new FlightTurn(TailFirst, Quaternion.Identity);

        readonly float leaves;
        readonly float from;
        readonly float pace;
        readonly float surge;
        readonly float changes;
        readonly float change;
        readonly float speed;
        readonly float hands;
        readonly float changed;     // how far it has come when its speed changes, and when it is taken over
        readonly float reaches;
        readonly float seconds;
        readonly float rest;        // how fast it is in the end if nobody takes it over
        readonly float flips;
        readonly float flipSeconds;
        readonly bool turnsOver;

        /// <summary>How fast it is while it coasts.</summary>
        public float Cruise { get; }

        /// <summary>How far behind its place in the formation it travels, because it was told to or would have had to hurry to
        /// get there. One that is less than nothing behind travels ahead of it, or it would have had to dawdle.</summary>
        public float Behind { get; }

        /// <param name="leaves">When it sets out.</param>
        /// <param name="from">How far along the course it is then.</param>
        /// <param name="pace">How fast it is then.</param>
        /// <param name="further">How far ahead of its place it is to travel.</param>
        public FleetTrip(FleetSchedule schedule, int flight, float leaves, float from, float pace, float further = 0f)
        {
            this.leaves = leaves;
            this.from = from;
            this.pace = pace;
            hands = schedule.HandsOver;
            changes = MathF.Max(leaves, schedule.Changes(flight));
            change = MathF.Max(1e-3f, MathF.Min(schedule.Change, hands - changes));
            surge = MathF.Max(1e-3f, MathF.Min(schedule.Surge, changes - leaves));
            speed = schedule.Speed;
            seconds = schedule.Seconds;
            turnsOver = schedule.TurnsOver;
            flips = schedule.FlipsAt(flight);
            flipSeconds = schedule.FlipSeconds;
            // The areas under both changes of speed, and what is flown at either speed, make up the distance.
            float fast = changes - leaves - 0.5f * surge + 0.5f * change;
            float after = hands - changes - 0.5f * change;
            float cruise = (schedule.Reaches + further - from - 0.5f * surge * pace - after * speed) / MathF.Max(1e-3f, fast);
            float room = Room * (schedule.Fastest - schedule.Slowest);
            Cruise = Math.Clamp(cruise, schedule.Slowest + room, MathF.Max(schedule.Slowest + room, schedule.Fastest - room));
            // One that doesn't set out from anywhere is in its place already, and that fast.
            if (schedule.Surge <= 0f) this.pace = Cruise = cruise;
            Behind = (cruise - Cruise) * fast - further;
            reaches = schedule.Reaches - Behind;
            Ramp(Cruise, speed, change, hands - changes, out float gone, out _, out _);
            changed = reaches - gone;
            float left = schedule.Distance - schedule.Reaches, level = MathF.Max(1e-3f, schedule.LevelSeconds);
            rest = MathF.Max(0f, (left / level - 0.5f * Slows * speed) / (1f - 0.5f * Slows));
        }

        /// <summary>How far it has come, how fast it is, and how hard it is pushed.</summary>
        public void At(float time, out float along, out float velocity, out float push)
        {
            time = MathF.Min(time, seconds);
            push = 0f;
            if (time < leaves)
            {
                velocity = pace;
                along = from - pace * (leaves - time);
            }
            else if (time < changes)
            {
                float into = time - leaves;
                Ramp(pace, Cruise, surge, into, out along, out velocity, out push);
                along += from;
            }
            else if (time < hands)
            {
                Ramp(Cruise, speed, change, time - changes, out along, out velocity, out push);
                along += changed;
            }
            else
            {
                Ramp(speed, rest, MathF.Max(1e-3f, Slows * (seconds - hands)), time - hands, out along, out velocity, out push);
                along += reaches;
            }
        }

        /// <summary>The same as a sample of a flight along the course, with its attitude and its engines.</summary>
        /// <param name="late">How much later than its flight a Dart sets out and lights its drive, in seconds.</param>
        /// <param name="turnsLate">How much later it turns over.</param>
        /// <param name="heatSeconds">How long an engine takes to cool.</param>
        public FlightSample Sample(float time, float late, float turnsLate, float heatSeconds)
        {
            At(time, out float along, out float velocity, out float push);
            Quaternion rotation = Quaternion.Identity;
            DartThrust thrust = default;
            var phase = FlightPhase.Coast;
            bool burns = Burns(time);
            if (time < leaves) phase = FlightPhase.Turn;
            else if (burns) phase = turnsOver && time >= changes ? FlightPhase.Brake : FlightPhase.Burn;
            double main = time < leaves + late ? 0f : Drive(time, late);
            if (turnsOver)
            {
                float into = time - flips - turnsLate, back = time - changes - change - turnsLate;
                if (into >= 0f && back < 0f) rotation = Over.Sample(into, flipSeconds, out thrust);
                else if (back >= 0f) rotation = Upright.Sample(back, flipSeconds, out thrust);
                if (into >= 0f && into < flipSeconds && !burns) phase = FlightPhase.Flip;
                else if (back >= 0f && back < flipSeconds) phase = FlightPhase.FaceForward;
                // The glimmer goes out while the hull turns.
                if (!burns && into >= 0f && back < flipSeconds) main = 0;
            }
            thrust = new DartThrust(thrust.Lift, thrust.Roll, thrust.Pitch, main);
            return new FlightSample(new FlightState(new Vector2(along, 0f), rotation, new Vector2(velocity, 0f)), phase,
                new Vector2(push, 0f), thrust, Heat(time, late, heatSeconds));
        }

        /// <summary>Whether everybody in the flight does the same by then, although some set out and turn over later than others:
        /// the last one's engine has cooled again, and nobody is turning over.</summary>
        /// <param name="late">How much later than its flight the last one set out, and how much later it turns over.</param>
        public bool Alike(float time, float late, float turnsLate, float heatSeconds)
        {
            if (time < (late > 0f ? leaves + late + surge + heatSeconds : leaves)) return false;
            if (!turnsOver || time < flips) return true;
            float back = changes + change;
            return time < back ? time >= flips + turnsLate + flipSeconds : time >= back + turnsLate + flipSeconds;
        }

        bool Burns(float time) => time >= leaves && time < leaves + surge
            || time >= changes && time < changes + change && (turnsOver || speed > Cruise);

        // How much of its main drive shows.
        float Drive(float time, float late)
        {
            if (time >= changes) return Burns(time) ? MathF.Max(Glimmer, Changing * Shape((time - changes) / change)) : Glimmer;
            float into = (time - leaves - late) / surge;
            return into < 1f ? MathF.Max(Glimmer, Strength(Cruise - pace, surge) * Shape(into)) : Glimmer;
        }

        // An engine is as hot as it burned, and cools from then on.
        float Heat(float time, float late, float heatSeconds)
        {
            float heat = Burned(time - leaves - late, surge, Strength(Cruise - pace, surge), heatSeconds);
            if (!turnsOver && speed <= Cruise) return heat;
            return MathF.Max(heat, Burned(time - changes, change, Changing, heatSeconds));
        }

        // How hard it charges or brakes.
        float Changing => MathF.Max(turnsOver ? LeastBrake : 0f, Strength(speed - Cruise, change));

        static float Burned(float time, float lasts, float strength, float heatSeconds)
        {
            if (time < 0f) return 0f;
            return time < 0.5f * lasts ? strength * Shape(time / lasts) : MathF.Max(0f, strength - (time - 0.5f * lasts) / heatSeconds);
        }

        static float Strength(float faster, float lasts) => MathF.Min(1f, Shows * MathF.Sqrt(MathF.Abs(faster) / lasts));

        // The push of a speed that changes smoothly, a little fuller.
        static float Shape(float t) => MathF.Sqrt(MathF.Max(0f, 4f * t * (1f - t)));

        // A speed that changes smoothly to another one and stays there.
        static void Ramp(float before, float after, float lasts, float time, out float along, out float velocity, out float push)
        {
            float t = MathF.Min(1f, time / lasts), more = after - before;
            velocity = before + more * t * t * (3f - 2f * t);
            push = 6f * more * t * (1f - t) / lasts;
            along = before * MathF.Min(time, lasts) + more * lasts * t * t * t * (1f - 0.5f * t) + after * MathF.Max(0f, time - lasts);
        }
    }
}
