using System;
using System.Collections.Generic;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// Finds the plainest way for a flight: from its orbit, or wherever it is, onto the oval of a battle, and into the
    /// orbit of its world. It tries the ways with two bends there are and takes the one that turns least, takes
    /// least time and keeps out of the way of the flights that are planned already.
    /// </summary>
    sealed class FlightPlanner
    {
        // What a flight reckons with: its speed on the way to a battle, and the time it takes to get up to it.
        const float Hurry = 2.05f;
        const float SpeedingUp = 0.35f;

        // What speaks against a way: a second, a radian of turning, and one beyond the most that still looks sound.
        const float PerSecond = 1f;
        const float PerTurn = 0.45f;
        const float MostTurning = 3.4f;
        const float PerTurnTooMuch = 4f;

        // What a unit across the world costs: at its edge, and how much more in its middle.
        const float OverTheEdge = 1f;
        const float OverTheMiddle = 7f;

        const float TightBend = 0.52f;
        const float WideBend = 0.66f;

        // Moving over to one side, a flight takes the widest bends there is room for.
        static readonly float[] Bends = { 1.6f, 1.1f, 0.75f, 0.5f };

        // How far from the world's edge a flight passes it, and where along the world it may break toward the orbit: from
        // so far before its middle to so far behind it.
        const float Berth = 0.2f;
        const float Early = 1.2f;
        const float MuchEarlier = 2.2f;
        const float Late = 1.2f;
        const int Breaks = 9;

        // The first of a line breaks furthest on and the last one earliest, so that none has to fly round another.
        const float LeavesRoom = 0.35f;

        // It breaks as sharply as it has to. Further out than the orbit itself reaches, a unit costs this much.
        static readonly float[] BreakBends = { 0.56f, 0.48f, 0.4f };
        const float PerUnitOutside = 5f;
        const float Outside = 0.12f;

        // The places of the orbit it knows, and the share of those who circle there that is near to each one.
        readonly Vector2[] places = new Vector2[Around];
        readonly float[] shares = new float[Around];

        // The places it tries around the orbit, and how slanted one may be seen where a flight joins it.
        const int Around = 36;
        const float SeenAtLeast = 0.55f;

        // Coming round the far side a flight may have to join where the orbit is seen more slanted than that.
        const float PerSlant = 12f;

        // A flight that comes home slows down over this much of the orbit.
        const float SlowsPast = 0.6f;

        // After a battle a flight stays on its oval for a moment at most, turns about half round in all, and does not
        // fly away from the world first.
        const float LeavesAfter = 1f;
        const float HalfRound = 3.3f;
        const float PerTurnFromBattle = 10f;

        // It would rather pass close to the others than fly round them.
        const float MindsLess = 0.4f;
        const float PerUnitAway = 12f;
        const float NearBy = 0.2f;

        // Two that come into the orbit in one place at one time cost this much; with so much room between them, nothing.
        const float PerCrowd = 1.5f;
        const float PerCrowdLanding = 3f;
        const float PerCrowdNear = 4f;

        // A flight is to have few others this near for so long after it has joined the orbit. It counts from so many on, since they
        // are not spread evenly in truth. What each one more costs.
        const float MostInHeap = 3f;
        const float Heap = 0.5f;
        const float HeapsFor = 2f;
        const float HeapStep = 0.5f;
        const float PerHull = 10f;

        /// <summary>How far apart flights are to be in the orbit, from leader to leader.</summary>
        public const float Room = 1.1f;

        // The count of a world stands below it, from so far under its edge to so far, and about so wide. Two of them, in a
        // battle, are wider.
        const float CountAside = 0.6f;
        const float CountsAside = 1.2f;
        const float CountAbove = 0.4f;
        const float CountBelow = 1.15f;
        const float OverTheCount = 4f;

        // For how many seconds the others matter on the way to a battle, and on the way into the orbit.
        const float ToBattle = 3.4f;
        const float ToLand = 5.5f;

        readonly FlightTraffic traffic = new FlightTraffic();

        // Where on the run in to its first charge a flight may come onto an oval, from the beginning of the straight.
        static readonly float[] Entries = { -0.9f, -0.45f, 0f, 0.38f, 0.76f };

        // Rather than flying out slowly, a flight that would come too early leaves the orbit further on.
        const float Ambles = 1.6f;
        const float PerSecondEarly = 1.5f;

        /// <summary>
        /// The turns the flights take on one oval, by when each passes the middle. Those of both sides count from the
        /// same moment, so that they meet head-on, and the first ones to be free come first, so that they charge in waves.
        /// </summary>
        /// <param name="first">When the first flights of both sides meet.</param>
        /// <param name="from">When this one can be there.</param>
        public static float Turn(List<DartFlight> flights, DartFlight self, in BattleOval way, int oval, float first, float from)
        {
            float lap = way.LapSeconds;
            float gap = way.Follows;
            int turns = Math.Max(1, (int)(lap / gap + 0.05f));
            float round = first + lap * MathF.Floor((from - first) / lap);
            for (int i = 0; i < 2 * turns; i++)
            {
                float at = round + lap * (i / turns) + gap * (i % turns);
                if (at < from - 0.02f) continue;
                bool free = true;
                foreach (DartFlight flight in flights)
                {
                    if (flight == self || flight.Plan.Oval != oval || !(flight.Task is FlightTask.Joins or FlightTask.Fights)) continue;
                    float after = at - flight.Plan.Middle;
                    after -= lap * MathF.Floor(after / lap);
                    if (after < 0.8f * gap || after > lap - 0.8f * gap) free = false;
                }
                if (free) return at;
            }
            return Between(flights, self, lap, oval, from);
        }

        // There is no room left for another one: rather in the middle between two that are far apart.
        static float Between(List<DartFlight> flights, DartFlight self, float lap, int oval, float from)
        {
            float best = from, widest = 0f;
            foreach (DartFlight flight in flights)
            {
                if (flight == self || flight.Plan.Oval != oval || !(flight.Task is FlightTask.Joins or FlightTask.Fights)) continue;
                float room = lap;
                foreach (DartFlight other in flights)
                {
                    if (other == self || other == flight || other.Plan.Oval != oval || !(other.Task is FlightTask.Joins or FlightTask.Fights)) continue;
                    float behind = other.Plan.Middle - flight.Plan.Middle;
                    room = MathF.Min(room, behind - lap * MathF.Floor(behind / lap));
                }
                if (room <= widest) continue;
                widest = room;
                float after = flight.Plan.Middle + 0.5f * room - from;
                best = from + after - lap * MathF.Floor(after / lap);
            }
            return best;
        }

        /// <summary>The best way onto an oval, there not before a time.</summary>
        /// <param name="first">When the first flights meet there.</param>
        public FlightPlan ToOval(in FlightSpace space, DartFlight flight, List<DartFlight> side, in BattleOval oval, int number,
            float now, float first, float notBefore)
        {
            FlightPlan best = FlightPlan.None;
            traffic.Look(space, side, flight, now, ToBattle);
            FlightRoute route = flight.Plan.Route;
            float along = flight.Along;
            bool orbits = route.Orbits(along);
            int stays = orbits ? Around : 1;
            // One that comes over from another oval may join in on either straight.
            bool fights = flight.Task == FlightTask.Fights;
            int entries = fights ? 2 * Entries.Length : Entries.Length;
            float step = 2f * MathF.PI * space.Ring / Around;
            float turned = 0f, last = 0f;
            for (int i = 0; i < stays; i++)
            {
                // Even one that leaves at once sets out from the orbit.
                float leaves = orbits ? MathF.Max(0.01f, i * step) : 0f;
                Vector2 from = flight.Position;
                float heading = flight.Heading;
                if (orbits)
                {
                    float angle = route.AngleAt(along + leaves);
                    OnOrbit(space, angle, out from, out heading, out bool beyond, out float seen);
                    if (i > 0) turned += MathF.Abs(MathF.IEEERemainder(heading - last, 2f * MathF.PI));
                    last = heading;
                    if (seen < 0.6f || beyond && from.LengthSquared() < space.Clear * space.Clear) continue;
                }
                float before = leaves / Hurry;
                if (before * PerSecond >= best.Cost) break;
                for (int e = 0; e < entries; e++)
                {
                    float entry = Entries[e % Entries.Length] - oval.Half;
                    if (e >= Entries.Length) entry += 0.5f * oval.Lap;
                    oval.At(entry, flight.Defends, out Vector2 to, out Vector2 way);
                    float arriving = MathF.Atan2(way.Y, way.X);
                    for (int sense = 0; sense < 4; sense++)
                    {
                        if (!FlightCourse.TryPlan(from, heading, to, arriving, TightBend, (sense & 1) != 0, (sense & 2) != 0, out FlightCourse course))
                            continue;
                        float takes = before + course.Length / Hurry + SpeedingUp;
                        float cost = PerTurn * (turned + course.Turning) + PerTurnTooMuch * MathF.Max(0f, course.Turning - MostTurning);
                        float runs = oval.After(entry);
                        float middle = MathF.Max(notBefore, now + takes - runs);
                        if (cost + PerSecond * (middle - now) >= best.Cost && !fights) continue;
                        middle = Turn(side, flight, oval, number, first, middle);
                        cost += PerSecond * ((fights ? middle + runs : middle) - now);
                        if (orbits)
                            cost += PerSecondEarly * MathF.Max(0f, middle + runs - now - leaves / space.Pace - course.Length / Ambles);
                        if (cost >= best.Cost) continue;
                        cost += OverCounts(space, course);
                        if (cost >= best.Cost) continue;
                        var plan = new FlightPlan
                        {
                            Route = route.ToOval(along, leaves, course, oval, flight.Defends, entry),
                            Task = FlightTask.Joins,
                            Oval = number,
                            Middle = middle,
                            Due = middle + runs,
                            Turning = turned + course.Turning
                        };
                        plan.Cost = cost + traffic.Cost(plan, best.Cost - cost);
                        if (plan.Cost < best.Cost) best = plan;
                    }
                }
            }
            return best;
        }

        /// <summary>
        /// The best way into the orbit for a flight that is to pass the world where it circles against its own way: past
        /// the world, clear of its edge, and back with the others in one bend.
        /// </summary>
        public FlightPlan RoundTheFarSide(in FlightSpace space, DartFlight flight, List<DartFlight> side, float now, float speed, float slowing)
        {
            FlightPlan best = FlightPlan.None;
            traffic.Look(space, side, flight, now, ToLand);
            Vector2 from = flight.Position;
            float heading = flight.Heading;
            var way = new Vector2(MathF.Cos(heading), MathF.Sin(heading));
            Vector2 aside = space.Way * new Vector2(-way.Y, way.X);
            float beside = MathF.Max(space.Clear + Berth, Vector2.Dot(from, aside));
            // Two of a line pass the world. The others go for the end of the orbit this side of it.
            float early = flight.Row < 2 ? Early : MuchEarlier;
            for (int g = 0; g <= Breaks; g++)
            {
                Vector2 gate = beside * aside + ((Late + early) * g / Breaks - early) * way;
                if (Vector2.Dot(gate - from, way) < 0.3f || !Over(from, heading, gate, out FlightCourse past)) continue;
                for (int k = 0; k < Around; k++)
                {
                    float angle = 2f * MathF.PI * k / Around;
                    OnOrbit(space, angle, out Vector2 to, out float arriving, out bool beyond, out float seen);
                    if (beyond && to.LengthSquared() < space.Clear * space.Clear) continue;
                    // All its bends go toward the world.
                    FlightCourse back = default;
                    float least = float.PositiveInfinity;
                    foreach (float bend in BreakBends)
                    {
                        if (!FlightCourse.TryPlan(gate, heading, to, arriving, bend, space.Way < 0f, space.Way < 0f, out FlightCourse course)
                            || course.Turning > least - 0.1f) continue;
                        least = course.Turning;
                        back = course;
                    }
                    if (float.IsPositiveInfinity(least)) continue;
                    float takes = (past.Length + back.Length) / speed;
                    float cost = PerSecond * takes + PerTurn * (past.Turning + back.Turning)
                        + PerTurnTooMuch * MathF.Max(0f, back.Turning - MostTurning)
                        + PerSlant * MathF.Max(0f, SeenAtLeast - seen)
                        + LeavesRoom * (flight.Behind * (Breaks - g) + flight.Row * g);
                    if (cost >= best.Cost) continue;
                    cost += Passing(space, back, beyond, 0);
                    if (cost >= best.Cost) continue;
                    cost += Swinging(space, back);
                    if (cost >= best.Cost) continue;
                    var plan = new FlightPlan
                    {
                        Route = flight.Plan.Route.ToOrbit(flight.Along, 0f, past, space.Orbit, space.Ring, space.Way, angle).Then(back),
                        Task = FlightTask.Home,
                        Entry = angle,
                        Due = now + takes,
                        Cruise = speed,
                        Stops = SlowsPast,
                        Slowing = slowing
                    };
                    cost += PerCrowdLanding * Crowding(space, side, flight, plan, now, Room) + Heaping(space, side, flight, plan, now);
                    if (cost >= best.Cost) continue;
                    plan.Cost = cost + traffic.Cost(plan, best.Cost - cost);
                    if (plan.Cost < best.Cost) best = plan;
                }
            }
            return best;
        }

        // The easiest way over to a place further on, to fly there the same way as before.
        static bool Over(Vector2 from, float heading, Vector2 to, out FlightCourse best)
        {
            best = default;
            float least = 2.2f;
            foreach (float radius in Bends)
            {
                for (int sense = 0; sense < 2; sense++)
                {
                    if (!FlightCourse.TryPlan(from, heading, to, heading, radius, sense != 0, sense == 0, out FlightCourse course)) continue;
                    if (course.Turning >= least) continue;
                    least = course.Turning;
                    best = course;
                }
                if (least < 2.2f) return true;
            }
            return false;
        }

        /// <summary>The best way into the orbit.</summary>
        /// <param name="round">1 to pass the world the way the Darts circle, 0 for either side.</param>
        public FlightPlan ToOrbit(in FlightSpace space, DartFlight flight, List<DartFlight> side, float now, float speed, float slowing, int round)
        {
            FlightPlan best = FlightPlan.None;
            traffic.Look(space, side, flight, now, ToLand);
            FlightRoute route = flight.Plan.Route;
            float along = flight.Along;
            // One that was only just coming onto an oval has a battle behind it as well, but can't stay on its way there.
            bool fights = flight.Task is FlightTask.Fights or FlightTask.Joins;
            bool stays = fights && along >= route.Length && !route.EndsInOrbit;
            float turned = 0f, last = flight.Heading;
            float share = fights ? MindsLess : 1f;
            float furthest = MathF.Max(flight.Position.Length(), space.Ring + NearBy), strayed = 0f;
            const int Exits = 8;
            for (int i = 0; i < (stays ? Exits : 1); i++)
            {
                float leaves = LeavesAfter / (Exits - 1) * i;
                Vector2 from = flight.Position;
                float heading = flight.Heading;
                if (stays)
                {
                    FlightPoint point = route.At(along + leaves);
                    from = point.Position;
                    heading = MathF.Atan2(-point.Side.X, point.Side.Y);
                    turned += MathF.Abs(MathF.IEEERemainder(heading - last, 2f * MathF.PI));
                    last = heading;
                    strayed += Strays(from, ref furthest);
                }
                for (int k = 0; k < Around; k++)
                {
                    float angle = 2f * MathF.PI * k / Around;
                    OnOrbit(space, angle, out Vector2 to, out float arriving, out bool beyond, out float seen);
                    if (seen < SeenAtLeast && !fights || beyond && to.LengthSquared() < space.Clear * space.Clear) continue;
                    for (int sense = 0; sense < (fights ? 8 : 4); sense++)
                    {
                        if (!FlightCourse.TryPlan(from, heading, to, arriving, sense < 4 ? WideBend : TightBend, (sense & 1) != 0,
                            (sense & 2) != 0, out FlightCourse course)) continue;
                        float takes = (leaves + course.Length) / speed;
                        float turns = turned + course.Turning;
                        float cost = PerSecond * takes + PerTurn * turns
                            + (fights ? PerTurnFromBattle * MathF.Max(0f, turns - HalfRound) : PerTurnTooMuch * MathF.Max(0f, turns - MostTurning))
                            + PerSlant * MathF.Max(0f, SeenAtLeast - seen);
                        if (cost >= best.Cost) continue;
                        if (fights) cost += strayed + Straying(space, furthest, course);
                        if (cost >= best.Cost) continue;
                        cost += Passing(space, course, beyond, round);
                        if (cost >= best.Cost) continue;
                        var plan = new FlightPlan
                        {
                            Route = route.ToOrbit(along, leaves, course, space.Orbit, space.Ring, space.Way, angle),
                            Task = FlightTask.Home,
                            Entry = angle,
                            Due = now + takes,
                            Cruise = speed,
                            Stops = SlowsPast,
                            Slowing = slowing
                        };
                        cost += (fights ? PerCrowd : PerCrowdNear) * Crowding(space, side, flight, plan, now, Room) + Heaping(space, side, flight, plan, now);
                        if (cost >= best.Cost) continue;
                        plan.Cost = cost + share * traffic.Cost(plan, (best.Cost - cost) / share);
                        if (plan.Cost < best.Cost) best = plan;
                    }
                }
            }
            return best;
        }

        /// <summary>
        /// Gets to know an orbit: which share of those who are spread round it is near to each place, as it is seen. It is
        /// largest at its two ends, where the near and the far side of it come together.
        /// </summary>
        public void Know(in FlightSpace space)
        {
            for (int k = 0; k < Around; k++) OnOrbit(space, 2f * MathF.PI * k / Around, out places[k], out _, out _, out _);
            for (int k = 0; k < Around; k++)
            {
                int near = 0;
                foreach (Vector2 place in places)
                    if (Vector2.DistanceSquared(place, places[k]) < Heap * Heap) near++;
                shares[k] = (float)near / Around;
            }
        }

        // What it costs to join those who circle here in a crowd, or to slow down in one just after. Those who wait here to
        // set out count as well.
        float Heaping(in FlightSpace space, List<DartFlight> side, DartFlight self, in FlightPlan plan, float now)
        {
            float angle = plan.Entry, speed = plan.Cruise, worst = 0f;
            for (float after = 0f; after <= HeapsFor; after += HeapStep)
            {
                OnOrbit(space, angle, out Vector2 at, out _, out _, out _);
                float turns = angle / (2f * MathF.PI);
                float near = space.Residents * shares[(int)((turns - MathF.Floor(turns)) * Around) % Around];
                foreach (DartFlight other in side)
                {
                    if (other == self || other.Task == FlightTask.Home || !other.Circles) continue;
                    float then = other.Plan.Route.AngleAt(other.Along + space.Pace * (plan.Due - now + after));
                    OnOrbit(space, then, out Vector2 waits, out _, out _, out _);
                    if (Vector2.DistanceSquared(waits, at) < 4f * Heap * Heap) near += other.Count;
                }
                worst = MathF.Max(worst, near);
                angle += space.Way * speed * HeapStep / space.Ring;
                speed = MathF.Max(space.Pace, speed - plan.Slowing * HeapStep);
            }
            return PerHull * MathF.Max(0f, worst - MostInHeap);
        }

        // What it costs to swing far out from the world.
        static float Swinging(in FlightSpace space, in FlightCourse course)
        {
            float cost = 0f;
            const float Step = 0.2f;
            for (float s = 0f; s < course.Length; s += Step)
            {
                course.At(s, out Vector2 at, out _);
                cost += PerUnitOutside * Step * MathF.Max(0f, at.Length() - space.Ring - Outside);
            }
            return cost;
        }

        // What it costs to end up in the orbit right where another flight does.
        static float Crowding(in FlightSpace space, List<DartFlight> side, DartFlight self, in FlightPlan plan, float now, float room)
        {
            float cost = 0f;
            float place = plan.Place(space, 0f, now);
            foreach (DartFlight other in side)
            {
                if (other == self || other.Task != FlightTask.Home) continue;
                float apart = MathF.Abs(MathF.IEEERemainder(other.Plan.Place(space, other.Along, now) - place, 2f * MathF.PI * space.Ring));
                cost += MathF.Max(0f, 1f - apart / room);
            }
            return cost;
        }

        // What it costs to fly away from the world, further than it has been so far, or across its count.
        static float Straying(in FlightSpace space, float furthest, in FlightCourse course)
        {
            float cost = 0f;
            const float Step = 0.2f;
            for (float s = 0f; s < course.Length; s += Step)
            {
                course.At(s, out Vector2 at, out _);
                cost += Strays(at, ref furthest);
                if (OverCount(space, at, CountAside)) cost += OverTheCount * Step;
            }
            return cost;
        }

        static float Strays(Vector2 at, ref float furthest)
        {
            float away = at.Length() - furthest;
            if (away <= 0f) return 0f;
            furthest += away;
            return PerUnitAway * away;
        }

        static bool OverCount(in FlightSpace space, Vector2 at, float aside)
        {
            return MathF.Abs(at.X) < aside && at.Y < -space.Clear - CountAbove && at.Y > -space.Clear - CountBelow;
        }

        // What it costs to come across the counts below the world.
        static float OverCounts(in FlightSpace space, in FlightCourse course)
        {
            float cost = 0f;
            const float Step = 0.2f;
            for (float s = 0f; s < course.Length; s += Step)
            {
                course.At(s, out Vector2 at, out _);
                if (OverCount(space, at, CountAside)) cost += OverTheCount * Step;
            }
            return cost;
        }

        /// <summary>How much of an oval lies over the counts below the world.</summary>
        public static float OverCounts(in FlightSpace space, in BattleOval oval)
        {
            float over = 0f;
            for (int k = 0; k < 2 * Around; k++)
            {
                oval.At(oval.Lap * (k / 2) / Around, (k & 1) == 0, out Vector2 at, out _);
                if (OverCount(space, at, CountsAside)) over += 0.5f / Around;
            }
            return over;
        }

        // What it costs to come across the world, or round its wrong side.
        static float Passing(in FlightSpace space, in FlightCourse course, bool beyond, int round)
        {
            float cost = 0f, swept = 0f;
            course.At(0f, out Vector2 last, out _);
            bool inside = last.LengthSquared() < space.Clear * space.Clear;
            const float Step = 0.12f;
            for (float s = Step; s < course.Length + Step; s += Step)
            {
                course.At(MathF.Min(s, course.Length), out Vector2 at, out _);
                swept += MathF.Atan2(last.X * at.Y - last.Y * at.X, Vector2.Dot(last, at));
                last = at;
                bool over = at.LengthSquared() < space.Clear * space.Clear;
                // One that starts over the world may fly out from there.
                inside &= over;
                if (!over || inside) continue;
                if (beyond) return float.PositiveInfinity;
                cost += Step * (OverTheEdge + OverTheMiddle * (1f - at.Length() / space.Clear));
            }
            swept *= space.Way;
            return round > 0 && swept < -0.5f ? float.PositiveInfinity : cost;
        }

        /// <summary>A place in the orbit, the way it is flown, and how much slower it looks there than it is.</summary>
        public static void OnOrbit(in FlightSpace space, float angle, out Vector2 position, out float heading, out bool beyond, out float seen)
        {
            var out1 = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            position = space.Orbit.Seen(space.Ring * out1, 1f);
            beyond = space.Orbit.Behind(out1, 1f);
            Vector2 way = space.Orbit.Seen(space.Way * new Vector2(-out1.Y, out1.X), 1f);
            seen = way.Length();
            heading = MathF.Atan2(way.Y, way.X);
        }
    }
}
