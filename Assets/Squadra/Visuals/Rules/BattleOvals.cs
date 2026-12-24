using System;
using System.Collections.Generic;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// The ovals a battle at a world is flown on: where they lie, how fast they are flown, and when the first flights of
    /// both sides meet there.
    /// </summary>
    public sealed class BattleOvals
    {
        // From so many flights on the larger side they need two ovals.
        const int ForTwoOvals = 4;

        // How near to the world the ovals come, how far the first charges on two of them are from the middle, and how far
        // each of the two is turned away from the other.
        const float Near = 0.3f;
        const float Beside = 0.48f;
        const float Fanned = 0.11f;

        // How far a battle may turn away from the way the attackers come, and in how many steps that is tried.
        const float MostTurned = 0.5f;
        const int Turnings = 5;

        // Of two ovals one carries the main fight, with this share of the flights. The other one is smaller and quicker,
        // so that the two fall out of step.
        const float MainShare = 0.6f;
        const float MainHalf = 0.5f;
        const float MainRadius = 0.62f;
        const float SideHalf = 0.35f;
        const float SideRadius = 0.52f;

        // How fast they fly there on average.
        const float Pace = 1.95f;

        // An oval that is flown alone is flown slower, with long level runs, and its flights follow each other a quarter of
        // a lap apart. So by turns the first ones of both sides meet head-on and the second ones do, at even intervals. A lap
        // takes between so long and so long: whatever has most of them meet when somebody falls.
        const float LonePace = 1.6f;
        const float LoneRadius = 0.55f;
        const float ShortestLap = 2.9f;
        const float LongestLap = 4.2f;
        const int Laps = 24;

        // Somebody falls best just when it was meant to be or a little later: sooner, the others are still too far off, which
        // is as bad as this much too late. From so much too late on it doesn't matter any more how much later it is.
        const float TooSoon = 0.05f;
        const float TooLate = 0.15f;

        // There the attackers are this much sooner than the defenders at first, so that both sides meet a little nearer to
        // the world than the middle of the charge: the attackers come from outside, and would have to dawdle to be there
        // later. In every second they make up for so much.
        const float Sooner = 0.4f;
        const float MakesUp = 0.12f;

        // Two flights have the same turn if they are no more than this apart. How much one makes up for in every second that is
        // to take another turn.
        const float InStep = 0.25f;
        const float ChangesTurn = 0.2f;

        // How long after a battle has begun the first flights are to meet. That goes for later charges and the moments
        // when somebody falls as well: then they have each other right before their guns.
        const float FirstCharge = 0.17f;

        // How many flights of a side there is room for on one of two ovals.
        internal const int ForFlights = 5;

        // Only a fleet that comes this straight at a battle flies on into the charge as it is.
        internal const float HeadOn = 0.8f;

        const int Around = 24;

        readonly BattleOval[] ovals = new BattleOval[2];

        /// <summary>How many there are: none without a battle, one for a small one, or two.</summary>
        internal int Count { get; private set; }

        /// <summary>When the battle begins or has begun.</summary>
        internal float Opens { get; private set; }

        internal BattleOval this[int number] => ovals[number];

        /// <summary>How many a battle of so many flights needs.</summary>
        internal static int For(int defending, int attacking) => Math.Max(defending, attacking) >= ForTwoOvals ? 2 : 1;

        /// <summary>
        /// Which way a battle faces once more attackers join it, as an angle seen from the world. A fleet that is larger than
        /// the one there already turns it part of the way to itself, or it would have to fly round the world first, while the
        /// others fall without it. A smaller one goes where the others fight.
        /// </summary>
        /// <param name="front">Which way it faces now.</param>
        /// <param name="attackers">How many attackers there are already.</param>
        /// <param name="from">The way the others come from, and below, how many they are.</param>
        public static float Front(float front, int attackers, float from, int more)
        {
            if (more <= attackers) return front;
            return front + MathF.IEEERemainder(from - front, 2f * MathF.PI) * more / (more + attackers);
        }

        /// <summary>Lays out a battle, in front of the side of the world that faces the attackers.</summary>
        /// <param name="axis">The way they come from, seen from the world.</param>
        /// <param name="defending">How many flights the defenders have, and below, how many the attackers have.</param>
        /// <param name="losses">How many a side loses.</param>
        /// <param name="opens">When it begins.</param>
        /// <param name="lasts">Seconds from its beginning to its end.</param>
        internal void Lay(in FlightSpace space, float axis, float body, int defending, int attacking, int losses, float opens, float lasts)
        {
            Count = For(defending, attacking);
            float lap = Count > 1 ? 0f : LoneLap(lasts, losses, defending, attacking);
            int turns = Count > 1 ? ForFlights : 2 * Turns(defending, attacking);
            Opens = opens;
            // It turns away from the counts below the world as far as that helps.
            float up = MathF.Cos(axis) >= 0f ? 1f : -1f;
            float least = float.PositiveInfinity, best = axis;
            for (int i = 0; i <= Turnings && least > 0f; i++)
            {
                float turned = axis + up * MostTurned * i / Turnings;
                Lay(turned, body, lap, turns);
                float over = 0f;
                for (int k = 0; k < Count; k++) over += FlightPlanner.OverCounts(space, ovals[k]);
                if (over >= least) continue;
                least = over;
                best = turned;
            }
            Lay(best, body, lap, turns);
        }

        void Lay(float axis, float body, float lap, int turns)
        {
            // The main fight wheels upwards, off the count below the world.
            bool left = MathF.Cos(axis) >= 0f;
            if (Count == 2)
            {
                ovals[0] = Oval(axis, body, MainHalf, MainRadius, Pace, left, Beside, Fanned, turns);
                ovals[1] = Oval(axis, body, SideHalf, SideRadius, Pace, !left, Beside, Fanned, turns);
                return;
            }
            ovals[0] = Oval(axis, body, 0.25f * LonePace * lap - 0.5f * MathF.PI * LoneRadius, LoneRadius, LonePace, left, -LoneRadius, 0f, turns);
        }

        static BattleOval Oval(float axis, float body, float half, float radius, float pace, bool left, float beside, float fanned, int turns)
        {
            float to = left ? 1f : -1f;
            axis += to * fanned;
            var outward = new Vector2(MathF.Cos(axis), MathF.Sin(axis));
            var flank = new Vector2(-outward.Y, outward.X);
            return new BattleOval((body + Near + radius + half) * outward + to * beside * flank, outward, half, radius, pace, left, turns);
        }

        /// <summary>
        /// How many seconds a lap of an oval that is flown alone is to take, so that two flights come at each other whenever
        /// somebody falls. They follow each other half a lap over their number apart.
        /// </summary>
        /// <param name="lasts">How long the battle lasts. Its last loss ends it.</param>
        /// <param name="defending">How many flights the defenders have, and below, how many the attackers have.</param>
        public static float LoneLap(float lasts, int losses, int defending, int attacking)
        {
            float best = LongestLap, least = float.PositiveInfinity;
            for (int i = 0; i <= Laps; i++)
            {
                float lap = LongestLap - (LongestLap - ShortestLap) * i / Laps;
                float follows = 0.5f * lap / Turns(defending, attacking);
                float off = 0f;
                for (int k = 1; k <= losses; k++)
                {
                    float into = lasts * k / losses, late = TooLate;
                    // Two flights meet in the middle between the turns they have.
                    for (int turn = 0; turn < defending + attacking - 1; turn++)
                    {
                        float after = MathF.IEEERemainder(into - 0.5f * turn * follows, 0.5f * lap);
                        late = MathF.Min(late, after >= 0f ? after : TooSoon - after);
                    }
                    // The last one counts most.
                    off += late * (k == losses ? 2f : 1f);
                }
                if (off >= least - 1e-3f) continue;
                least = off;
                best = lap;
            }
            return best;
        }

        static int Turns(int defending, int attacking) => Math.Max(2, Math.Max(defending, attacking));

        // When the first flight of a side is to be at the middle of its first charge.
        internal float First(bool defends, float clock)
        {
            if (Count > 1) return Opens + FirstCharge;
            float sooner = 0.5f * MathF.Max(0f, Sooner - MakesUp * MathF.Max(0f, clock - Opens));
            return Opens + FirstCharge + (defends ? sooner : -sooner);
        }

        // In a small battle every flight keeps its turn, whoever else is still there: hurrying or dawdling a little, it meets
        // the enemy who has the same turn just as somebody is to fall. Once that one is gone it takes the turn of another.
        internal void KeepTime(List<DartFlight> side, List<DartFlight> foes, float clock, float seconds)
        {
            if (Count != 1) return;
            foreach (DartFlight flight in side)
            {
                if (flight.Task != FlightTask.Fights || flight.Count == 0) continue;
                float most = ChangesTurn;
                float off = Misses(flight, side, foes, clock);
                if (MathF.Abs(off) < InStep || float.IsPositiveInfinity(off))
                {
                    most = MakesUp;
                    off = MathF.IEEERemainder(flight.Plan.Middle - First(flight.Defends, clock), ovals[0].Follows);
                }
                flight.Plan.Middle -= Math.Clamp(off, -most * seconds, most * seconds);
            }
        }

        // By how much a flight is late for the nearest enemy that it can meet head-on. With another turn than that one it would
        // only ever pass it in the bends, where neither has the other before its guns. Infinity if its mates have them all.
        float Misses(DartFlight flight, List<DartFlight> side, List<DartFlight> foes, float clock)
        {
            float lap = ovals[0].LapSeconds, least = float.PositiveInfinity;
            float turn = flight.Plan.Middle - First(flight.Defends, clock);
            foreach (DartFlight foe in foes)
            {
                if (foe.Count == 0 || !(foe.Task is FlightTask.Fights or FlightTask.Joins)) continue;
                float late = MathF.IEEERemainder(turn - foe.Plan.Middle + First(foe.Defends, clock), lap);
                if (MathF.Abs(late) < MathF.Abs(least) && !IsTaken(flight, side, flight.Plan.Middle - late, lap)) least = late;
            }
            return least;
        }

        static bool IsTaken(DartFlight flight, List<DartFlight> side, float middle, float lap)
        {
            foreach (DartFlight mate in side)
            {
                if (mate == flight || mate.Count == 0 || !(mate.Task is FlightTask.Fights or FlightTask.Joins)) continue;
                if (MathF.Abs(MathF.IEEERemainder(middle - mate.Plan.Middle, lap)) < InStep) return true;
            }
            return false;
        }

        // The share of the flights that is to fight on an oval.
        internal float Share(int oval) => Count < 2 ? 1f : oval == 0 ? MainShare : 1f - MainShare;

        // Which of two ovals lies to the left of those who come this way, straight at the battle. Below zero if they don't.
        internal int OnTheLeft(Vector2 way)
        {
            if (Count < 2) return -1;
            ovals[0].At(0f, false, out _, out Vector2 first);
            ovals[1].At(0f, false, out _, out Vector2 second);
            if (Vector2.Dot(way, first) < HeadOn || Vector2.Dot(way, second) < HeadOn) return -1;
            var left = new Vector2(-way.Y, way.X);
            return Vector2.Dot(ovals[0].Middle - ovals[1].Middle, left) > 0f ? 0 : 1;
        }

        /// <summary>How far below the world the ovals of a battle reach, not looking further aside than this.</summary>
        internal float ReachBelow(float aside)
        {
            float below = 0f;
            for (int i = 0; i < Count; i++)
            {
                for (int k = 0; k < 2 * Around; k++)
                {
                    ovals[i].At(ovals[i].Lap * (k / 2) / Around, (k & 1) == 0, out Vector2 at, out _);
                    if (MathF.Abs(at.X) < aside) below = MathF.Max(below, -at.Y);
                }
            }
            return below;
        }

        // Where the orbit runs the way of the first charge, in sight of the map.
        internal float Exit(in FlightSpace space)
        {
            ovals[0].At(0f, true, out _, out Vector2 way);
            float best = 0f, most = float.NegativeInfinity;
            for (int k = 0; k < 36; k++)
            {
                float angle = 2f * MathF.PI * k / 36f;
                FlightPlanner.OnOrbit(space, angle, out Vector2 at, out float heading, out bool beyond, out float seen);
                if (seen < 0.6f || beyond && at.LengthSquared() < space.Clear * space.Clear) continue;
                float along = way.X * MathF.Cos(heading) + way.Y * MathF.Sin(heading) + 0.15f * Vector2.Dot(at, way);
                if (along <= most) continue;
                most = along;
                best = angle;
            }
            return best;
        }
    }
}
