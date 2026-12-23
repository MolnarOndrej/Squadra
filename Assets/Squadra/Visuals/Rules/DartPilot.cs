using System;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// A Dart that flies freely, as it does in a battle. It is told where to go and turns its nose there: the main
    /// drive pushes it along, and the thrusters bend its way after the nose, so that it skids a little through a
    /// hard turn. With its nose held on something else it moves on the thrusters alone. Every push has a limit,
    /// so its place, its speed and the way it faces never jump, whatever it is told. Angles are in radians, the
    /// roll in degrees.
    /// </summary>
    public struct DartPilot
    {
        /// <summary>The strongest pushes, in units per second squared.</summary>
        public const float MainPush = 7f;
        public const float SidePush = 8f;
        public const float BrakePush = 4.5f;

        /// <summary>The quickest it turns, in radians per second, and how quickly it starts and stops turning.</summary>
        public const float TopTurn = 4.8f;
        public const float TurnPush = 24f;

        public const float MostBank = 52f;

        // The share of its speed a Dart keeps while its nose points the other way from where it is to go.
        const float SpeedInTurn = 0.62f;

        // A turn of more than this goes on the way it began, even if the other way has become shorter.
        const float NoWayBack = 2.4f;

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
        public readonly DartThrust Thrust => new DartThrust(lift, rolling, 0f, Burn);

        /// <summary>Flies on for a moment.</summary>
        /// <param name="wanted">The velocity it is to have.</param>
        /// <param name="face">What to hold its nose on, or zero to fly nose first.</param>
        /// <param name="nudge">A push from outside its own way, as to keep clear of another Dart.</param>
        public void Fly(Vector2 wanted, Vector2 face, Vector2 nudge, float seconds)
        {
            int steps = Math.Max(1, (int)MathF.Ceiling(seconds / LongestStep));
            for (int i = 0; i < steps; i++) Step(wanted, face, nudge, seconds / steps);
        }

        void Step(Vector2 wanted, Vector2 face, Vector2 nudge, float dt)
        {
            bool aims = face != Vector2.Zero;
            Vector2 toward = aims ? face : wanted;
            float speed = wanted.Length();
            float off = 0f;
            if (toward.LengthSquared() > 1e-4f)
            {
                off = MathF.IEEERemainder(MathF.Atan2(toward.Y, toward.X) - Heading, 2f * MathF.PI);
                if (MathF.Abs(off) > NoWayBack && off * Turn < 0f) off -= MathF.CopySign(2f * MathF.PI, off);
            }

            float left = MathF.Abs(off);
            float turn = MathF.CopySign(MathF.Min(TopTurn, MathF.Min(9f * left, MathF.Sqrt(1.5f * TurnPush * left))), off);
            float before = Turn;
            Turn += Math.Clamp(turn - Turn, -TurnPush * dt, TurnPush * dt);
            Heading += 0.5f * (before + Turn) * dt;

            Vector2 nose = Nose;
            var side = new Vector2(-nose.Y, nose.X);
            Vector2 change = aims ? wanted - Velocity
                : nose * (speed * (SpeedInTurn + (1f - SpeedInTurn) * 0.5f * (1f + MathF.Cos(off)))) - Velocity;
            float forward = Math.Clamp(6f * Vector2.Dot(change, nose), -BrakePush, MainPush);
            float across = Math.Clamp(7f * Vector2.Dot(change, side), -SidePush, SidePush);

            // The drive takes a moment to come up and to die down. The thrusters answer at once.
            Burn += Math.Clamp(MathF.Max(0f, forward) / MainPush - Burn, -7f * dt, 9f * dt);
            Vector2 push = nose * (Burn * MainPush + MathF.Min(0f, forward)) + side * across + nudge;
            Position += Velocity * dt + push * (0.5f * dt * dt);
            Velocity += push * dt;

            float bank = MostBank * Math.Clamp(Turn / (0.75f * TopTurn), -1f, 1f);
            Roll += (bank - Roll) * (1f - MathF.Exp(-9f * dt));
            float ease = 1f - MathF.Exp(-14f * dt);
            rolling += (Math.Clamp((bank - Roll) / MostBank, -1f, 1f) - rolling) * ease;
            lift += (MathF.Min(1f, (MathF.Abs(across) + MathF.Max(0f, -forward)) / SidePush) - lift) * ease;
        }
    }
}
