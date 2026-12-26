using System;

namespace Squadra.Visuals
{
    /// <summary>
    /// One short push of the positioning thrusters and the push that catches it again, followed by a quiet
    /// interval: a sidestep in battle, or a Dart correcting itself in orbit. It starts and ends at rest.
    /// </summary>
    public readonly struct DartNudge
    {
        /// <summary>How far out it is, from 0 to 1 and back.</summary>
        public readonly float Amount;

        readonly float drive;
        readonly float rate;

        /// <param name="phase">Where in its cycle it is at time zero, in cycles.</param>
        /// <param name="share">The part of the cycle it moves in.</param>
        public DartNudge(float time, float frequency, float phase, float share)
        {
            float cycle = time * frequency + phase;
            cycle -= MathF.Floor(cycle);
            Amount = drive = rate = 0f;
            if (cycle >= share) return;
            // The acceleration of the cosine pulse reverses twice.
            drive = MathF.Cos(2f * MathF.PI * cycle / share);
            Amount = 0.5f - 0.5f * drive;
            rate = 2f * MathF.PI * frequency / share;
        }

        /// <summary>True in the quiet interval, when nothing pushes and nothing moves.</summary>
        public bool Rests => rate == 0f;

        /// <summary>The lift behind the move, from -1 to 1. It fades in, so that no jet starts at full force.</summary>
        public float Lift => drive * Math.Clamp(8f * Amount, 0f, 1f);

        /// <summary>
        /// The share of the wing pair's torque that rolls the hull along with the move by up to
        /// <paramref name="roll"/>, for a pair that turns it by <paramref name="rollAtFull"/> per second squared.
        /// </summary>
        public float Torque(float roll, float rollAtFull) => 0.5f * rate * rate * roll * drive / rollAtFull;
    }
}
