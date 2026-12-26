using System;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// Flies one Dart along a way it is given. It keeps its nose along the way: the main drive pushes it on, and the
    /// thrusters bend its way after the nose. It knows the bend it is in, so that it leans into it a moment early
    /// and doesn't drift out of it. Every push has a limit, so its place, its speed and the way it faces never
    /// jump, whatever it is told. Angles are in radians, the roll in degrees.
    /// </summary>
    public struct DartPilot
    {
        /// <summary>The strongest pushes, in units per second squared.</summary>
        public const float MainPush = 7f;
        public const float SidePush = 9f;
        public const float BrakePush = 4.5f;

        /// <summary>The quickest it turns, in radians per second, and how quickly it starts and stops turning.</summary>
        public const float TopTurn = 4.2f;
        public const float TurnPush = 24f;

        /// <summary>The fastest it flies to catch up, unless its way is faster still.</summary>
        public const float TopSpeed = 3.2f;

        public const float MostBank = 50f;

        // The bend it leans into all the way.
        const float FullBank = 2.9f;

        // The quickest it makes up for being off its place, and from how far off it does.
        const float CatchUp = 1f;
        const float Eagerness = 3.5f;

        // Further off its place than this it points its nose where it has to go, not along the way.
        const float NearPlace = 0.35f;

        const float LongestStep = 1f / 40f;

        public Vector2 Position;
        public Vector2 Velocity;
        public float Heading;

        /// <summary>How fast it turns.</summary>
        public float Turn;
        public float Roll;

        /// <summary>How hard the main drive pushes, from 0 to 1.</summary>
        public float Burn { get; private set; }

        float lift;
        float rolling;

        public readonly Vector2 Nose => new Vector2(MathF.Cos(Heading), MathF.Sin(Heading));

        /// <summary>What its drive and its thrusters do.</summary>
        public readonly DartThrust Thrust => Thrusting(Burn);

        /// <summary>The same, with the main drive showing as much as told.</summary>
        internal readonly DartThrust Thrusting(float main) => new DartThrust(lift, rolling, 0f, main);

        /// <summary>Flies on for a moment.</summary>
        /// <param name="place">Where it is to be at the end of it.</param>
        /// <param name="velocity">How it is to move there.</param>
        /// <param name="turn">How fast its way turns there, and how fast it will in a moment.</param>
        /// <param name="nudge">A push from outside its own way, as to keep clear of another Dart.</param>
        public void Follow(Vector2 place, Vector2 velocity, float turn, float soon, Vector2 nudge, float seconds)
        {
            if (!(seconds > 0f)) return;
            int steps = Math.Max(1, (int)MathF.Ceiling(seconds / LongestStep));
            float dt = seconds / steps;
            for (int i = 0; i < steps; i++) Step(place - velocity * (seconds - (i + 1) * dt), velocity, turn, soon, nudge, dt);
        }

        void Step(Vector2 place, Vector2 velocity, float turn, float soon, Vector2 nudge, float dt)
        {
            Vector2 off = place - velocity * dt - Position;
            float apart = off.Length();
            Vector2 wanted = velocity + (apart > 1e-4f ? off * MathF.Min(Eagerness, CatchUp / apart) : default);
            float most = MathF.Max(TopSpeed, velocity.Length());
            if (wanted.LengthSquared() > most * most) wanted *= most / wanted.Length();
            float near = Math.Clamp(2f - apart / NearPlace, 0f, 1f);
            Vector2 toward = Vector2.Lerp(wanted, velocity, near);
            float ahead = turn * near;
            float aside = 0f;
            if (toward.LengthSquared() > 1e-3f)
                aside = MathF.IEEERemainder(MathF.Atan2(toward.Y, toward.X) - Heading, 2f * MathF.PI);

            float left = MathF.Abs(aside);
            float back = MathF.CopySign(MathF.Min(7f * left, MathF.Sqrt(1.5f * TurnPush * left)), aside);
            float spin = Math.Clamp(ahead + back, -TopTurn, TopTurn);
            float before = Turn;
            Turn += Math.Clamp(spin - Turn, -TurnPush * dt, TurnPush * dt);
            Heading += 0.5f * (before + Turn) * dt;

            Vector2 nose = Nose;
            var side = new Vector2(-nose.Y, nose.X);
            // The push that bends its way as the flight's bends, and what it takes to get up to it.
            Vector2 change = 6f * (wanted - Velocity) + ahead * new Vector2(-velocity.Y, velocity.X);
            float forward = Math.Clamp(Vector2.Dot(change, nose), -BrakePush, MainPush);
            float across = Math.Clamp(Vector2.Dot(change, side), -SidePush, SidePush);

            // The drive takes a moment to come up and to die down. The thrusters answer at once.
            Burn += Math.Clamp(MathF.Max(0f, forward) / MainPush - Burn, -7f * dt, 9f * dt);
            Vector2 push = nose * (Burn * MainPush + MathF.Min(0f, forward)) + side * across + nudge;
            Position += Velocity * dt + push * (0.5f * dt * dt);
            Velocity += push * dt;

            float bank = MostBank * Math.Clamp((0.3f * Turn + 0.7f * soon) / FullBank, -1f, 1f);
            Roll += (bank - Roll) * (1f - MathF.Exp(-9f * dt));
            float ease = 1f - MathF.Exp(-14f * dt);
            rolling += (Math.Clamp((bank - Roll) / MostBank, -1f, 1f) - rolling) * ease;
            // A bend is flown on the lean of the hull. The thrusters show where it begins and ends.
            float trim = across - ahead * velocity.Length();
            lift += (MathF.Min(1f, (MathF.Abs(trim) + MathF.Max(0f, -forward)) / SidePush) - lift) * ease;
        }
    }
}
