using System;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// A fleet on its way from one world to another. Neighbours in the orbit leave it together, in the flight they then
    /// travel in, one flight after the other and the first ones first. On its way each flight draws up to its place in the
    /// <see cref="FleetFormation"/> and keeps to the <see cref="FleetSchedule"/>. All of it is worked out as the fleet sets
    /// out, so where everyone is depends on the time alone. Positions are offsets from the world it leaves, or from where
    /// the middle of the fleet begins its way if it doesn't come out of an orbit.
    /// </summary>
    public sealed class TravellingFleet
    {
        // In a flight those leave first who have the longest way to their place. For every unit that a Dart is further ahead it
        // waits so long, but no longer than this. And how long after the one before it a Dart turns over.
        const float Waits = 0.4f;
        const float LongestWait = 0.45f;
        const float FlipsLate = 0.05f;

        // How fast a Dart closes up to its place in its flight if there is time, and the shortest time it takes for it. No Dart
        // or flight closes up to the side faster than at this share of the slowest speed along the way, or it would fly
        // aslant. On a short way it stays a little further out instead.
        const float ClosesUp = 0.26f;
        const float ShortestClosing = 1f;
        const float Slants = 0.6f;
        const float LeastTime = 0.9f;

        // A flight comes no closer than this to the one ahead of it than their places are.
        const float Crowds = 0.1f;

        // Everyone has set out by then, however large the fleet is, so that the last ones aren't left behind.
        const float Latest = 0.62f;

        // Whatever the speeds of the schedule leave it, a Dart may close up to its place along the way at least so fast.
        const float LeastClosing = 0.08f;

        // Fleets with less time than this to travel take their bends quicker, down to a share of the usual time.
        const float Unhurried = 3.2f;
        const float MostHurried = 0.75f;

        // To begin with, everybody is guessed to take about so long for the bend, and to be about so fast.
        const float UsualBend = 1.4f;
        const float UsualPace = 0.7f;

        // A way that closes is closed so many times as fast at the most as on average.
        const float FastestAtOnce = 4f / 3f;

        // How often the ways are worked out anew from where the ones before led.
        const int Rounds = 3;

        // Its nose is never further off the course than if it flew at least so fast along it.
        const float Slowest = 0.25f;

        // The bends lead right onto the new ways, but for a little that fades away after them in so many seconds.
        const float Fades = 0.7f;

        readonly FleetFormation formation;
        readonly Vector2 ahead;
        readonly Vector2 left;
        readonly float course;
        readonly float flipSeconds;
        readonly float heatSeconds;
        readonly FleetTrip[] trips;

        // How far to the side of its place a flight still is as its bends end, from when it closes in on it, and how long.
        readonly float[] drifts;
        readonly float[] wide;      // how far out it stays for good
        readonly float[] drawsUp;
        readonly float[] drawing;

        // The same for each Dart and its place in the flight. It stays ahead of that place for good if it would have to dawdle to
        // get there, and behind it if it would have to hurry.
        readonly Vector2[] strays;
        readonly float[] closing;
        readonly Vector2[] loose;
        readonly DartBlend[] rests;

        // By when everyone in a flight has closed up, and how much later than the flight the last one set out.
        readonly float[] formed;
        readonly float[] latest;

        DartDeparture[] ways;
        FleetSchedule schedule;

        public FleetSchedule Schedule => schedule;

        /// <summary>From then on everyone has left the orbit.</summary>
        public float Away { get; private set; }

        /// <param name="course">The way it flies, of length 1.</param>
        /// <param name="flipSeconds">How long a hull may take to turn over.</param>
        /// <param name="heatSeconds">How long an engine takes to cool.</param>
        public TravellingFleet(FleetFormation formation, FleetSchedule schedule, Vector2 course, float flipSeconds, float heatSeconds)
        {
            this.formation = formation;
            this.schedule = schedule;
            this.flipSeconds = flipSeconds;
            this.heatSeconds = heatSeconds;
            ahead = course;
            left = new Vector2(-course.Y, course.X);
            this.course = MathF.Atan2(course.Y, course.X);
            int flights = formation.Flights, darts = formation.Darts;
            trips = new FleetTrip[flights];
            drifts = new float[flights];
            wide = new float[flights];
            drawsUp = new float[flights];
            drawing = new float[flights];
            strays = new Vector2[darts];
            closing = new float[darts];
            loose = new Vector2[darts];
            rests = new DartBlend[darts];
            formed = new float[flights];
            latest = new float[flights];
            // Until it is told otherwise it is under way already, in formation.
            for (int f = 0; f < flights; f++)
            {
                trips[f] = new FleetTrip(schedule, f, 0f, 0f, 0f);
                drawing[f] = 1f;
            }
        }

        /// <summary>
        /// Has the fleet set out from an orbit. Finds out who flies with whom, and works out everybody's way.
        /// </summary>
        /// <param name="from">Every Dart as it is now, in any order.</param>
        /// <param name="order">Is filled with which of them takes each place in the formation.</param>
        /// <param name="clear">How far from the world a hull no longer overlaps it.</param>
        public void SetOut(in WorldOrbit orbit, OrbitingDart[] from, int[] order, float clear)
        {
            int darts = strays.Length;
            var turning = new float[darts];
            var guess = new Vector2[darts];
            float round = Round(from);
            for (int i = 0; i < darts; i++) turning[i] = DartDeparture.Turning(Flies(orbit, from[i], round), course, round);
            Gather(orbit, from, turning, guess, order);

            ways = new DartDeparture[darts];
            float hurry = Math.Clamp(schedule.Seconds / Unhurried, MostHurried, 1f);
            for (int f = 0; f < trips.Length; f++)
            {
                int first = formation.First(f), end = formation.First(f + 1);
                float last = float.PositiveInfinity;
                for (int i = first; i < end; i++) last = MathF.Min(last, guess[order[i]].X - formation.Place(i).X);
                for (int i = first; i < end; i++)
                {
                    float further = guess[order[i]].X - formation.Place(i).X - last;
                    float leaves = f * schedule.Follows + hurry * MathF.Min(Waits * further, LongestWait);
                    ways[i] = new DartDeparture(orbit, from[order[i]], MathF.Min(leaves, Latest), hurry, clear);
                }
            }
            // Whoever would have to dawdle travels ahead of its place, and so do those ahead of it. Whoever would have to hurry
            // travels behind it, and so do those that follow.
            var pulled = new float[trips.Length];
            for (int f = trips.Length - 1; f >= 0; f--)
            {
                Draw(f, pulled[f], from, order, turning, guess, round, hurry);
                int leads = formation.Follows(f);
                if (leads >= 0) pulled[leads] = MathF.Max(pulled[leads], -trips[f].Behind - Crowds);
            }
            for (int f = 1; f < trips.Length; f++)
            {
                int leads = formation.Follows(f);
                if (leads >= 0 && trips[f].Behind < trips[leads].Behind - Crowds - 1e-2f)
                    Draw(f, Crowds - trips[leads].Behind, from, order, turning, guess, round, hurry);
            }
            foreach (DartDeparture way in ways) Away = MathF.Max(Away, way.Ends);
        }

        /// <summary>
        /// Has a fleet that was on its way home charge instead, because there is a fight there now. It is too late for that
        /// once its first flight turns over, and too early while anyone still leaves the orbit.
        /// </summary>
        public void Charge(float time)
        {
            if (!schedule.TurnsOver || time < Away || time >= schedule.FlipsAt(0)) return;
            var charge = new FleetSchedule(schedule.Seconds, schedule.Distance, trips.Length, true, false, flipSeconds);
            if (time >= charge.Changes(0)) return;
            for (int f = 0; f < trips.Length; f++)
            {
                trips[f].At(time, out float along, out float velocity, out _);
                trips[f] = new FleetTrip(charge, f, time, along, velocity, -trips[f].Behind);
            }
            schedule = charge;
        }

        /// <summary>Where a Dart is and how it moves.</summary>
        public void At(int dart, float time, out Vector2 position, out Vector2 velocity)
        {
            time = MathF.Min(time, schedule.Seconds);
            DartDeparture way = ways?[dart];
            if (way != null && time < way.Ends) way.At(time, out position, out velocity);
            else InFormation(dart, time, true, out position, out velocity, out _);
            if (way != null) position += way.Sway(time);
        }

        /// <summary>The way a Dart faces on the map when it moves like that, but for turning over.</summary>
        public float Heading(int dart, float time, Vector2 velocity)
        {
            DartDeparture way = ways?[dart];
            if (way != null && time < way.Ends) return way.Course(time) + way.Nose(time);
            float along = MathF.Max(Slowest, Vector2.Dot(velocity, ahead));
            return course + MathF.Atan2(Vector2.Dot(velocity, left), along) + (way?.Nose(time) ?? 0f);
        }

        /// <summary>How fast a Dart turns, in radians per second.</summary>
        public float Turns(int dart, float time)
        {
            DartDeparture way = ways?[dart];
            if (way != null && time < way.Ends) return way.Turns(time);
            InFormation(dart, MathF.Min(time, schedule.Seconds), true, out _, out Vector2 velocity, out Vector2 push);
            return (velocity.X * push.Y - velocity.Y * push.X) / MathF.Max(Slowest * Slowest, velocity.LengthSquared());
        }

        /// <summary>How far its flight has come along the course, and what its hull and its engines do for that.</summary>
        public FlightSample Sample(int dart, float time)
        {
            int flight = formation.Flight(dart);
            DartDeparture way = ways?[dart];
            float late = way == null ? 0f : way.Leaves - flight * schedule.Follows;
            FlightSample sample = trips[flight].Sample(time, late, (dart - formation.First(flight)) * FlipsLate, heatSeconds);
            return way == null || time >= way.Ends ? sample : sample.WithThrust(way.Thrust(time, sample.Thrust.Main));
        }

        /// <summary>
        /// Whether everybody in a flight moves, faces and burns like its first Dart by then, and keeps its place beside it. That is
        /// so for most of the way, and saves working all of it out for each of them.
        /// </summary>
        public bool Together(int flight, float time)
        {
            float turnsLate = (formation.First(flight + 1) - formation.First(flight) - 1) * FlipsLate;
            return time >= formed[flight] && trips[flight].Alike(time, latest[flight], turnsLate, heatSeconds);
        }

        /// <summary>Where a Dart is then, from the first one of its flight.</summary>
        public Vector2 Beside(int dart)
        {
            int leader = formation.First(formation.Flight(dart));
            return OnMap(formation.Place(dart) + loose[dart] - formation.Place(leader) - loose[leader]);
        }

        /// <summary>How a Dart left the orbit, or null if the fleet was under way already.</summary>
        public DartDeparture Way(int dart) => ways?[dart];

        // Where a Dart is, how it moves and how that changes once it is on its new way: its flight draws up to its place in
        // the fleet, and the Dart to its place in the flight.
        void InFormation(int dart, float time, bool strayed, out Vector2 position, out Vector2 velocity, out Vector2 push)
        {
            int flight = formation.Flight(dart);
            trips[flight].At(time, out float along, out float speed, out float pushed);
            Close((time - drawsUp[flight]) / drawing[flight], out float still, out float closes, out float changes);
            Vector2 place = formation.Place(dart);
            float drift = drifts[flight], takes = drawing[flight];
            Vector2 at = new Vector2(along, 0f) + place + new Vector2(0f, drift * still + wide[flight]);
            var moves = new Vector2(speed, drift * closes / takes);
            var pushes = new Vector2(pushed, drift * changes / (takes * takes));
            if (strayed && ways != null)
            {
                takes = closing[dart];
                Close((time - ways[dart].Ends) / takes, out still, out closes, out changes);
                at += still * strays[dart] + loose[dart];
                moves += closes / takes * strays[dart];
                pushes += changes / (takes * takes) * strays[dart];
            }
            position = OnMap(at);
            velocity = OnMap(moves);
            push = OnMap(pushes);
            if (!strayed || ways == null) return;
            position += rests[dart].Offset(time - ways[dart].Ends);
            velocity += rests[dart].Velocity(time - ways[dart].Ends);
            push += rests[dart].Acceleration(time - ways[dart].Ends);
        }

        Vector2 OnMap(Vector2 along) => along.X * ahead + along.Y * left;

        // What is left of a way to the side: it closes steadily and eases out at the end.
        static void Close(float t, out float still, out float closes, out float changes)
        {
            if (t >= 1f)
            {
                still = closes = changes = 0f;
                return;
            }
            if (t < 0f)
            {
                still = 1f - t;
                closes = -1f;
                changes = 0f;
                return;
            }
            still = 1f - t * (1f + t * (1f - t));
            closes = -1f + t * (3f * t - 2f);
            changes = 6f * t - 2f;
        }

        // How much of a way to the side can be closed in some time.
        float Closable(float way, float seconds)
        {
            float most = Slants * schedule.Slowest * seconds;
            return Math.Clamp(way, -most, most);
        }

        // Works out the trip of a flight and the bends of its Darts. Where a bend ends depends on the way it is to lead to,
        // and that on where the bends end, so it takes a few rounds, each much closer than the last one.
        void Draw(int flight, float further, OrbitingDart[] from, int[] order, float[] turning, Vector2[] guess, float round, float hurry)
        {
            int first = formation.First(flight), end = formation.First(flight + 1), size = end - first;
            float leaves = flight * schedule.Follows, pace = 0f, start = 0f, drift = 0f;
            for (int i = first; i < end; i++)
            {
                Vector2 off = guess[order[i]] - formation.Place(i);
                start += (off.X - UsualBend * UsualPace) / size;
                drift += off.Y / size;
                pace += ways[i].Pace / size;
                strays[i] = default;
                loose[i] = default;
                closing[i] = 1f;
                rests[i] = new DartBlend(default, default, default, Fades);
                // Who circles turns the way that its neighbours do. Who flies freely or stands still may face anywhere.
                if (from[order[i]].Free || ways[i].Pace == 0f)
                    turning[order[i]] = DartDeparture.Turning(ways[i].Begins, course, round);
            }

            // A Dart flying freely can be much faster than its fleet is to be.
            pace = MathF.Min(pace, schedule.Speed);
            formed[flight] = latest[flight] = 0f;
            float draws = leaves + 0.7f * hurry * UsualBend;
            for (int k = 0; k <= Rounds; k++)
            {
                trips[flight] = new FleetTrip(schedule, flight, leaves, start, pace, further);
                drawsUp[flight] = draws;
                drawing[flight] = MathF.Max(LeastTime, schedule.Forms(flight) - draws);
                drifts[flight] = Closable(drift, drawing[flight]);
                wide[flight] = drift - drifts[flight];
                float ends = 0f, ahead = 0f, aside = 0f;
                for (int i = first; i < end; i++)
                {
                    // A bend may take longer than the fleet has. It still leads on to how its flight moves when it is taken over.
                    float about = MathF.Min(k == 0 ? draws : ways[i].Ends, schedule.HandsOver);
                    InFormation(i, about, k > 0, out _, out Vector2 velocity, out Vector2 push);
                    ways[i].Aim(velocity, push, turning[order[i]]);
                    ends += ways[i].Ends / size;
                }
                for (int i = first; i < end; i++)
                {
                    InFormation(i, ways[i].Ends, false, out Vector2 place, out _, out _);
                    Vector2 off = ways[i].End - place;
                    strays[i] = new Vector2(Vector2.Dot(off, this.ahead), Vector2.Dot(off, left));
                    ahead += strays[i].X / size;
                    aside += strays[i].Y / size;
                    Loosen(i, flight);
                }
                if (k == Rounds) break;
                start += ahead;
                drift += aside;
                draws = ends;
            }
            for (int i = first; i < end; i++)
            {
                InFormation(i, ways[i].Ends, true, out _, out Vector2 velocity, out Vector2 push);
                rests[i] = new DartBlend(default, ways[i].EndVelocity - velocity, ways[i].EndPush - push, Fades);
                formed[flight] = MathF.Max(formed[flight], MathF.Max(ways[i].Settled, ways[i].Ends + MathF.Max(closing[i], Fades)));
                latest[flight] = MathF.Max(latest[flight], ways[i].Leaves - leaves);
            }
        }

        // Has a Dart close up to its place as far as it can without dawdling or hurrying.
        void Loosen(int dart, int flight)
        {
            trips[flight].At(ways[dart].Ends, out _, out float speed, out _);
            float spare = strays[dart].X > 0f ? speed - schedule.Slowest : schedule.Fastest - MathF.Max(speed, trips[flight].Cruise);
            spare = MathF.Max(LeastClosing, spare) / FastestAtOnce;
            float left = MathF.Max(LeastTime, schedule.Forms(flight) - ways[dart].Ends);
            Vector2 off = strays[dart];
            var closes = new Vector2(Math.Clamp(off.X, -spare * left, spare * left), Closable(off.Y, left));
            strays[dart] = closes;
            loose[dart] = off - closes;
            float wanted = MathF.Max(ShortestClosing, closes.Length() / ClosesUp);
            closing[dart] = MathF.Min(left, MathF.Max(wanted, MathF.Abs(closes.X) / spare));
        }

        // The way most of them circle the world: 1 counter-clockwise, -1 clockwise.
        static float Round(OrbitingDart[] from)
        {
            int round = 0;
            foreach (OrbitingDart dart in from)
                round += Math.Sign(dart.Free ? dart.Position.X * dart.Velocity.Y - dart.Position.Y * dart.Velocity.X : dart.Speed);
            return round < 0 ? -1f : 1f;
        }

        // The way a Dart flies in the orbit where it is, or would there if it flies freely.
        static float Flies(in WorldOrbit orbit, in OrbitingDart dart, float round)
        {
            if (!dart.Free) return dart.Speed == 0f ? dart.Heading : orbit.Heading(dart.Angle + MathF.CopySign(0.5f * MathF.PI, dart.Speed), dart.Laid);
            Vector2 place = orbit.PlaceAt(dart.Position, 1f);
            return orbit.Heading(MathF.Atan2(place.Y, place.X) + round * 0.5f * MathF.PI, 1f);
        }

        // Makes flights of neighbours, and gives each flight and each Dart a place near to where its bend takes it. In the
        // order of how far they have to turn, neighbours are next to each other, and all of a flight turn the same way.
        void Gather(in WorldOrbit orbit, OrbitingDart[] from, float[] turning, Vector2[] guess, int[] order)
        {
            int darts = from.Length, flights = trips.Length;
            var keys = new float[darts];
            var sorted = new int[darts];
            for (int i = 0; i < darts; i++)
            {
                sorted[i] = i;
                keys[i] = turning[i];
                Vector2 at = from[i].Free ? from[i].Position
                    : orbit.Seen(from[i].Radius * new Vector2(MathF.Cos(from[i].Angle), MathF.Sin(from[i].Angle)), from[i].Laid);
                // On a bend it comes as far as on a straight way halfway between both courses, but for the bulge. Whoever has
                // the shorter bend flies on along the course meanwhile.
                float half = 0.5f * turning[i], bulge = MathF.Abs(half) < 1e-3f ? 1f : MathF.Sin(half) / half;
                float bends = MathF.Min(UsualBend, DartDeparture.BendSeconds(turning[i]));
                Vector2 goes = bends * bulge * new Vector2(MathF.Cos(half), -MathF.Sin(half)) + new Vector2(UsualBend - bends, 0f);
                guess[i] = new Vector2(Vector2.Dot(at, ahead), Vector2.Dot(at, left)) + UsualPace * goes;
            }
            Array.Sort(keys, sorted);

            var middles = new Vector2[flights];
            for (int g = 0; g < flights; g++)
            {
                int begin = g * darts / flights, end = (g + 1) * darts / flights;
                for (int i = begin; i < end; i++) middles[g] += guess[sorted[i]] / (end - begin);
            }
            int[] becomes = Align(middles);

            var seats = new Vector2[darts];
            for (int i = 0; i < darts; i++) seats[i] = formation.Place(i);
            int next = 0;
            for (int g = 0; g < flights; g++)
            {
                int first = formation.First(becomes[g]), end = formation.First(becomes[g] + 1);
                for (int i = first; i < end; i++) order[i] = sorted[next++];
                Swap(first, end, guess, seats, order);
            }
        }

        // Says which place in the formation each flight takes. The foremost one leads. The others keep the order in which they are
        // beside each other, so that nobody has to cross over, and in each file they keep the order in which they come.
        int[] Align(Vector2[] middles)
        {
            int flights = middles.Length, wings = 2 * formation.Files, next = 0;
            var becomes = new int[flights];
            var beside = new float[flights];
            var groups = new int[flights];
            int leads = 0;
            for (int g = 0; g < flights; g++)
            {
                groups[g] = g;
                beside[g] = middles[g].Y;
                if (middles[g].X - MathF.Abs(middles[g].Y) > middles[leads].X - MathF.Abs(middles[leads].Y)) leads = g;
            }
            beside[leads] = float.NegativeInfinity;
            Array.Sort(beside, groups);
            next++;
            var along = new float[flights];
            // From the outermost file on the right to the outermost one on the left.
            for (int file = 0; file < wings; file++)
            {
                int foremost = file < formation.Files ? wings - 1 - 2 * file : 2 * (file - formation.Files) + 2;
                int count = 0;
                for (int f = foremost; f < flights; f += wings) count++;
                for (int i = next; i < next + count; i++) along[i] = -middles[groups[i]].X;
                Array.Sort(along, groups, next, count);
                for (int f = foremost; f < flights; f += wings) becomes[groups[next++]] = f;
            }
            return becomes;
        }

        // Has two of them swap their places as long as that leaves them less to fly.
        static void Swap(int first, int end, Vector2[] from, Vector2[] places, int[] order)
        {
            for (bool swapped = true; swapped;)
            {
                swapped = false;
                for (int i = first; i < end; i++)
                    for (int j = i + 1; j < end; j++)
                    {
                        if (Vector2.Dot(from[order[i]] - from[order[j]], places[i] - places[j]) > -1e-5f) continue;
                        (order[i], order[j]) = (order[j], order[i]);
                        swapped = true;
                    }
            }
        }
    }
}
