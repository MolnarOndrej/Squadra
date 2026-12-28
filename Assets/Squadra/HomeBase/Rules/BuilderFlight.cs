using System;
using System.Numerics;

namespace Squadra.HomeBase
{
    /// <summary>
    /// One flight of a builder drone, planned as it sets off: backward away from where it was, over in a curve and up to
    /// where it goes the way it will face it. It keeps off its place's light, and may swing aside for another drone or wait
    /// a moment for it; both begin and end as gently as the flight itself.
    /// </summary>
    public readonly struct BuilderFlight
    {
        // Closer, its place's light would burn it out white.
        const float LampBerth = 1.2f;

        readonly Vector3 leave;
        readonly Vector3 come;
        readonly Vector3 lamp;
        readonly Vector3 aside;
        readonly float hold;

        /// <param name="fromFront">Where it looks as it sets off, of length 1.</param>
        /// <param name="toFront">Where it looks as it arrives, of length 1.</param>
        /// <param name="lamp">Where its place's light hangs.</param>
        /// <param name="aside">How far it swings out of its way at the middle.</param>
        /// <param name="hold">Seconds it waits before it sets off.</param>
        public BuilderFlight(Vector3 from, Vector3 fromFront, Vector3 to, Vector3 toFront, Vector3 lamp, Vector3 aside, float hold)
        {
            From = from;
            To = to;
            this.lamp = lamp;
            this.aside = aside;
            this.hold = hold;
            float distance = Vector3.Distance(from, to);
            float bow = Math.Min(Math.Max(distance * 0.45f, 0.1f), 0.7f);
            leave = from - fromFront * bow;
            come = to - toFront * bow;
            float swing = 2f * aside.Length();
            Seconds = hold + GentleFlight.SecondsFor(MathF.Sqrt(distance * distance + swing * swing));
        }

        // It is there already.
        BuilderFlight(Vector3 at)
        {
            this = default;
            From = To = leave = come = at;
        }

        public Vector3 From { get; }

        public Vector3 To { get; }

        /// <summary>Until it arrives, with the wait.</summary>
        public float Seconds { get; }

        /// <summary>No flight at all: it stays where it is.</summary>
        public static BuilderFlight Still(Vector3 at) => new BuilderFlight(at);

        /// <summary>How much of its time under way has gone, from 0 to 1.</summary>
        public float ShareAt(float seconds) =>
            seconds >= Seconds ? 1f : Math.Max((seconds - hold) / (Seconds - hold), 0f);

        public Vector3 At(float seconds)
        {
            if (seconds >= Seconds) return To;
            if (seconds <= hold) return From;

            float gone = GentleFlight.At(ShareAt(seconds), out _);
            float left = 1f - gone;
            Vector3 at = left * left * left * From + 3f * left * left * gone * leave + 3f * left * gone * gone * come
                + gone * gone * gone * To + 16f * gone * gone * left * left * aside;
            Vector3 off = at - lamp;
            float near = Math.Max(off.Length(), 0.05f);
            if (near >= LampBerth) return at;

            float ends = Math.Min(Math.Min(gone, left) * 6f, 1f);
            return at + off * ((LampBerth / near - 1f) * ends * ends * (3f - 2f * ends));
        }
    }
}
