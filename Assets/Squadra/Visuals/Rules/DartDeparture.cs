using System;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// How a Dart leaves its orbit for a place in a travelling formation. It glides on along the orbit, slower and
    /// slower, while it banks round to its course. Then its trip begins: the main drive takes over from the glide,
    /// and the Dart closes in on its place in the formation on the way, so nothing ever stops or turns back.
    /// Positions are offsets from the world it leaves.
    /// </summary>
    public readonly struct DartDeparture
    {
        const float MostBank = 42f;
        const float GlideOn = 1.35f; // how much longer than the longest turn the glide lasts

        readonly WorldOrbit orbit;
        readonly OrbitingDart from;
        readonly Vector2 slot;
        readonly Vector2 course;
        readonly Vector2 aside;     // from its place in the formation to where the glide ends
        readonly Vector2 glideEnd;
        readonly float run;
        readonly float glide;
        readonly float turn;
        readonly float closing;
        readonly float clear;
        readonly bool beyond;

        /// <summary>How far it was laid into the plane of its orbit.</summary>
        public float Laid => from.Laid;

        /// <summary>Seconds until it has turned and its trip begins. The less it has to turn, the sooner.</summary>
        public float LeavesAfter { get; }

        /// <param name="slot">Its place in the formation, were the formation centered on the world.</param>
        /// <param name="course">The way the fleet flies, of length 1.</param>
        /// <param name="run">How far the formation flies.</param>
        /// <param name="turning">Seconds a Dart that faces the other way takes to turn.</param>
        /// <param name="clear">How far from the world a hull no longer overlaps it.</param>
        public DartDeparture(in WorldOrbit orbit, in OrbitingDart from, Vector2 slot, Vector2 course, float run,
            float turning, float clear)
        {
            this.orbit = orbit;
            this.from = from;
            this.slot = slot;
            this.course = course;
            this.run = MathF.Max(run, 1e-3f);
            this.clear = clear;
            glide = MathF.Max(1e-3f, turning * GlideOn);
            aside = glideEnd = default;
            closing = turn = LeavesAfter = 0f;
            beyond = false;
            glideEnd = Orbiting(glide);
            aside = glideEnd - slot;
            // Close in early where there is room, and evenly on a short route, where a Dart
            // that starts ahead of its place would otherwise have to wait for it.
            closing = Math.Clamp(0.8f * this.run / MathF.Max(aside.Length(), 1e-3f), 1f, 2f);
            Vector2 way = course - aside * (closing / this.run);
            turn = MathF.IEEERemainder(MathF.Atan2(way.Y, way.X) - from.Heading, 2f * MathF.PI);
            LeavesAfter = turning * (0.35f + 0.65f * MathF.Abs(turn) / MathF.PI);
            beyond = from.Beyond;
            if (!from.Free) beyond = orbit.Behind(Gliding(LeavesAfter), from.Laid);
        }

        /// <summary>Where it is, <paramref name="flown"/> of the formation's way into its trip.</summary>
        public Vector2 Position(float time, float flown)
        {
            float left = Math.Clamp(flown / run, 0f, 1f);
            left = 1f - left * (closing + left * (3f - 2f * closing + left * (closing - 2f)));
            Vector2 position = slot + course * flown + aside * left;
            if (time >= glide) return position;
            return position + Orbiting(time) - glideEnd + from.Sway * (1f - Smooth(time / glide));
        }

        /// <summary>
        /// True while its world hides it: it set out from beyond the world and has not cleared its edge yet.
        /// </summary>
        public bool Behind(float time, Vector2 position)
        {
            if (position.LengthSquared() >= clear * clear) return false;
            return time >= LeavesAfter || from.Free ? beyond : orbit.Behind(Gliding(time), from.Laid);
        }

        /// <summary>How far it has turned from its orbit to its course, from 0 to 1.</summary>
        public float Turned(float time) => Smooth(time / LeavesAfter);

        /// <summary>The way it faces: along the orbit at first, along its own way into the formation after.</summary>
        public float Heading(float time, float flown)
        {
            if (time < LeavesAfter)
            {
                // The nose follows the glide until the turn has taken over.
                float turned = Turned(time);
                float along = from.Free ? 0f
                    : orbit.Heading(from.Angle + from.Speed * Glided(time), from.Laid) - orbit.Heading(from.Angle, from.Laid);
                return from.Heading + along * (1f - turned) + turn * turned;
            }

            float share = Math.Clamp(flown / run, 0f, 1f);
            float closes = closing + share * (6f - 4f * closing + share * 3f * (closing - 2f));
            Vector2 way = course - aside * (closes / run);
            return MathF.Atan2(way.Y, way.X);
        }

        /// <summary>Its roll in degrees: into the turn and level again.</summary>
        public float Roll(float time)
        {
            if (time >= LeavesAfter) return 0f;
            float turned = Turned(time);
            return from.Roll * (1f - turned) + Bank * 4f * turned * (1f - turned);
        }

        /// <summary>The positioning thrusters bank it, push it through the turn and level it.</summary>
        public DartThrust Thrust(float time)
        {
            if (time >= LeavesAfter) return default;
            float t = time / LeavesAfter;
            float share = Math.Clamp(MathF.Abs(turn), 0f, 1f);
            float turned = Turned(time);
            return new DartThrust(0.7f * share * 4f * turned * (1f - turned),
                0.6f * Bank / MostBank * MathF.Cos(2f * MathF.PI * t), 0f);
        }

        float Bank => MostBank * Math.Clamp(turn / (0.5f * MathF.PI), -1f, 1f);

        Vector2 Orbiting(float time) =>
            from.Free ? from.Position + from.Velocity * Glided(time) : orbit.Seen(Gliding(time), from.Laid);

        Vector2 Gliding(float time) => Polar(from.Angle + from.Speed * Glided(time), from.Radius);

        // Its speed fades out smoothly over the glide. This is for how long it would have flown at full speed.
        float Glided(float time)
        {
            float t = Math.Clamp(time / glide, 0f, 1f);
            return glide * (t - t * t * t * (1f - 0.5f * t));
        }

        static float Smooth(float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        static Vector2 Polar(float angle, float radius) => new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius;
    }
}
