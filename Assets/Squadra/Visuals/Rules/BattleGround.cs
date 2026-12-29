using System;
using System.Collections.Generic;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// Where a battle at a world is flown: how large its loops are and where they lie, whose turn it is to charge when, and
    /// how the turns are kept so that the last two flights meet as the battle ends.
    /// </summary>
    public sealed class BattleGround
    {
        // How near to the world the loops come.
        const float Near = 0.25f;

        // How far a battle may turn away from the way the attackers come, and in how many steps that is tried.
        const float MostTurned = 0.5f;
        const int Turnings = 5;

        // The more flights a side has, the larger are the loops and the faster they are flown. For how many each size is.
        static readonly (int Flights, float Radius, float Speed)[] Sizes =
        {
            (3, 0.92f, 1.85f), (5, 0.915f, 1.88f), (7, 0.96f, 1.95f), (9, 0.98f, 1.97f)
        };

        /// <summary>How many flights of a side the largest loops have room for, and the smallest ones.</summary>
        internal const int Most = 9;
        internal const int Few = 3;

        // How long after a battle has begun the first flights are to meet. That goes for later charges and the moments
        // when somebody falls as well: then they have each other right before their guns.
        const float FirstCharge = 0.17f;
        // Where both sides have one flight only, nobody else fills the time until it, so it may come a little later.
        const float FirstOfOne = 0.3f;

        // The attackers are this much sooner than the defenders at first, so that both sides meet a little nearer to the world
        // than the crossing: the attackers come from outside, and would have to dawdle to be there later.
        const float Sooner = 0.3f;

        // By how much a flight may be late for a turn, rather than wait for the next one: a long time where few fight. And how
        // much it makes up for in a second.
        const float MostLate = 0.6f;
        const float MakesUp = 0.12f;

        // One that is early falls back to its turn in about so many seconds, but by no more than this in a second. So those who
        // come in close together draw apart at once.
        const float FallsBackIn = 2.2f;
        const float FallsBack = 0.4f;

        // A flight only changes its turn if it is in time for the other one so many seconds sooner.
        const float WorthChanging = 1f;

        // Two flights are to meet for the last time this long before the end. For that everyone hurries or dawdles by this share
        // at most, but no longer in the last moment.
        const float MeetsLast = 0.07f;
        const float Hastens = 0.15f;
        const float Settled = 0.4f;

        // Once those two are the only ones, they may hurry and dawdle by more, and meet that much sooner if there is no other
        // way. In what steps that is tried, and how much worse it is to miss each other then than to meet beside the crossing.
        const float HurriesAlone = 0.3f;
        const float DawdlesAlone = 0.42f;
        const float MeetsSooner = 0.6f;
        const float TriesSooner = 0.1f;
        const float MissedBy = 5f;

        // Somebody who is to fall before the last one does so as the two meet. That may be so much sooner or later.
        const float LastFalls = 1.5f;
        const float SoonerFalls = 1f;
        const float LaterFalls = 1f;
        const float PerSecondSooner = 0.4f;
        const float PerSecondLater = 4f;

        // So long somebody of the last two may still fly on if he is to fall instead, while two others make for their place.
        const float FallsIn = 1f;

        // Which two that are: rather two of the same turn, as others would meet in a loop, rather those that it has been so far,
        // and rather full flights, for every Dart they lack. That counts as much as so many seconds they would miss each other
        // by, of which those that all can make up for until then count less.
        const float OtherTurn = 2f;
        const float StayTheSame = 1f;
        const float AreFew = 0.3f;
        const float MadeUp = 0.3f;

        // Only a fleet that comes this straight at a battle flies on into the charge as it is.
        internal const float HeadOn = 0.8f;

        const int Around = 24;

        BattleLoops loops;
        float first;            // when the first turn is
        float sooner;           // and how much sooner than the defenders the attackers are
        int leans;              // the branch of the first turn: 1 for the one that leans to the left of the way out
        DartFlight lastDefending, lastAttacking;
        readonly DartFlight[] holders = new DartFlight[Most];

        /// <summary>
        /// How many turns there are to charge, for as many flights of a side. In half a lap everyone has one, and none
        /// comes together with another one. None without a battle.
        /// </summary>
        internal int Turns { get; private set; }

        /// <summary>How many flights of a side the loops are large enough for.</summary>
        internal int Room { get; private set; }

        /// <summary>When the battle begins or has begun.</summary>
        internal float Opens { get; private set; }

        /// <summary>The loops as they were laid out.</summary>
        internal ref readonly BattleLoops Loops => ref loops;

        /// <summary>From one charge of a side to the next one.</summary>
        internal float Every => 0.5f * loops.LapSeconds / Turns;

        /// <summary>How much room a battle of so many flights needs.</summary>
        internal static int For(int defending, int attacking)
        {
            int most = Math.Max(defending, attacking);
            foreach ((int flights, _, _) in Sizes)
                if (flights >= most) return flights;
            return Most;
        }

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
        /// <param name="opens">When it begins.</param>
        internal void Lay(in FlightSpace space, float axis, float body, int defending, int attacking, float opens)
        {
            Room = For(defending, attacking);
            Turns = Math.Clamp(Math.Max(defending, attacking), 1, Room);
            Opens = opens;
            first = opens + (Turns == 1 ? FirstOfOne : FirstCharge);
            sooner = Sooner;
            lastDefending = lastAttacking = null;
            // It turns away from the counts below the world as far as that helps.
            float up = MathF.Cos(axis) >= 0f ? 1f : -1f;
            float least = float.PositiveInfinity, best = axis;
            for (int i = 0; i <= Turnings && least > 0f; i++)
            {
                float turned = axis + up * MostTurned * i / Turnings;
                Lay(turned, body);
                float over = FlightPlanner.OverCounts(space, loops);
                if (over >= least) continue;
                least = over;
                best = turned;
            }
            Lay(best, body);
        }

        void Lay(float axis, float body)
        {
            foreach ((int flights, float radius, float speed) in Sizes)
            {
                if (flights != Room) continue;
                var outward = new Vector2(MathF.Cos(axis), MathF.Sin(axis));
                loops = new BattleLoops((body + Near + 0.5f * BattleLoops.Apart + radius) * outward, outward, radius, speed, outward.X >= 0f);
            }
        }

        /// <summary>
        /// Which branch the first charge is on: 1 for the one that leans to the left of the way out, or 0. The next flight
        /// always takes the other one, and so does everyone the next time. To be chosen before anybody has a turn.
        /// </summary>
        internal int Begins { get => leans; set => leans = value & 1; }

        // On which branch a charge is, counted from the first one of the battle, and whose turn it is.
        bool Leans(int charge) => ((TurnOf(charge) + Rounds(charge) + leans) & 1) != 0;

        int TurnOf(int charge) => charge - Turns * Rounds(charge);

        int Rounds(int charge) => (int)MathF.Floor((float)charge / Turns);

        // When a side makes its first charge.
        internal float First(bool defends) => first + (defends ? 0.5f : -0.5f) * sooner;

        /// <summary>
        /// The loops as a flight flies them that makes its first charge at a time. Where only a few fight, nobody has to keep to
        /// a line of its own.
        /// </summary>
        internal BattleLoops LoopsFor(float middle, bool mirrored, float line = 0f) => loops.For(middle - Opens, mirrored, Room == Few ? 0f : line);

        /// <summary>
        /// The next charge that a flight can take, the first one there is at a time or after it. Those of both sides count from
        /// the same moment, so that they meet head-on, by turns on the one branch and the other, and the first ones to be free
        /// come first, so that they charge in waves.
        /// </summary>
        /// <param name="branch">As in <see cref="Begins"/>, or -1 for either.</param>
        /// <param name="turn">Whose turn it is, or -1 if there is no room left and it goes between two others.</param>
        internal float Turn(List<DartFlight> side, DartFlight flight, float from, int branch, out int turn, out bool mirrored)
        {
            float start = First(flight.Defends), every = Every;
            int next = (int)MathF.Ceiling((from - MathF.Min(MostLate, 0.5f * every) - start) / every);
            for (int i = next; i < next + 2 * Turns; i++)
            {
                mirrored = Leans(i);
                turn = TurnOf(i);
                if ((branch < 0 || mirrored == (branch > 0)) && IsFree(side, flight, turn)) return MathF.Max(from, start + i * every);
            }
            // Between two others, and not together with somebody else who has no turn either.
            turn = -1;
            float middle = 0f;
            mirrored = false;
            for (int i = next; i < next + 4 * Turns; i++)
            {
                mirrored = Leans(i);
                middle = start + (i + 1) * every;
                if ((branch < 0 || mirrored == (branch > 0)) && IsBetween(side, flight, middle, mirrored)) break;
            }
            return middle;
        }

        // Whether none of those without a turn makes this charge.
        bool IsBetween(List<DartFlight> side, DartFlight flight, float middle, bool mirrored)
        {
            float charges = Charges(middle, mirrored);
            foreach (DartFlight mate in side)
            {
                if (mate == flight || mate.Count == 0 || mate.Plan.Turn >= 0 || !(mate.Task is FlightTask.Joins or FlightTask.Fights)) continue;
                if (MathF.Abs(MathF.IEEERemainder(Charges(mate) - charges, loops.LapSeconds)) < 0.5f * Every) return false;
            }
            return true;
        }

        static bool IsFree(List<DartFlight> side, DartFlight flight, int turn)
        {
            DartFlight holder = Holder(side, turn);
            return holder == null || holder == flight;
        }

        /// <summary>
        /// Has every flight keep its turn, whoever else is still there, and all turns come a little sooner or later, so that the
        /// last charge of the battle is that of two flights that are still there.
        /// </summary>
        internal void KeepTime(List<DartFlight> defending, List<DartFlight> attacking, List<float>[] falls, float clock, float ends, float seconds)
        {
            if (Turns == 0) return;
            float by = 0f;
            if (clock > first && !float.IsPositiveInfinity(ends))
            {
                by = Hurries(defending, attacking, clock, ends) * seconds;
                if (lastDefending != null && Other(defending, lastDefending) != null && Other(attacking, lastAttacking) != null
                    && (IsAlone(lastDefending, defending) || IsAlone(lastAttacking, attacking)))
                {
                    // One more flight keeps its turn meanwhile.
                    MeetAlone(falls, clock, ends, seconds);
                    Keep(defending, 0f, seconds, lastDefending);
                    Keep(attacking, 0f, seconds, lastAttacking);
                    return;
                }
            }
            first -= by;
            if (clock > Opens) sooner = MathF.Max(0f, sooner - MakesUp * seconds);
            Keep(defending, by, seconds);
            Keep(attacking, by, seconds);
        }

        // Who has each turn, for all of a side at once.
        void Hold(List<DartFlight> side)
        {
            Array.Clear(holders, 0, Turns);
            for (int i = side.Count - 1; i >= 0; i--)
            {
                DartFlight flight = side[i];
                int turn = flight.Plan.Turn;
                if (turn >= 0 && turn < Turns && flight.Count > 0 && flight.Task is FlightTask.Joins or FlightTask.Fights) holders[turn] = flight;
            }
        }

        void Keep(List<DartFlight> side, float all, float seconds, DartFlight but = null)
        {
            Hold(side);
            foreach (DartFlight flight in side)
            {
                if (flight == but || flight.Count == 0 || !(flight.Task is FlightTask.Joins or FlightTask.Fights)) continue;
                ref FlightPlan plan = ref flight.Plan;
                float by = all;
                if (flight.Joins != null)
                {
                    // It keeps up with the one it is on its way to, which may still be looking for its own turn.
                    float late = MathF.IEEERemainder(Charges(flight) - all - Charges(flight.Joins), loops.LapSeconds);
                    late -= MathF.CopySign(BattleOrders.Close, late);
                    by += Math.Clamp(late, -FallsBack * seconds, MakesUp * seconds);
                }
                else if (Retake(side, flight, all))
                {
                    float late = Late(flight, plan.Turn, all);
                    plan.Early = -late;
                    by += late > 0f ? MathF.Min(late, MakesUp * seconds) : MathF.Max(late / FallsBackIn, -FallsBack) * seconds;
                }
                Shift(flight, by, seconds);
            }
        }

        // How many seconds a flight is late for a turn, or early if it is below zero. A turn comes on the one branch and half a lap
        // later on the other one.
        float Late(DartFlight flight, int turn, float all)
        {
            ref FlightPlan plan = ref flight.Plan;
            int charge = turn + (plan.Mirrored == Leans(turn) ? 0 : Turns);
            return MathF.IEEERemainder(plan.Middle - all - First(flight.Defends) - charge * Every, loops.LapSeconds);
        }

        // How long it takes a flight about to be in time for a turn.
        float Takes(DartFlight flight, int turn, float all)
        {
            float late = Late(flight, turn, all);
            return late > 0f ? late / MakesUp : -late / FallsBack;
        }

        // A flight that is far off its turn, or has none, takes one that it is nearer to: a free one, or it changes with whoever has
        // it if both together are better off. False if it still has none.
        bool Retake(List<DartFlight> side, DartFlight flight, float all)
        {
            ref FlightPlan plan = ref flight.Plan;
            float now = plan.Turn < 0 ? float.PositiveInfinity : Takes(flight, plan.Turn, all), least = now - WorthChanging;
            if (least <= 0f) return true;
            int best = -1;
            DartFlight with = null;
            for (int turn = 0; turn < Turns; turn++)
            {
                if (turn == plan.Turn) continue;
                float takes = Takes(flight, turn, all);
                if (takes >= least) continue;
                DartFlight mate = holders[turn];
                if (mate != null)
                {
                    if (plan.Turn < 0) continue;
                    takes += Takes(mate, plan.Turn, all) - Takes(mate, turn, all);
                    if (takes >= least) continue;
                }
                least = takes;
                best = turn;
                with = mate;
            }
            if (best < 0) return plan.Turn >= 0;
            if (with != null) with.Plan.Turn = plan.Turn;
            plan.Turn = best;
            Hold(side);
            return true;
        }

        static DartFlight Holder(List<DartFlight> side, int turn)
        {
            foreach (DartFlight flight in side)
                if (flight.Count > 0 && flight.Task is FlightTask.Joins or FlightTask.Fights && flight.Plan.Turn == turn) return flight;
            return null;
        }

        // The last two need not keep any turn: each hurries or dawdles by itself, so that they meet as the battle ends, and if
        // they can at the crossing, both on the one branch or both on the other.
        void MeetAlone(List<float>[] falls, float clock, float ends, float seconds)
        {
            float least = float.PositiveInfinity, ours = 0f, theirs = 0f, last = ends - MeetsLast - clock;
            for (float sooner = 0f; sooner <= MeetsSooner && last - sooner > Settled; sooner += TriesSooner)
                Meet(clock, last - sooner, 2f * sooner, ref least, ref ours, ref theirs);
            // If somebody is to fall before that, they meet then as well, or a little sooner or later.
            float next = MathF.Min(Next(falls[0], ends), Next(falls[1], ends)) - clock, half = 0.5f * loops.LapSeconds;
            if (next > Settled && next < float.PositiveInfinity)
            {
                least = float.PositiveInfinity;
                for (float off = -SoonerFalls; off <= LaterFalls; off += TriesSooner)
                {
                    float left = next + off;
                    if (left <= Settled) continue;
                    // Once they have met they have so long for the next half laps.
                    for (int halves = 1; halves <= 3; halves++)
                    {
                        float share = halves * half / (last - left) - 1f, much = Alone(share);
                        float against = (off < 0f ? -PerSecondSooner : PerSecondLater) * off + 2f * much * much + MissedBy * (last - left) * MathF.Abs(share - much);
                        Meet(clock, left, against, ref least, ref ours, ref theirs);
                    }
                }
            }
            Shift(lastDefending, ours * seconds, seconds);
            Shift(lastAttacking, theirs * seconds, seconds);
        }

        // The first loss that is not one of the last ones, which fall as the last two meet.
        static float Next(List<float> falls, float ends)
        {
            foreach (float at in falls)
                if (at < ends - LastFalls) return at;
            return float.PositiveInfinity;
        }

        // How the last two get to the crossing together in so many seconds, if that is easier than what has been found so far.
        void Meet(float clock, float left, float against, ref float least, ref float ours, ref float theirs)
        {
            float time = left - Settled;
            for (int branch = 0; branch < 2; branch++)
            {
                float at = clock + left + 0.5f * branch * loops.LapSeconds;
                float one = MathF.IEEERemainder(Charges(lastDefending) - at, loops.LapSeconds) / time;
                float other = MathF.IEEERemainder(Charges(lastAttacking) - at, loops.LapSeconds) / time;
                // What the one can't make up for the other one does.
                float byOne = Alone(one), byOther = Alone(other + one - byOne);
                byOne = Alone(one + other - byOther);
                float misses = against + byOne * byOne + byOther * byOther
                    + time * (MissedBy * MathF.Abs(one - byOne + other - byOther) + MathF.Abs(one - byOne - other + byOther));
                if (misses >= least) continue;
                least = misses;
                ours = byOne;
                theirs = byOther;
            }
        }

        // Whether two others could still meet as the battle ends if those two were gone soon. As long as more than two are left on
        // a side they can't hurry on by themselves.
        internal bool OthersMeet(List<DartFlight> defending, List<DartFlight> attacking, float clock, float ends)
        {
            DartFlight ours = Other(defending, lastDefending), theirs = Other(attacking, lastAttacking);
            float left = ends - MeetsLast - clock, time = left - Settled - FallsIn;
            if (ours == null || theirs == null || time <= 0f) return false;
            float half = 0.5f * loops.LapSeconds, late = MathF.IEEERemainder(0.5f * (Charges(ours) + Charges(theirs)) - clock - left, half);
            return InTime(late, time) || InTime(late - MathF.CopySign(half, late), time);
        }

        // Whether two can make up for so much together, by hurrying or by dawdling.
        static bool InTime(float late, float time) => late <= HurriesAlone * time && late >= -DawdlesAlone * time;

        // The one flight that is left of a side besides the one that is to meet the enemy last, or that one if it is alone. Null if
        // there are more.
        static DartFlight Other(List<DartFlight> side, DartFlight last)
        {
            DartFlight other = null;
            foreach (DartFlight flight in side)
            {
                if (flight == last || flight.Count == 0 || !(flight.Task is FlightTask.Fights or FlightTask.Joins)) continue;
                if (other != null) return null;
                other = flight;
            }
            return other ?? last;
        }

        static float Alone(float share) => Math.Clamp(share, -DawdlesAlone, HurriesAlone);

        static void Shift(DartFlight flight, float by, float seconds)
        {
            ref FlightPlan plan = ref flight.Plan;
            plan.Hurries = by / seconds;
            plan.Middle -= by;
            plan.Due -= by;
        }

        // By which share everyone is to hurry, or to dawdle if it is below zero.
        float Hurries(List<DartFlight> defending, List<DartFlight> attacking, float clock, float ends)
        {
            float left = ends - MeetsLast - clock, least = float.PositiveInfinity, late = 0f;
            DartFlight one = null, other = null;
            foreach (DartFlight ours in defending)
            {
                if (ours.Count == 0 || !(ours.Task is FlightTask.Fights or FlightTask.Joins)) continue;
                float charges = Charges(ours), early = MathF.Abs(ours.Plan.Early) + AreFew * Math.Max(0, WorldFlights.Scraps + 1 - ours.Count);
                foreach (DartFlight theirs in attacking)
                {
                    if (theirs.Count == 0 || !(theirs.Task is FlightTask.Fights or FlightTask.Joins)) continue;
                    // Most are out of the question before it is known when they meet.
                    float before = early + MathF.Abs(theirs.Plan.Early) + (ours.Plan.Turn == theirs.Plan.Turn ? 0f : OtherTurn)
                        + AreFew * Math.Max(0, WorldFlights.Scraps + 1 - theirs.Count);
                    if (before - StayTheSame - 1e-3f >= least) continue;
                    // They pass each other every half lap, wherever they are on the loops.
                    float meet = 0.5f * (charges + Charges(theirs));
                    float off = MathF.IEEERemainder(meet - clock - left, 0.5f * loops.LapSeconds);
                    float against = MathF.Abs(ours.Plan.Early) + MathF.Abs(theirs.Plan.Early)
                        + MadeUp * MathF.Abs(off) + MathF.Max(0f, MathF.Abs(off) - Hastens * MathF.Max(0f, left - Settled))
                        + (ours.Plan.Turn == theirs.Plan.Turn ? 0f : OtherTurn)
                        + AreFew * (Math.Max(0, WorldFlights.Scraps + 1 - ours.Count) + Math.Max(0, WorldFlights.Scraps + 1 - theirs.Count))
                        - (ours == lastDefending && theirs == lastAttacking ? StayTheSame : 0f);
                    if (against >= least) continue;
                    least = against;
                    late = off;
                    one = ours;
                    other = theirs;
                }
            }
            lastDefending = one;
            lastAttacking = other;
            if (one == null || left < Settled) return 0f;
            return Math.Clamp(late / (left - Settled + 0.1f), -Hastens, Hastens);
        }

        /// <summary>
        /// When two flights of both sides next pass each other head-on, or have done so: the time nearest to a moment. Infinity
        /// if nobody does. Two who go round the loops the one way and the other meet every half lap, wherever that is.
        /// </summary>
        internal float Meets(List<DartFlight> defending, List<DartFlight> attacking, float at)
        {
            float best = float.PositiveInfinity, half = 0.5f * loops.LapSeconds;
            if (Turns == 0) return best;
            foreach (DartFlight ours in defending)
            {
                if (ours.Count == 0 || !(ours.Task is FlightTask.Fights or FlightTask.Joins)) continue;
                foreach (DartFlight theirs in attacking)
                {
                    if (theirs.Count == 0 || !(theirs.Task is FlightTask.Fights or FlightTask.Joins)) continue;
                    float meet = 0.5f * (Charges(ours) + Charges(theirs));
                    meet += half * MathF.Round((at - meet) / half);
                    // Neither is there before its first charge.
                    float first = MathF.Max(ours.Plan.Middle, theirs.Plan.Middle);
                    if (meet < first - Settled) meet += half * MathF.Ceiling((first - Settled - meet) / half);
                    if (MathF.Abs(meet - at) < MathF.Abs(best - at)) best = meet;
                }
            }
            return best;
        }

        // When a flight makes the charge on the branch that leans to the right.
        internal float Charges(DartFlight flight) => Charges(flight.Plan.Middle, flight.Plan.Mirrored);

        float Charges(float middle, bool mirrored) => middle + (mirrored ? 0.5f * loops.LapSeconds : 0f);

        /// <summary>Whether no other flight of its side fights any more.</summary>
        internal static bool IsAlone(DartFlight flight, List<DartFlight> side)
        {
            foreach (DartFlight mate in side)
                if (mate != flight && mate.Count > 0 && mate.Task is FlightTask.Fights or FlightTask.Joins) return false;
            return true;
        }

        /// <summary>Whether a flight is one of the two that are to meet as the battle ends.</summary>
        internal bool IsLast(DartFlight flight) => flight == lastDefending || flight == lastAttacking;

        /// <summary>Whether a flight is in the loop to the left of the way out from the world.</summary>
        internal bool IsLeft(DartFlight flight) => loops.Outward.X * (flight.Position.Y - loops.Middle.Y) > loops.Outward.Y * (flight.Position.X - loops.Middle.X);

        // Whether a fleet that comes this way flies straight at the battle.
        internal bool Faces(Vector2 way) => Turns > 0 && Vector2.Dot(way, loops.Outward) < -HeadOn;

        /// <summary>How far below the world the loops of a battle reach, not looking further aside than this.</summary>
        internal float ReachBelow(float aside)
        {
            if (Turns == 0) return 0f;
            float below = 0f;
            for (int k = 0; k < 4 * Around; k++)
            {
                // Twice round, as they turn meanwhile.
                loops.At(loops.Lap * (k / 2) / Around, (k & 1) == 0, out Vector2 at, out _);
                if (MathF.Abs(at.X) < aside) below = MathF.Max(below, -at.Y);
            }
            return below;
        }

        // Where the orbit runs the way of the first charge, in sight of the map.
        internal float Exit(in FlightSpace space)
        {
            Vector2 way = loops.Outward;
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
