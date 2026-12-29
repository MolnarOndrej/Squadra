using System;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// What something in flight keeps of its motion when it is given another one to follow, as <see cref="DartCarry"/>,
    /// but with the bend it is in as well: how far it is from where the new motion has it, how much faster it moves, and
    /// how much harder its way bends. All three fade away together, so that not even the push that is felt jumps at the
    /// change or at the end of it.
    /// </summary>
    public readonly struct DartBlend
    {
        readonly Vector2 offset;
        readonly Vector2 velocity;
        readonly Vector2 acceleration;

        /// <summary>How long it takes until nothing of the old motion is left.</summary>
        public float Seconds { get; }

        /// <param name="offset">From where the new motion has it to where it is.</param>
        /// <param name="velocity">Its velocity less that of the new motion.</param>
        /// <param name="acceleration">Its acceleration less that of the new motion.</param>
        public DartBlend(Vector2 offset, Vector2 velocity, Vector2 acceleration, float seconds)
        {
            this.offset = offset;
            this.velocity = velocity;
            this.acceleration = acceleration;
            Seconds = MathF.Max(seconds, 1e-3f);
        }

        /// <summary>How far it still is from the new motion.</summary>
        public Vector2 Offset(float time)
        {
            if (time >= Seconds) return default;
            float t = MathF.Max(0f, time / Seconds);
            float left = (1f - t) * (1f - t) * (1f - t);
            return left * (offset * (1f + t * (3f + 6f * t)) + velocity * (Seconds * t * (1f + 3f * t))
                + acceleration * (0.5f * Seconds * Seconds * t * t));
        }

        /// <summary>How much faster than the new motion it still is.</summary>
        public Vector2 Velocity(float time)
        {
            if (time >= Seconds) return default;
            float t = MathF.Max(0f, time / Seconds);
            float left = (1f - t) * (1f - t);
            return left * (offset * (-30f * t * t / Seconds) + velocity * (1f + t * (2f - 15f * t))
                + acceleration * (Seconds * t * (1f - 2.5f * t)));
        }

        /// <summary>How much harder than the new motion it is still pushed.</summary>
        public Vector2 Acceleration(float time)
        {
            if (time >= Seconds) return default;
            float t = MathF.Max(0f, time / Seconds);
            float left = 1f - t;
            return left * (offset * (-60f * t * (1f - 2f * t) / (Seconds * Seconds)) + velocity * (-12f * t * (3f - 5f * t) / Seconds)
                + acceleration * (1f + t * (-8f + 10f * t)));
        }
    }
}
