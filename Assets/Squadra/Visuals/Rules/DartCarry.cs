using System;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// What a Dart keeps of its motion when it is given another one to follow: how far it is from where the new one
    /// has it, and how much faster it moves. Both fade away together, so the change shows as one smooth curve,
    /// with no jump and no stop, wherever the new motion leads meanwhile.
    /// </summary>
    public readonly struct DartCarry
    {
        readonly Vector2 offset;
        readonly Vector2 velocity;

        /// <summary>How long it takes until nothing of the old motion is left.</summary>
        public float Seconds { get; }

        /// <param name="offset">From where the new motion has it to where it is.</param>
        /// <param name="velocity">Its velocity less that of the new motion.</param>
        public DartCarry(Vector2 offset, Vector2 velocity, float seconds)
        {
            this.offset = offset;
            this.velocity = velocity;
            Seconds = MathF.Max(seconds, 1e-3f);
        }

        /// <summary>How long a change over a distance takes without speeding up first, from a speed to rest.</summary>
        public static float SecondsFor(float distance, float speed) => 1.5f * distance / speed;

        /// <summary>How far it still is from the new motion.</summary>
        public Vector2 Offset(float time)
        {
            if (time >= Seconds) return default;
            float t = MathF.Max(0f, time / Seconds);
            float left = (1f - t) * (1f - t);
            return offset * (left * (1f + 2f * t)) + velocity * (Seconds * t * left);
        }

        /// <summary>How much faster than the new motion it still is.</summary>
        public Vector2 Velocity(float time)
        {
            if (time >= Seconds) return default;
            float t = MathF.Max(0f, time / Seconds);
            return offset * (-6f * t * (1f - t) / Seconds) + velocity * ((1f - t) * (1f - 3f * t));
        }

        /// <summary>How far it has come over to the new motion, from 0 to 1.</summary>
        public float Share(float time)
        {
            if (time >= Seconds) return 1f;
            float t = MathF.Max(0f, time / Seconds);
            return t * t * (3f - 2f * t);
        }
    }
}
