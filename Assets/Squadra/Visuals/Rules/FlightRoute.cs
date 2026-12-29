using System;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// The whole way of a flight at a world: it may stay in the orbit or on the loops it is on for a while, then takes
    /// a course of two bends, or two such courses one after the other, and ends in the orbit or on the loops of a battle, where it
    /// goes on for as long as it likes. Measured along the way; in an orbit, in the plane of the orbit.
    /// </summary>
    public struct FlightRoute
    {
        enum Track : byte { None, Orbit, Loops }

        // A bend begins and ends gradually: every point is the mean of the way around it, this far either way. The
        // places it takes the mean of lie no further apart than the points of a flight's trail, or a turn or a seat
        // that changes at one place would come through as a flight of stairs.
        const float Ease = 0.4f;
        const int Samples = 8;

        const float Narrowest = 0.75f;

        // How closely it looks for a place to change over, and how far outside the outline is far enough.
        const float Look = 0.1f;
        const float Well = 0.35f;

        Track before;
        Track after;
        WorldOrbit orbit;
        float ring;
        float way;
        float angle;
        BattleLoops oldLoops;
        BattleLoops loops;
        bool defends;
        float from;
        float stays;
        float entry;
        FlightCourse course;
        FlightCourse second;
        float turns;       // from here on it takes the second one
        float length;
        float shows;       // up to here it is still beyond the world, and from there on it is again
        float hides;

        /// <summary>How far it is to where it goes on for good.</summary>
        public readonly float Length => length;

        /// <summary>The loops it leads to, if it does.</summary>
        public readonly BattleLoops Loops => loops;

        public readonly bool EndsInOrbit => after == Track.Orbit;

        /// <summary>It sets out from the orbit.</summary>
        public readonly bool LeavesOrbit => before == Track.Orbit && after != Track.Orbit;

        /// <summary>The course has been flown, or never led away, and it circles the world.</summary>
        public readonly bool Orbits(float distance) => distance >= length ? after == Track.Orbit : distance < stays && before == Track.Orbit;

        /// <summary>Flies straight on from a place.</summary>
        public static FlightRoute Straight(Vector2 start, float heading) => new FlightRoute
        {
            course = new FlightCourse(start, heading),
            turns = float.PositiveInfinity,
            shows = float.NegativeInfinity,
            hides = float.PositiveInfinity
        };

        /// <summary>Circles the world from an angle in the plane of the orbit on.</summary>
        /// <param name="way">1 counter-clockwise, -1 clockwise.</param>
        public static FlightRoute Round(in WorldOrbit orbit, float ring, float way, float angle)
        {
            return new FlightRoute { after = Track.Orbit, before = Track.Orbit, orbit = orbit, ring = ring, way = way, angle = angle, entry = angle };
        }

        /// <summary>Flies on the loops of a battle from a distance along it on.</summary>
        public static FlightRoute On(in BattleLoops loops, bool defends, float from)
        {
            return new FlightRoute { after = Track.Loops, before = Track.Loops, loops = loops, oldLoops = loops, defends = defends, from = from, entry = from };
        }

        /// <summary>Stays on this route up to a distance, takes the course, and goes on along the loops of a battle.</summary>
        public readonly FlightRoute ToLoops(float distance, float leaves, in FlightCourse course, in BattleLoops loops, bool defends, float entry)
        {
            FlightRoute next = Leaving(distance, leaves, course);
            next.after = Track.Loops;
            next.loops = loops;
            next.defends = defends;
            next.entry = entry;
            return next;
        }

        /// <summary>The same way, with another course after the first one.</summary>
        public readonly FlightRoute Then(in FlightCourse next)
        {
            FlightRoute route = this;
            route.second = next;
            route.turns = length;
            route.length = length + next.Length;
            return route;
        }

        /// <summary>Stays on this route up to a distance, takes the course, and goes on round the world.</summary>
        public readonly FlightRoute ToOrbit(float distance, float leaves, in FlightCourse course, in WorldOrbit orbit, float ring, float way, float entry)
        {
            FlightRoute next = Leaving(distance, leaves, course);
            next.after = Track.Orbit;
            next.orbit = orbit;
            next.ring = ring;
            next.way = way;
            next.entry = entry;
            return next;
        }

        // Only a route that already goes on along its last track can be stayed on.
        readonly FlightRoute Leaving(float distance, float leaves, in FlightCourse course)
        {
            var next = new FlightRoute { course = course, stays = leaves, length = leaves + course.Length, defends = defends, turns = float.PositiveInfinity };
            next.shows = float.NegativeInfinity;
            next.hides = float.PositiveInfinity;
            if (leaves <= 0f) return next;
            next.orbit = orbit;
            next.ring = ring;
            next.way = way;
            next.before = distance >= length ? after : before;
            next.oldLoops = distance >= length ? loops : oldLoops;
            float along = distance >= length ? distance - length : distance;
            if (next.before == Track.Orbit) next.angle = (distance >= length ? entry : angle) + way * along / ring;
            else next.from = (distance >= length ? entry : from) + along;
            return next;
        }

        /// <summary>
        /// The same way, changing over between before the world and beyond it well outside the world's outline, so that
        /// all of a flight can do so there and not only the leader.
        /// </summary>
        /// <param name="clear">How far from the middle of the world nothing of a hull is over it any more.</param>
        public readonly FlightRoute Passing(float clear)
        {
            FlightRoute route = this;
            if (before == Track.Orbit && stays > 0f && Sharp(stays - Look).Beyond) route.shows = Outside(stays, Look, clear);
            if (after == Track.Orbit && length > stays && Sharp(length).Beyond) route.hides = Outside(length, -Look, clear);
            return route;
        }

        // The first place well outside the outline from one on, or else the one furthest outside before it is over the world.
        readonly float Outside(float at, float step, float clear)
        {
            float best = at, furthest = 0f;
            for (; at >= stays && at <= length; at += step)
            {
                float apart = Sharp(at).Position.Length();
                if (apart < clear && furthest > 0f) break;
                if (apart <= furthest) continue;
                furthest = apart;
                best = at;
                if (apart > clear + Well) break;
            }
            return best;
        }

        /// <summary>How far along its loops it is.</summary>
        public readonly float OnLoopsAt(float distance) => entry + distance - length;

        /// <summary>The angle in the plane of the orbit it is at.</summary>
        public readonly float AngleAt(float distance)
        {
            return distance >= length ? entry + way * (distance - length) / ring : angle + way * distance / ring;
        }

        /// <summary>A point of the way, with its bends eased.</summary>
        public readonly FlightPoint At(float distance)
        {
            float ease = Easing(distance);
            if (ease <= 0f) return Sharp(distance);
            FlightPoint middle = Sharp(distance);
            Vector2 position = (Samples + 1f) * middle.Position;
            Vector2 side = (Samples + 1f) * middle.Side;
            for (int i = 1; i <= Samples; i++)
            {
                float weight = Samples + 1f - i;
                FlightPoint back = Sharp(distance - ease * i / Samples);
                FlightPoint on = Sharp(distance + ease * i / Samples);
                position += weight * (back.Position + on.Position);
                side += weight * (back.Side + on.Side);
            }
            const float Whole = (Samples + 1f) * (Samples + 1f);
            middle.Position = position / Whole;
            middle.Side = side / Whole;
            return middle;
        }

        // How far either way it eases at a distance. An orbit is flown as it is. Easing pulls a bend a little inwards, so
        // it fades on the stretch of the orbit next to the course, as a flight would hop if it ended at once.
        readonly float Easing(float distance)
        {
            if (before == Track.Orbit && after == Track.Orbit && length <= stays) return 0f;
            float share = 1f;
            if (before == Track.Orbit) share = Smooth((distance - stays + 3f * Ease) / (2f * Ease));
            if (after == Track.Orbit) share = MathF.Min(share, Smooth((length + 3f * Ease - distance) / (2f * Ease)));
            return Ease * share;
        }

        static float Smooth(float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        /// <summary>A point of the way as it was planned, with bends that begin at once.</summary>
        public readonly FlightPoint Sharp(float distance)
        {
            if (after != Track.None && distance >= length)
                return after == Track.Orbit ? OnOrbit(entry + way * (distance - length) / ring) : OnLoops(loops, entry + distance - length);
            if (before != Track.None && distance < stays)
                return before == Track.Orbit ? OnOrbit(angle + way * distance / ring) : OnLoops(oldLoops, from + distance);
            Vector2 position;
            float direction;
            if (distance < turns) course.At(distance - stays, out position, out direction);
            else second.At(distance - turns, out position, out direction);
            return new FlightPoint
            {
                Position = position,
                Side = new Vector2(-MathF.Sin(direction), MathF.Cos(direction)),
                Beyond = distance < shows || distance >= hides
            };
        }

        readonly FlightPoint OnOrbit(float at)
        {
            var out1 = new Vector2(MathF.Cos(at), MathF.Sin(at));
            // Seats side by side don't close up as far as the orbit is seen at a slant, or the hulls would overlap.
            Vector2 side = orbit.Seen(-way * out1, 1f);
            float seen = side.Length();
            if (seen < Narrowest) side *= Narrowest / seen;
            return new FlightPoint { Position = orbit.Seen(ring * out1, 1f), Side = side, Beyond = orbit.Behind(out1, 1f) };
        }

        readonly FlightPoint OnLoops(in BattleLoops on, float at)
        {
            on.At(at, defends, out Vector2 position, out Vector2 ahead);
            return new FlightPoint { Position = position, Side = new Vector2(-ahead.Y, ahead.X) };
        }
    }
}
