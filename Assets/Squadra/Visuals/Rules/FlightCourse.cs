using System;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// The way from one place and heading to another with a single bend at either end and a straight line between
    /// them: the simplest thing a flight can do to get somewhere, and the easiest to read. Angles are in radians,
    /// curvatures count to the left.
    /// </summary>
    public readonly struct FlightCourse
    {
        const float Circle = 2f * MathF.PI;

        readonly Vector2 start;
        readonly float heading;
        readonly float firstBend;
        readonly float lastBend;
        readonly float first;
        readonly float straight;
        readonly float last;

        FlightCourse(Vector2 start, float heading, float firstBend, float first, float straight, float lastBend, float last)
        {
            this.start = start;
            this.heading = heading;
            this.firstBend = firstBend;
            this.first = first;
            this.straight = straight;
            this.lastBend = lastBend;
            this.last = last;
        }

        /// <summary>Straight on from a place.</summary>
        public FlightCourse(Vector2 start, float heading) : this(start, heading, 0f, 0f, 0f, 0f, 0f) { }

        public float Length => first + straight + last;

        /// <summary>How far it turns in all, whichever way.</summary>
        public float Turning => MathF.Abs(firstBend) * first + MathF.Abs(lastBend) * last;

        /// <summary>Plans one with given senses of its two bends. False if they leave no way between them.</summary>
        public static bool TryPlan(Vector2 from, float heading, Vector2 to, float arriving, float radius,
            bool firstLeft, bool lastLeft, out FlightCourse course)
        {
            float a = firstLeft ? 1f : -1f;
            float b = lastLeft ? 1f : -1f;
            Vector2 between = to + b * radius * Left(arriving) - from - a * radius * Left(heading);
            float apart = between.Length();
            float way = MathF.Atan2(between.Y, between.X);
            float straight = apart;
            if (firstLeft != lastLeft)
            {
                if (apart < 2f * radius)
                {
                    course = default;
                    return false;
                }
                straight = MathF.Sqrt(apart * apart - 4f * radius * radius);
                way += a * MathF.Asin(2f * radius / apart);
            }
            course = new FlightCourse(from, heading, a / radius, radius * Round(a * (way - heading)), straight,
                b / radius, radius * Round(b * (arriving - way)));
            return true;
        }

        /// <summary>Where it leads. Before its start and past its end it goes straight on.</summary>
        public void At(float distance, out Vector2 position, out float direction)
        {
            position = start;
            direction = heading;
            if (distance < 0f)
            {
                position += distance * Ahead(heading);
                return;
            }
            Go(ref position, ref direction, firstBend, MathF.Min(distance, first));
            distance -= first;
            if (distance <= 0f) return;
            Go(ref position, ref direction, 0f, MathF.Min(distance, straight));
            distance -= straight;
            if (distance <= 0f) return;
            Go(ref position, ref direction, lastBend, MathF.Min(distance, last));
            distance -= last;
            if (distance > 0f) position += distance * Ahead(direction);
        }

        static void Go(ref Vector2 position, ref float direction, float bend, float distance)
        {
            // The chord of a bend lies half way between the headings at its ends.
            float half = 0.5f * bend * distance;
            float chord = MathF.Abs(half) < 1e-4f ? distance : distance * MathF.Sin(half) / half;
            position += chord * Ahead(direction + half);
            direction += 2f * half;
        }

        // Rounding errors must not send it once round.
        static float Round(float angle)
        {
            angle -= Circle * MathF.Floor(angle / Circle);
            return angle > Circle - 1e-3f ? 0f : angle;
        }

        static Vector2 Ahead(float direction) => new Vector2(MathF.Cos(direction), MathF.Sin(direction));

        static Vector2 Left(float direction) => new Vector2(-MathF.Sin(direction), MathF.Cos(direction));
    }
}
