using System;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>A straight visual shot. The battle determines losses independently of these contacts.</summary>
    public readonly struct DartBolt
    {
        public Vector2 Origin { get; }
        public Vector2 Velocity { get; }
        public float Lifetime { get; }
        const float FadeSeconds = 0.36f;

        public DartBolt(Vector2 origin, Vector2 velocity, float frontSeconds)
        {
            Origin = origin;
            Velocity = velocity;
            Lifetime = Math.Clamp(frontSeconds, 0.12f, 3f) + FadeSeconds;
        }

        DartBolt(Vector2 origin, Vector2 velocity, DartBolt before)
        {
            Origin = origin;
            Velocity = velocity;
            Lifetime = before.Lifetime;
        }

        public Vector2 At(float age) => Origin + Velocity * age;

        /// <summary>
        /// The same shot on a way that gets it to a point some seconds from now, from where it is at an age. So one that is to
        /// kill meets its target even if that one turns off a little meanwhile.
        /// </summary>
        public DartBolt To(Vector2 aim, float age, float left)
        {
            Vector2 at = At(age), velocity = (aim - at) / MathF.Max(1e-3f, left);
            return new DartBolt(at - velocity * age, velocity, this);
        }

        public float Brightness(float age)
        {
            float t = Math.Clamp((Lifetime - age) / FadeSeconds, 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        /// <summary>
        /// Fraction of a step to first contact, or infinity. Subtract the hull's travel from the
        /// bolt's, so fast shots and sidesteps cannot cross between samples undetected.
        /// </summary>
        public static float Contact(Vector2 start, Vector2 end, Vector2 previous, Vector2 current,
            float headingRadians, float length, float rollDegrees)
        {
            if (length <= 0f) return float.PositiveInfinity;
            Vector2 a = start - previous;
            Vector2 b = end - current;
            float radius = length * 0.6f;
            if ((a.X > radius && b.X > radius) || (a.X < -radius && b.X < -radius)
                || (a.Y > radius && b.Y > radius) || (a.Y < -radius && b.Y < -radius))
                return float.PositiveInfinity;

            var forward = new Vector2(MathF.Cos(headingRadians), MathF.Sin(headingRadians));
            var across = new Vector2(-forward.Y, forward.X);
            float width = length * Math.Max(0.08f, Math.Abs(MathF.Cos(rollDegrees * MathF.PI / 180f)));
            float x = Vector2.Dot(a, forward) / length;
            float y = Vector2.Dot(a, across) / width;
            float dx = Vector2.Dot(b - a, forward) / length;
            float dy = Vector2.Dot(b - a, across) / width;

            // Two tapered sections follow the nose and swept wings of design A in A_OUTLINE.
            float nose = Section(x, y, dx, dy, 0f, 0.5f, 0.12f, 0.01f);
            float wings = Section(x, y, dx, dy, -0.46f, 0f, 0.31f, 0.12f);
            return Math.Min(nose, wings);
        }

        static float Section(float x, float y, float dx, float dy, float rear, float front, float wide, float narrow)
        {
            float enter = 0f, leave = 1f;
            float slope = (narrow - wide) / (front - rear);
            float half = wide + slope * (x - rear);
            if (Clip(x - rear, dx, ref enter, ref leave)
                && Clip(front - x, -dx, ref enter, ref leave)
                && Clip(half - y, slope * dx - dy, ref enter, ref leave)
                && Clip(half + y, slope * dx + dy, ref enter, ref leave))
                return enter;
            return float.PositiveInfinity;
        }

        // Keep the part of the segment where distance to this edge is nonnegative.
        static bool Clip(float distance, float change, ref float enter, ref float leave)
        {
            if (change > 0) enter = Math.Max(enter, -distance / change);
            else if (change < 0) leave = Math.Min(leave, -distance / change);
            else return distance >= 0;
            return enter <= leave;
        }
    }
}
