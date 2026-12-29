using System;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// How a Dart that circles its world comes over into the lane it is to park in, from wherever it is beside it. It
    /// goes on round the world as its <see cref="OrbitPace"/> has it and bears off towards the lane at a slight angle, as
    /// an aircraft changes lanes, so the nose always points the way it flies and never swings round. The way it takes
    /// depends on how far it has come, not on how long it takes: where the orbit is seen from its end and a Dart barely
    /// moves over the map, it barely comes nearer either. Places are offsets from the world, on the map. Angles are in
    /// radians, the bank in degrees.
    /// </summary>
    public struct LaneEntry
    {
        // The steepest it bears off, as a slope on the map, and how near to its lane it begins to ease in: so far, or as
        // far as it flies in so long.
        const float Steepest = 0.4f;
        const float EasesWithin = 0.5f;
        const float EasesFor = 1f;

        // How firmly it goes for the slope it is to have, per second, and the hardest that changes.
        const float Steers = 5f;
        const float SteersAtMost = 6f;

        // How quickly it loses what it flies towards its lane or away from it beyond that slope at first, per second.
        const float Fades = 3f;

        // How firmly the nose goes after the way it flies, per second, and the hardest its turning changes. A Dart barely
        // moves over the map where the orbit is seen from its end, so that its way may swing round there in no time.
        const float Rights = 5f;
        const float RightsAtMost = 8f;

        const float MostBank = 32f;
        const float Banks = 4f;

        // The slowest over the map that a slope is reckoned from.
        const float Slowest = 0.05f;

        const float LongestStep = 1f / 40f;

        float slope;
        float bearing;     // how fast the slope grows
        float beyond;      // the speed towards the lane or away from it that the slope doesn't account for, on the map
        float way;

        public float Angle { get; private set; }
        public float Radius { get; private set; }

        /// <summary>How fast it circles the world, and how fast it gets further away from it, in the plane of the orbit.</summary>
        public float AngleSpeed { get; private set; }
        public float RadiusSpeed { get; private set; }

        public Vector2 Position { get; private set; }
        public Vector2 Velocity { get; private set; }
        public float Heading { get; private set; }
        public float Turn { get; private set; }
        public float Bank { get; private set; }

        /// <summary>It is in its lane and flies along it, level.</summary>
        public bool Done { get; private set; }

        /// <summary>From how a Dart flies over the map.</summary>
        public LaneEntry(in WorldOrbit orbit, Vector2 position, Vector2 velocity, float heading, float turn, float bank)
        {
            this = default;
            Position = position;
            Velocity = velocity;
            Heading = heading;
            Turn = turn;
            Bank = bank;
            Vector2 place = orbit.PlaceAt(position, 1f), moves = orbit.PlaceAt(velocity, 1f);
            Angle = MathF.Atan2(place.Y, place.X);
            Radius = MathF.Max(place.Length(), 1e-3f);
            AngleSpeed = (place.X * moves.Y - place.Y * moves.X) / (Radius * Radius);
            RadiusSpeed = Vector2.Dot(place, moves) / Radius;
            See(orbit, Angle, out Vector2 outward, out Vector2 round);
            float speed = MathF.Max(Slowest, Radius * MathF.Abs(AngleSpeed) * round.Length());
            slope = Math.Clamp(RadiusSpeed * outward.Length() / speed, -Steepest, Steepest);
            beyond = RadiusSpeed * outward.Length() - slope * speed;
            way = velocity.LengthSquared() > 1e-4f ? heading + Apart(heading, MathF.Atan2(velocity.Y, velocity.X)) : heading;
        }

        /// <summary>Flies on for a moment.</summary>
        /// <param name="angle">Where it is round the world at the end of it.</param>
        /// <param name="angleSpeed">How fast it circles there.</param>
        /// <param name="lane">How far from the world its lane is.</param>
        /// <param name="aside">How much further out it bears off than it would, to give way to another one. A slope on the map.</param>
        public void Fly(in WorldOrbit orbit, float angle, float angleSpeed, float lane, float aside, float seconds)
        {
            if (!(seconds > 0f)) return;
            int steps = Math.Max(1, (int)MathF.Ceiling(seconds / LongestStep));
            float dt = seconds / steps;
            AngleSpeed = angleSpeed;
            for (int i = steps - 1; i >= 0; i--) Step(orbit, angle - i * dt * angleSpeed, lane, aside, dt);
        }

        void Step(in WorldOrbit orbit, float angle, float lane, float aside, float dt)
        {
            Angle = angle;
            See(orbit, angle, out Vector2 outward, out Vector2 round);
            float rise = outward.Length();
            float speed = MathF.Max(Slowest, Radius * MathF.Abs(AngleSpeed) * round.Length());
            float left = (lane - Radius) * rise;
            float wanted = Math.Clamp(left / MathF.Max(EasesWithin, EasesFor * speed) + aside, -Steepest, Steepest);
            bearing += Math.Clamp(Steers * (Steers * (wanted - slope) - 2f * bearing), -SteersAtMost, SteersAtMost) * dt;
            slope += bearing * dt;
            beyond *= MathF.Exp(-Fades * dt);
            RadiusSpeed = (slope * speed + beyond) / rise;
            Radius += RadiusSpeed * dt;
            Position = Radius * outward;
            Velocity = Radius * AngleSpeed * round + RadiusSpeed * outward;

            float turned = Apart(way, MathF.Atan2(Velocity.Y, Velocity.X));
            way += turned;
            float off = way - Heading;
            Turn += Math.Clamp(Rights * (Rights * off + 2f * (turned / dt - Turn)), -RightsAtMost, RightsAtMost) * dt;
            Heading += Turn * dt;

            // It leans into the way over, and flies level round the world like the others there. Bearing off outwards is a
            // turn to the right for one that circles anticlockwise.
            float leans = -MathF.CopySign(MostBank, AngleSpeed) * Math.Clamp(bearing, -1f, 1f);
            Bank += (leans - Bank) * (1f - MathF.Exp(-Banks * dt));
            Done = MathF.Abs(left) < 0.01f && MathF.Abs(slope) < 0.03f && MathF.Abs(bearing) < 0.05f
                && MathF.Abs(off) < 0.02f && MathF.Abs(turned / dt - Turn) < 0.1f && MathF.Abs(Bank) < 0.5f;
        }

        // How a move away from the world and one round it are seen on the map.
        static void See(in WorldOrbit orbit, float angle, out Vector2 outward, out Vector2 round)
        {
            var place = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            outward = orbit.Seen(place, 1f);
            round = orbit.Seen(new Vector2(-place.Y, place.X), 1f);
        }

        static float Apart(float from, float to) => MathF.IEEERemainder(to - from, 2f * MathF.PI);
    }
}
