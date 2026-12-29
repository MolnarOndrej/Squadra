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
        // The steepest it bears off, as a slope on the map, and the steepest it may still come from its world. Inwards no
        // steeper than ever, or it would dive at the globe. And how near to its lane it begins to ease in: so far, or as far
        // as it flies in so long.
        const float Steepest = 0.4f;
        const float Most = 1f;
        const float EasesWithin = 0.6f;
        const float EasesFor = 1.2f;

        // It takes a moment to steer level again, so it reckons with where it is going to be after so long.
        const float Foresees = 0.6f;

        // How firmly it goes for the slope it is to have, per second, and the hardest that changes.
        const float Steers = 3f;
        const float SteersAtMost = 1.5f;

        // Where its place hardly moves it still gets to its lane, as slowly as if it flew so fast.
        const float Slowest = 0.05f;

        // How quickly it stops drifting beside the way its nose points at first, per second, but always within this share of
        // its way from the world. However it comes, it may not fly through the globe or far out.
        const float Fades = 6f;
        const float Strays = 0.12f;

        // Nor does it steer nearer to its world than this share of where it began or of its lane, or as much further out than
        // either. The closer to that, the slower it gets there, by so much of what is left per second.
        const float Nearest = 0.8f;
        const float Furthest = 1.25f;
        const float Turns = 4f;

        // How firmly the nose keeps to the way it steers, per second, the most it turns for that alone, and the hardest
        // its turning changes.
        const float Rights = 3f;
        const float RightsBy = 0.6f;
        const float RightsPush = 8f;
        const float RightsAtMost = 1.8f;

        // Nor does it turn quicker than this, unless its orbit does.
        const float TurnsAtMost = 1.7f;

        // One that comes with its nose further off the way of its lane than any that comes along its orbit, in radians, takes a
        // firmer hand, and all of it so much further off. So does one that comes in a quick turn. As long as its nose is off by
        // more than so much, it turns quicker and its turning changes faster, by so much for every radian more. The latter also
        // goes for a nose that turns so much quicker or slower than its way does, or it would swing past it. But it never changes
        // faster than the last of these.
        const float Usual = 0.45f;
        const float Unusual = 0.15f;
        const float FarOff = 0.1f;
        const float RightsWide = 2f;
        const float RightsFarOff = 15f;
        const float Whirling = 0.4f;
        const float RightsWhirling = 10f;
        const float RightsHardest = 7.5f;

        // In a quick orbit it has to change faster than that, by this much for the square of the orbit's speed.
        const float RightsForOrbit = 4f;

        // The quickest its nose is to turn as it hurries round the ends of the orbit, where the map shows it bend sharpest,
        // and as it bears off inwards there besides.
        const float Calmly = 0.85f;
        const float CalmlyInwards = 1.25f;

        // How hard it slows down to that, or stops flying backwards: so hard, or by so much of what is too much, per second.
        const float Calms = 2f;
        const float CalmsAll = 4f;

        // The fastest it is to hurry over the map. But everywhere it may be faster than its place by this share.
        const float TopSpeed = 1.2f;
        const float Faster = 0.1f;

        // One whose nose has yet to come round, or that bears off too steeply, doesn't hurry but falls back by this share of its
        // place's speed. All of that goes for one that is so much further off than it may be.
        const float Lags = 0.4f;
        const float Settled = 0.25f;

        const float MostBank = 32f;
        const float Banks = 4f;

        // It banks for the bend it is going to be in after so many seconds.
        const float Leads = 0.15f;

        const float LongestStep = 1f / 40f;

        float slope;       // of the way it steers: how far off its lane's way it bears, outwards above zero
        float bearing;     // how fast that grows
        float drift;       // how much faster it gets further from its world than it steers
        float fades;       // how quickly that passes, per second
        float way;         // the heading of the way it steers
        float began;       // how far from its world it was at first
        float firmly;      // how much harder it steers for having come with its nose far off, from 0 to 1
        float strays;      // how much further out than either it may get, as a share
        float side;        // the way round the world its lane goes: 1 anticlockwise, -1 clockwise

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
        /// <param name="circles">
        /// Which way round the world its lane goes, by the sign. How it moves doesn't tell: one that barely does so may drift the
        /// other way for a moment.
        /// </param>
        public LaneEntry(in WorldOrbit orbit, Vector2 position, Vector2 velocity, float heading, float turn, float bank, float circles)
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

            // It steers the way its nose points, however it drifts at first: at the ends of the orbit, where it barely moves
            // over the map, a nose that came round to its drift would swing about.
            See(orbit, Angle, out Vector2 outward, out Vector2 round);
            side = MathF.CopySign(1f, circles);
            Vector2 along = side * Vector2.Normalize(round), out1 = Vector2.Normalize(outward);
            var nose = new Vector2(MathF.Cos(heading), MathF.Sin(heading));
            float square = Cross(along, out1), ahead = Cross(nose, out1) / square, off = Cross(along, nose) / square;
            firmly = Math.Clamp((MathF.Abs(Apart(MathF.Atan2(along.Y, along.X), heading)) - Usual) / Unusual, 0f, 1f);
            // One whose nose points across the orbit or back comes round to its lane's way on the side it is on already.
            slope = ahead > 0.1f ? Math.Clamp(off / ahead, -Steepest, Most) : off > 0f ? Most : -Steepest;
            float speed = Along(round), rise = outward.Length();
            began = Radius;
            // One that drifts back has yet to get under way, so it doesn't go out first.
            strays = side * AngleSpeed < 0f ? 1f : Furthest;
            slope = Inside(slope, Radius, speed, rise);
            drift = RadiusSpeed - slope * speed / rise;
            fades = MathF.Max(Fades, MathF.Abs(drift) / (Strays * Radius));
            way = heading + Apart(heading, Steered(orbit, Angle));

            // And it goes on turning as it does.
            const float Moment = 0.01f;
            float turns = Apart(way, Steered(orbit, Angle + Moment * AngleSpeed)) / Moment;
            // One that turns quicker than its way does, or the other way, would swing past it. One that turns slower only lags.
            float whirls = MathF.Abs(turn - Math.Clamp(turn, MathF.Min(0f, turns), MathF.Max(0f, turns)));
            firmly = MathF.Max(firmly, Math.Clamp((whirls - Whirling) / Whirling, 0f, 1f));
            Vector2 steered = along + slope * out1;
            bearing = Math.Clamp((turn - turns) * steered.LengthSquared() / square, slope <= -Steepest ? 0f : -1f, slope >= Most ? 0f : 1f);
        }

        /// <summary>
        /// Keeps a Dart that hurries to its place from racing round the ends of the orbit, where the map shows a sharp bend and
        /// its nose would whip round, and from flying backwards.
        /// </summary>
        /// <param name="orbitSpeed">How fast its place circles the world, and by the sign which way round.</param>
        public readonly void Calm(in WorldOrbit orbit, ref OrbitPace pace, float orbitSpeed, float seconds)
        {
            See(orbit, Angle, out Vector2 outward, out Vector2 round);
            orbitSpeed = MathF.Abs(orbitSpeed);
            float most = MathF.Max(Faster * orbitSpeed, MathF.Min(Calmly / Bends(outward, round), TopSpeed / (Radius * round.Length())) - orbitSpeed);
            // It comes round to its way first, and hurries then.
            float astray = MathF.Max(MathF.Abs(Apart(Heading, way)) - FarOff, MathF.Abs(slope) - Steepest);
            most += (-Lags * orbitSpeed - most) * Math.Clamp(astray / Settled, 0f, 1f);
            float over = pace.Speed - Math.Clamp(pace.Speed, -orbitSpeed, most);
            float less = MathF.Min(MathF.Abs(over), MathF.Max(Calms, CalmsAll * MathF.Abs(over)) * seconds);
            pace.Speed -= MathF.CopySign(less, over);
        }

        /// <summary>Flies on for a moment.</summary>
        /// <param name="angle">Where it is round the world at the end of it.</param>
        /// <param name="angleSpeed">How fast it circles there.</param>
        /// <param name="orbitSpeed">How fast its place does, and by the sign which way round.</param>
        /// <param name="lane">How far from the world its lane is.</param>
        /// <param name="aside">How much further out it bears off than it would, to give way to another one. A slope on the map.</param>
        public void Fly(in WorldOrbit orbit, float angle, float angleSpeed, float orbitSpeed, float lane, float aside, float seconds)
        {
            if (!(seconds > 0f)) return;
            int steps = Math.Max(1, (int)MathF.Ceiling(seconds / LongestStep));
            float dt = seconds / steps;
            AngleSpeed = angleSpeed;
            side = MathF.CopySign(1f, orbitSpeed);
            float push = MathF.Max(RightsAtMost, RightsForOrbit * orbitSpeed * orbitSpeed);
            for (int i = steps - 1; i >= 0; i--) Step(orbit, angle - i * dt * angleSpeed, lane, aside, push, dt);
        }

        void Step(in WorldOrbit orbit, float angle, float lane, float aside, float push, float dt)
        {
            Angle = angle;
            See(orbit, angle, out Vector2 outward, out Vector2 round);
            float rise = outward.Length();
            float speed = Along(round);
            float left = (lane - Radius) * rise;
            float soon = left - Foresees * slope * speed - drift * rise / fades;
            float wanted = Math.Clamp(soon / MathF.Max(EasesWithin, EasesFor * speed) + aside, -Steepest, Steepest);
            // The steeper it bears off, the less a change of the slope turns it.
            float hardest = SteersAtMost * (1f + slope * slope);
            float steers = Math.Clamp(Steers * (Steers * (wanted - slope) - 2f * bearing), -hardest, hardest);
            bearing += steers * dt;
            float inwards = -MathF.Max(0f, CalmlyInwards - MathF.Abs(AngleSpeed) * Bends(outward, round));
            if (bearing < inwards) bearing = MathF.Min(inwards, bearing + 2f * hardest * dt);
            float free = slope + bearing * dt, inside = Inside(free, lane, speed, rise);
            if (inside != free) bearing = Math.Clamp((inside - slope) / dt, -hardest, hardest);
            slope = inside;
            drift *= MathF.Exp(-fades * dt);
            RadiusSpeed = slope * speed / rise + drift;
            Radius += RadiusSpeed * dt;
            Position = Radius * outward;
            Velocity = Radius * AngleSpeed * round + RadiusSpeed * outward;

            float turned = Apart(way, Steered(orbit, angle));
            way += turned;
            float off = Apart(Heading, way);
            float wide = MathF.Max(0f, MathF.Abs(off) - FarOff);
            float comes = MathF.CopySign(MathF.Min(RightsBy + firmly * RightsWide * wide, Rights * MathF.Abs(off)), off);
            float whirls = MathF.Max(0f, MathF.Abs(Turn - turned / dt) - Whirling);
            push = MathF.Max(push, MathF.Min(RightsHardest, RightsAtMost + firmly * (RightsFarOff * wide + RightsWhirling * whirls)));
            float most = MathF.Max(TurnsAtMost, 2f * MathF.Abs(AngleSpeed) * Bends(outward, round));
            Turn += Math.Clamp(RightsPush * (Math.Clamp(turned / dt + comes, -most, most) - Turn), -push, push) * dt;
            Heading += Turn * dt;

            // It leans into the way over, a moment ahead of it, and flies level round the world like the others there. Bearing off outwards is a
            // turn to the right for one that circles anticlockwise.
            float leans = -side * MostBank * Math.Clamp(bearing + Leads * steers, -1f, 1f);
            Bank += (leans - Bank) * (1f - MathF.Exp(-Banks * dt));
            Done = MathF.Abs(left) < 0.01f && MathF.Abs(slope) < 0.03f && MathF.Abs(bearing) < 0.05f
                && MathF.Abs(off) < 0.02f && MathF.Abs(turned / dt - Turn) < 0.055f * push && MathF.Abs(Bank) < 0.5f;
        }

        // How fast it flies the way its lane goes, on the map.
        readonly float Along(Vector2 round) => MathF.Max(Slowest, Radius * side * AngleSpeed * round.Length());

        // A slope at which it stays between the nearest and the furthest it may get.
        readonly float Inside(float slope, float lane, float speed, float rise)
        {
            float per = Turns * rise / speed;
            return Math.Clamp(slope, MathF.Min(0f, Nearest * MathF.Min(began, lane) - Radius) * per,
                MathF.Max(0f, strays * MathF.Max(began, lane) - Radius) * per);
        }

        // The heading of the way it steers at an angle round the world.
        readonly float Steered(in WorldOrbit orbit, float angle)
        {
            See(orbit, angle, out Vector2 outward, out Vector2 round);
            Vector2 steered = side * Vector2.Normalize(round) + slope * Vector2.Normalize(outward);
            return MathF.Atan2(steered.Y, steered.X);
        }

        // How a move away from the world and one round it are seen on the map.
        static void See(in WorldOrbit orbit, float angle, out Vector2 outward, out Vector2 round)
        {
            var place = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            outward = orbit.Seen(place, 1f);
            round = orbit.Seen(new Vector2(-place.Y, place.X), 1f);
        }

        // How fast the way round the world turns on the map, for how fast one circles.
        static float Bends(Vector2 outward, Vector2 round) => MathF.Abs(Cross(outward, round)) / round.LengthSquared();

        static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;
        static float Apart(float from, float to) => MathF.IEEERemainder(to - from, 2f * MathF.PI);
    }
}
