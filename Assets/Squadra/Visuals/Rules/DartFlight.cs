using System;
using System.Collections.Generic;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// A few Darts that fly together. Only the flight has a course: an invisible leader flies it and leaves a trail,
    /// and every Dart keeps its seat some way back along that trail and beside it, so that all of them bend where the
    /// leader did. Places are seen from the middle of the world it is at.
    /// </summary>
    public sealed class DartFlight
    {
        // The trail is laid point by point, far enough ahead of the leader to tell where everybody is going to be in a
        // moment. A seat may be only a little ahead of the leader.
        const float Step = 0.05f;
        const int Kept = 128;
        const int Ahead = 20;
        const int InFront = 2;
        const float Longest = (Kept - Ahead - 3) * Step;

        // The hardest a flight speeds up and slows down.
        const float SpeedingUp = 4f;
        const float SlowingDown = 3f;

        // How firmly it goes for the speed it is to have, per second, and how quickly its push to get there builds up.
        const float Hurry = 6f;
        const float PushEases = 25f;

        // One that closes up faster than this is not to take a place in the orbit yet.
        const float Hurries = 0.4f;

        // It moves aside this far before it comes into the orbit. On its way there the other side may be the outer one.
        const float Before = 0.6f;

        // It joins those who circle here where the world hides all of it, this far inside its outline.
        const float Hidden = 0.85f;

        // What is left of the way before fades over no less than this, so that a flight never bends hard to change over.
        const float ShortestFade = 0.9f;

        // How far either way it looks to tell how a way leads and bends.
        const float Reach = 2f * Step;

        // How far ahead a Dart looks to begin its bank before the bend.
        const float Lead = 0.16f;

        readonly FlightPoint[] trail = new FlightPoint[Kept];
        readonly List<FlownDart> darts = new List<FlownDart>(FlightSeats.Most + 2);
        FlightPlan plan;
        DartBlend shift;
        float begun;       // how far it had flown when it took its route
        float push;        // how hard it speeds up
        int laid;
        bool mirrored;

        public IReadOnlyList<FlownDart> Darts => darts;

        /// <summary>The same for the rules, which go through them all the time: this way it allocates nothing.</summary>
        internal List<FlownDart> Members => darts;

        public int Count => darts.Count;

        /// <summary>How far the leader has flown.</summary>
        public float Flown { get; private set; }

        /// <summary>How fast it flies along its way. Seen at a slant, as on an orbit, that is less on the map.</summary>
        public float Speed { get; private set; }

        /// <summary>How sharply the leader's way bends, to the left.</summary>
        public float Bend { get; private set; }

        /// <summary>How far beside the orbit it keeps, to the left, until it can join those who circle here.</summary>
        public float Outside { get; internal set; }

        /// <summary>The one it is about to become part of, as few as there are left of it. Null for all others.</summary>
        public DartFlight Joins { get; internal set; }

        /// <summary>True while it circles its world, before it sets out or once it is back.</summary>
        public bool Circles => plan.Route.Orbits(Along) && !Left;

        /// <summary>True once all of it is back in the orbit, and has slowed down to its pace.</summary>
        internal bool Back { get; private set; }

        /// <summary>How hard the main drives burn to keep it going: on the straights of a battle, less in its bends.</summary>
        internal float Drive
        {
            get
            {
                if (plan.Task == FlightTask.Home) return 0.3f * Math.Clamp(Speed - 0.6f, 0f, 1f);
                if (plan.Task == FlightTask.Orbit || Circles) return 0f;
                return 0.75f - 0.45f * Math.Clamp(MathF.Abs(Bend), 0f, 1f);
            }
        }

        /// <summary>For how long it has flown.</summary>
        public float Clock { get; private set; }

        /// <summary>How far it has come on its route.</summary>
        public float Along => Flown - begun;

        /// <summary>What it is up to.</summary>
        public FlightTask Task => plan.Task;

        internal ref FlightPlan Plan => ref plan;

        public Vector2 Position { get; private set; }
        public float Heading { get; private set; }

        /// <summary>Whether it fights for the world it is at, or comes to take it.</summary>
        public bool Defends { get; internal set; }

        /// <summary>The side of its fleet it came in on: 1 left, -1 right, 0 not with one.</summary>
        public int Flank { get; internal set; }

        internal bool Left;          // it has set out from its orbit
        internal bool Lands;
        internal float Arrives;      // when it is really here
        internal int Row;            // how many have come in ahead of it, one behind the other
        internal int Behind;         // and how many come in behind it
        internal float Asks;         // when it may look for a way again
        internal float Alone;        // since when it has had no enemy on its own
        internal float Line;         // how far to its left it keeps in the loops of a battle
        internal bool Done;          // it has left the battle early

        // Starts on a route as if it had always been on it.
        internal void Begin(in FlightRoute taken, float speed, bool mirror)
        {
            darts.Clear();
            Left = Lands = Back = Done = false;
            Row = Behind = Flank = 0;
            Arrives = Asks = Alone = Outside = 0f;
            Joins = null;
            plan = new FlightPlan { Route = taken, Cruise = speed };
            shift = default;
            Flown = begun = push = 0f;
            Clock = 0f;
            mirrored = mirror;
            for (int i = Ahead - Kept + 1; i <= Ahead; i++) trail[Index(i)] = plan.Route.At(i * Step);
            laid = Ahead;
            Look();
            Speed = speed;
        }

        // Sets how fast it goes round its world.
        internal void Set(float pace) => Speed = pace;

        // Turns onto another route from where it is. What is left between the two fades out over a distance.
        internal void Take(in FlightPlan next, float fades, float clear)
        {
            Bending(At(Flown - Reach).Position, At(Flown).Position, At(Flown + Reach).Position, out Vector2 going, out Vector2 bending);
            Vector2 start = next.Route.At(0f).Position;
            Bending(next.Route.At(-Reach).Position, start, next.Route.At(Reach).Position, out Vector2 goes, out Vector2 bends);
            plan = next;
            plan.Route = next.Route.Passing(clear);
            Joins = null;
            begun = Flown;
            Left = Back = false;
            shift = new DartBlend(At(Flown).Position - start, going - goes, bending - bends, MathF.Max(fades, ShortestFade));
            laid = (int)MathF.Floor(Flown / Step);
            Lay();
        }

        // The way a line leads, per unit, and how it bends, from three points of it.
        static void Bending(Vector2 before, Vector2 at, Vector2 after, out Vector2 way, out Vector2 bend)
        {
            way = (after - before) / (2f * Reach);
            bend = (after - 2f * at + before) / (Reach * Reach);
        }

        // Takes in a Dart where it is and however it flies. It is given the last seat.
        internal void Join(FlownDart dart)
        {
            dart.Flight?.Leave(dart);
            Find(dart.Pilot.Position, out float back, out float aside);
            dart.Flight = this;
            dart.Seat = darts.Count;
            dart.Back = back;
            dart.Aside = aside;
            Slot(back, aside, 0f, 0f, out _, out Vector2 velocity, out _, out _, out _);
            float speed = velocity.Length();
            Vector2 way = speed > 1e-3f ? velocity / speed : dart.Pilot.Nose;
            float forward = Vector2.Dot(dart.Pilot.Velocity, way);
            dart.BackSpeed = Math.Clamp(speed - forward, -1.5f, 1.5f);
            dart.AsideSpeed = Math.Clamp(way.X * dart.Pilot.Velocity.Y - way.Y * dart.Pilot.Velocity.X, -1.5f, 1.5f);
            darts.Add(dart);
        }

        // Where on its way a place is: how far behind the leader, and how far to the left.
        internal void Find(Vector2 at, out float back, out float aside)
        {
            float least = float.PositiveInfinity;
            back = 0f;
            int from = laid - Ahead + InFront;
            for (int i = from; i > laid - Kept + 3; i--)
            {
                // Where the trail comes past twice, the later time counts.
                float apart = Vector2.DistanceSquared(trail[Index(i)].Position, at) + 0.02f * (from - i) * Step;
                if (apart >= least) continue;
                least = apart;
                back = Flown - i * Step;
            }
            Locate(at, ref back, out aside);
        }

        // The rest close up when one is gone.
        internal void Leave(FlownDart dart)
        {
            int seat = darts.IndexOf(dart);
            if (seat < 0) return;
            darts.RemoveAt(seat);
            for (int i = seat; i < darts.Count; i++) darts[i].Seat = i;
            dart.Clear();
        }

        // Seats those in front in front.
        internal void Seat()
        {
            for (int i = 1; i < darts.Count; i++)
            {
                FlownDart dart = darts[i];
                int j = i;
                for (; j > 0 && darts[j - 1].Back > dart.Back; j--) darts[j] = darts[j - 1];
                darts[j] = dart;
            }
            // Of two side by side, each keeps to its own side.
            if (darts.Count > 2 && (darts[1].Aside < darts[2].Aside) != mirrored) (darts[1], darts[2]) = (darts[2], darts[1]);
            for (int i = 0; i < darts.Count; i++) darts[i].Seat = i;
        }

        // How far behind the leader the last one is.
        float Rear()
        {
            float rear = 0f;
            foreach (FlownDart dart in darts) rear = MathF.Max(rear, dart.Back);
            return rear;
        }

        // Flies on, as fast as its plan has it where it can.
        internal void Fly(in FlightSpace space, float now, float seconds)
        {
            Clock += seconds;
            float wanted = plan.Speed(Along, now, space.Pace, ref Left);
            if (plan.Task == FlightTask.Joins && Along >= plan.Route.Length) plan.Task = FlightTask.Fights;
            float wants = Math.Clamp(Hurry * (wanted - Speed), -SlowingDown, SpeedingUp);
            push += Math.Clamp(wants - push, -PushEases * seconds, PushEases * seconds);
            Speed += push * seconds;
            Flown += Speed * seconds;
            Lay();
            Look();
            bool slow = plan.Task == FlightTask.Home && Speed < 1.15f * space.Pace + 0.05f;
            bool astray = false, hidden = true;
            foreach (FlownDart dart in darts)
            {
                dart.Fly(this, space.Clear, seconds);
                hidden &= dart.Beyond && dart.Pilot.Position.LengthSquared() < Hidden * Hidden * space.Clear * space.Clear;
                astray |= dart.Astray || MathF.Abs(dart.BackSpeed) > Hurries;
            }
            // It joins them out of sight, or one by one once it is back.
            if (Back || hidden && Along >= plan.Route.Length) Outside = 0f;
            Back = !astray && slow && Along - Rear() >= plan.Route.Length;
        }

        /// <summary>Where a Dart is to be that sits some way back and to the left, and how it is to move there.</summary>
        internal void Slot(float back, float aside, float backSpeed, float asideSpeed, out Vector2 place, out Vector2 velocity,
            out float turn, out float soon, out bool beyond)
        {
            float at = Flown - Math.Clamp(back, -InFront * Step, Longest);
            FlightPoint point = At(at);
            place = point.Position + aside * point.Side;
            beyond = point.Beyond;
            Vector2 before = (place - Beside(at - Step, aside)) / Step;
            Vector2 way = (Beside(at + Step, aside) - place) / Step;
            Vector2 bend = Beside(at + Lead + 0.5f * Step, aside);
            Vector2 later = (bend - Beside(at + Lead - 0.5f * Step, aside)) / Step;
            Vector2 on = (Beside(at + Lead + 1.5f * Step, aside) - bend) / Step;
            Vector2 mean = 0.5f * (before + way);
            float pace = Speed - backSpeed;
            float side = point.Side.Length();
            velocity = mean * pace + (side > 1e-3f ? point.Side * asideSpeed : default);
            turn = Turned(before, way) / Step * pace;
            soon = Turned(later, on) / Step * pace;
        }

        /// <summary>The seat of a Dart: how far back, and how far to the left. In a bend the two sides draw closer.</summary>
        internal Vector2 Place(FlownDart dart)
        {
            Vector2 seat = FlightSeats.Place(dart.Seat, mirrored);
            float squeeze = 1f - 0.18f * MathF.Min(1f, MathF.Abs(Bend));
            return new Vector2(seat.X, (Task == FlightTask.Home && Along > plan.Route.Length - Before ? Outside : 0f) + seat.Y * squeeze);
        }

        /// <summary>Where one is going to be in a moment that sits some way back and to the left, and the way it flies there.</summary>
        internal void Soon(float back, float aside, float seconds, out Vector2 place, out Vector2 way)
        {
            float at = MathF.Min(Flown + Speed * seconds - Math.Clamp(back, -InFront * Step, Longest), (laid - 2) * Step);
            place = Beside(at, aside);
            way = Vector2.Normalize(Beside(at + Step, aside) - Beside(at - Step, aside));
        }

        /// <summary>The same without the way it flies.</summary>
        internal Vector2 Soon(float back, float aside, float seconds)
        {
            return Beside(MathF.Min(Flown + Speed * seconds - Math.Clamp(back, -InFront * Step, Longest), (laid - 2) * Step), aside);
        }

        // The way at a distance flown, per unit flown, for one beside the leader.
        Vector2 Way(float at, float aside)
        {
            return (Beside(at + 0.5f * Step, aside) - Beside(at - 0.5f * Step, aside)) / Step;
        }

        Vector2 Beside(float at, float aside)
        {
            FlightPoint point = At(at);
            return point.Position + aside * point.Side;
        }

        static float Turned(Vector2 from, Vector2 to)
        {
            return MathF.Atan2(from.X * to.Y - from.Y * to.X, Vector2.Dot(from, to));
        }

        void Look()
        {
            Position = At(Flown).Position;
            Vector2 before = Way(Flown - 0.5f * Step, 0f), after = Way(Flown + 0.5f * Step, 0f);
            Vector2 way = 0.5f * (before + after);
            Heading = MathF.Atan2(way.Y, way.X);
            Bend = Turned(before, after) / Step;
        }

        FlightPoint At(float flown)
        {
            float at = flown / Step;
            int i = (int)MathF.Floor(at);
            FlightPoint a = trail[Index(i)], b = trail[Index(i + 1)];
            float share = at - i;
            return new FlightPoint
            {
                Position = Vector2.Lerp(a.Position, b.Position, share),
                Side = Vector2.Lerp(a.Side, b.Side, share),
                Beyond = share < 0.5f ? a.Beyond : b.Beyond
            };
        }

        void Lay()
        {
            int to = (int)MathF.Floor(Flown / Step) + Ahead;
            while (laid < to)
            {
                laid++;
                float along = laid * Step - begun;
                FlightPoint point = plan.Route.At(along);
                point.Position += shift.Offset(along);
                trail[Index(laid)] = point;
            }
        }

        // How far back and to the side a place is, near where it is said to be.
        void Locate(Vector2 at, ref float back, out float aside)
        {
            aside = 0f;
            for (int i = 0; i < 4; i++)
            {
                back = Math.Clamp(back, -InFront * Step, Longest);
                FlightPoint point = At(Flown - back);
                Vector2 way = Way(Flown - back, 0f);
                Vector2 off = at - point.Position;
                // Seen at a slant the two directions are not at right angles.
                float cross = way.X * point.Side.Y - way.Y * point.Side.X;
                if (MathF.Abs(cross) < 1e-3f) return;
                float along = (off.X * point.Side.Y - off.Y * point.Side.X) / cross;
                aside = (way.X * off.Y - way.Y * off.X) / cross;
                back -= Math.Clamp(along, -0.3f, 0.3f);
            }
        }

        static int Index(int i) => i & (Kept - 1);
    }
}
