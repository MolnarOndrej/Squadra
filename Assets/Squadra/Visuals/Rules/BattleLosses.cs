using System;
using System.Collections.Generic;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// Who falls in a battle, and by whose bolt. A battle only says how many fall and when, which is known a moment ahead.
    /// So the one to fall is marked in time, together with an enemy that has it before its guns, and that one fires so
    /// that its bolt gets there just as the other falls. Nobody falls without a shot: a loss that nobody can fire for yet
    /// waits, those at the end may come early, and whoever is left then falls to a last salvo. Nothing here decides the
    /// battle.
    /// </summary>
    public sealed class BattleLosses
    {
        /// <summary>
        /// For how long ahead the losses of the battle have to be known. Where few fight, the flights are timed long before so
        /// that they pass each other when somebody falls.
        /// </summary>
        public const float Foresees = 4.5f;

        /// <summary>
        /// Whether a loss that is so many seconds away, after so many others, still has to be known. Those of the next moments are
        /// always, but of the later ones only a few.
        /// </summary>
        public static bool Foresee(float due, int others) => due < Looks || due < Foresees && others < Enough;

        // For the losses that are this near somebody is looked for. So many are enough to time the flights by.
        const float Looks = Settles + Endgame;
        const int Enough = 8;

        // How long before somebody falls it is settled who.
        const float Settles = 0.36f;

        // A mark that somebody can hit this well, for its flight, needs no better one.
        const float GoodShot = 0.25f;

        // Each Dart more in its flight speaks this much against one, so that rather one flight is finished than two are worn
        // down. In a small battle it is the other way round: the flights keep meeting by turns until the end.
        const float Finishes = 0.75f;
        const float EvensOut = 0.5f;

        // A flight this near an enemy is in the fight. One that has it before its nose counts as this much nearer.
        const float InReach = 1.4f;
        const float Unaimed = 0.8f;

        // None of its Darts is further than this from the leader of a flight.
        internal const float Trails = 1.5f;

        // How much sooner or later than wanted a hull may fall, so that it falls to a shot, in the order in which that is tried,
        // and what speaks against each of them. But no hull falls sooner than this before its Dart in the battle does.
        const float Soon = 0.54f;

        // In a small battle hardly anyone is to be hit between two meetings. A hull that is to fall later than this after one, and
        // before the next, falls in passing: up to so long before the two meet, but no sooner than this altogether.
        const float MeetsAfter = 0.2f;
        const float InPassing = 0.4f;
        const float MuchTooSoon = 1.3f;
        const float Close = 0.02f;
        static readonly float[] Off = { 0f, -0.09f, 0.09f, -0.18f, 0.18f, -0.27f, 0.27f };
        const float PerSecondOff = 1.5f;

        // The two flights that are to meet as the battle ends are only hit if it is this pressing: a moment after somebody was
        // to fall nobody else could be hit.
        const float NoChoice = 1.5f;

        // Those of the last seconds may fall so much sooner, for there is no later for them. The very last ones are to, by this
        // much, so that there is time to wait until somebody has them before its guns.
        const float Endgame = 1.5f;
        const float Early = 1f;

        // In the last moments nearly any shot will do, more and more so. This long before the end everyone who still has to fall
        // is fired at. This long before it the last one falls.
        const float Presses = 0.75f;
        const float PressesHard = 0.45f;
        const float LastCall = 0.25f;
        const float InTime = 0.03f;
        const float Quickest = 0.05f;

        // The last one of a side that is to fall is worth waiting for until then, if somebody is going to have it well before its
        // guns. In what steps it is tried when.
        const float Waits = 0.06f;

        // Then even those are fired at who look out from behind the world, up to this share of the way to its outline.
        const float Rim = 0.78f;

        // Nor do more than this many fall ahead of the battle, and one more for each so many a side has begun with: whoever
        // counts them sees how it stands.
        const int Ahead = 1;
        const int OneMoreFor = 20;

        // How long after a shot that kills a Dart may fire the next one.
        const float Reloads = 0.2f;

        // One that moves faster than this to the side, to its seat in a flight, doesn't fire.
        const float MovesOver = 0.5f;

        // In the last salvo there may be nobody else, but anybody within so many units is better than one that has just fired.
        const float JustFired = 10f;

        // The last ones of both sides fire at each other together: their bolts leave within so many seconds. In what steps it is
        // tried when the second one gets there, and how much later than the first that may be.
        const float Together = 0.08f;
        const float Tries = 0.06f;
        const float LaterAtMost = 0.3f;

        // So many losses the flights are told of beforehand.
        const int Told = 3;

        // For so many it looks for somebody in one frame, for the next ones first.
        const int LooksAtOnce = 4;

        // How often it is tried to find somebody who can be shot down.
        const float AsksEvery = 0.045f;

        // A side of more than this many looks at a part of its flights only each time, one part after another. It has
        // enough of them to lose, and to look at everyone takes too long.
        const int Many = 64;

        struct Mark
        {
            public float Due;       // when the battle has somebody fall
            public float Falls;     // and when somebody does
            public float Fires;
            public FlownDart Target;
            public FlownDart Gun;
            public bool Fired;
            public bool Agreed;     // it fires together with the one it is fired at by
            public float Asks;      // when it is worth looking for somebody again
        }

        readonly WorldFlights flights;
        readonly List<Mark> defending = new List<Mark>();
        readonly List<Mark> attacking = new List<Mark>();
        readonly List<float> marked = new List<float>();     // when those fall who are marked already, in order
        readonly int[] most = new int[2];                    // how many a side has had in this battle
        readonly bool[] comes = new bool[2];                 // whether a fair shot at the last one of a side is still to come
        readonly float[] looked = new float[2];              // and when that was found out
        int parts = 1, part;

        internal BattleLosses(WorldFlights flights) => this.flights = flights;

        List<Mark> Marks(bool defends) => defends ? defending : attacking;

        /// <summary>Forgets what is to come: the battle is over.</summary>
        public void Clear()
        {
            defending.Clear();
            attacking.Clear();
            most[0] = most[1] = 0;
            comes[0] = comes[1] = false;
            looked[0] = looked[1] = 0f;
            foreach (List<float> falls in flights.Falls) falls.Clear();
        }

        /// <summary>
        /// Settles who falls next on a side: for those who should have fallen already, and for every loss that is near. The
        /// flights are timed by those further off, up to <see cref="Foresees"/>. To be told anew all the time: when it turns
        /// out otherwise, as when another fleet joins, whoever has not been fired at is let off.
        /// </summary>
        /// <param name="owed">
        /// How many have yet to fall although the battle has gone on without them, or below zero how many have fallen already.
        /// </param>
        /// <param name="falls">In how many seconds the next ones fall, one after another.</param>
        public void Expect(bool defends, int owed, List<float> falls)
        {
            List<Mark> marks = Marks(defends);
            // Whoever has fallen too soon may be the only one for now. But a bolt on its way can't be called back.
            int near = 0;
            while (near < falls.Count && falls[near] < Looks) near++;
            int count = Math.Max(0, owed + near);
            for (int i = marks.Count - 1; i >= 0 && marks.Count > count; i--)
                if (!marks[i].Fired) marks.RemoveAt(i);
            count = Math.Max(count, marks.Count);
            // Where nobody could be found for one, nobody is looked for a moment later for another that leaves no more time.
            float from = float.PositiveInfinity, to = float.NegativeInfinity;
            int darts = flights.Darts(defends), side = defends ? 0 : 1;
            parts = 1 + 2 * ((darts - 1) / Many);
            most[side] = Math.Max(most[side], darts);
            int ahead = Ahead + most[side] / OneMoreFor;
            if (flights.Lasts > Early) comes[side] = false;
            else if (MathF.Abs(flights.Clock - looked[side]) >= AsksEvery)
            {
                looked[side] = flights.Clock;
                comes[side] = Unshot(defends, true) == 1 && Comes(defends);
            }
            bool counted = false;
            int looks = 0;
            for (int i = 0; i < count; i++)
            {
                if (i == marks.Count) marks.Add(new Mark { Due = i < owed ? flights.Clock : flights.Clock + falls[i - owed] });
                Mark mark = marks[i];
                if (mark.Fired) continue;
                float due = i < owed ? MathF.Min(mark.Due, flights.Clock) : flights.Clock + falls[i - owed];
                mark.Due = due;
                bool had = mark.Target != null;
                if (had && !CanBeHit(mark.Target, defends)) mark = new Mark { Due = due };
                if (!StillGood(ref mark, defends))
                {
                    counted &= !had;
                    mark.Gun = mark.Target = null;
                    mark.Agreed = false;
                    marks[i] = mark;
                    if (flights.Clock >= mark.Asks && looks < LooksAtOnce)
                    {
                        mark.Asks = flights.Clock + AsksEvery;
                        if (!counted) Count(marks);
                        counted = true;
                        float earliest = MathF.Max(Earliest(owed + ahead, falls), due - MaySoon(mark));
                        float latest = flights.Clock + Time;
                        if (earliest < latest && (earliest < from || latest > to))
                        {
                            Choose(defends, earliest, ref mark);
                            looks++;
                        }
                        if (mark.Target != null)
                        {
                            mark.Target.Marked = mark.Gun.Aims = true;
                            Count(mark.Falls);
                        }
                        else
                        {
                            from = MathF.Min(from, earliest);
                            to = MathF.Max(to, latest);
                        }
                    }
                }
                marks[i] = mark;
            }
            Tell(marks, side, owed, falls);
        }

        // Tells the flights when somebody is to fall for whom nobody has been found yet.
        void Tell(List<Mark> marks, int side, int owed, List<float> falls)
        {
            List<float> open = flights.Falls[side];
            open.Clear();
            for (int i = 0; i < owed + falls.Count && open.Count < Told; i++)
                if (i >= marks.Count || marks[i].Target == null) open.Add(flights.Clock + (i < owed ? 0f : falls[i - owed]));
        }

        // How long a bolt that is settled now may take at most until it gets there.
        float Time => MathF.Min(Settles, flights.Lasts - InTime);

        /// <summary>The next bolt that has to leave now, or false if none has to.</summary>
        /// <param name="within">How many seconds from now still count as now.</param>
        public bool Fires(float within, out BattleShot shot)
        {
            if (Fires(true, within, out shot) || Fires(false, within, out shot)) return true;
            // On both sides at the same moment, so that nobody is gone before it has fired.
            return flights.Lasts <= LastCall && (LastSalvo(true, out shot) || LastSalvo(false, out shot));
        }

        bool Fires(bool falls, float within, out BattleShot shot)
        {
            shot = default;
            List<Mark> marks = Marks(falls);
            for (int i = 0; i < marks.Count; i++)
            {
                Mark mark = marks[i];
                if (mark.Fired || mark.Gun == null) continue;
                if (!mark.Agreed && (mark.Fires > flights.Clock + within || !MayFall(falls, mark))) continue;
                shot = Fire(marks, i, falls);
                return true;
            }
            return false;
        }

        BattleShot Fire(List<Mark> marks, int index, bool falls)
        {
            Mark mark = marks[index];
            float takes = MathF.Max(1e-3f, mark.Falls - flights.Clock);
            Vector2 there = mark.Target.Soon(takes);
            mark.Fired = true;
            mark.Gun.Loaded = flights.Clock + Reloads;
            marks[index] = mark;
            return new BattleShot { Gun = mark.Gun, Target = mark.Target, Aim = there, Takes = takes, Defends = !falls, Kills = true };
        }

        // Whoever still has to fall when the battle is about to end is fired at by whoever is in the best place for it.
        bool LastSalvo(bool falls, out BattleShot shot)
        {
            shot = default;
            float outline = Rim * flights.Space.Clear;
            List<Mark> marks = Marks(falls);
            for (int i = 0; i < marks.Count; i++)
            {
                Mark mark = marks[i];
                if (mark.Fired) continue;
                float least = float.PositiveInfinity;
                foreach (DartFlight flight in flights.Side(falls))
                {
                    foreach (FlownDart dart in flight.Members)
                    {
                        if (!CanBeHit(dart, falls, outline) || mark.Target != dart && Marked(dart)) continue;
                        foreach (DartFlight foes in flights.Side(!falls))
                        {
                            foreach (FlownDart gun in foes.Members)
                            {
                                if (!gun.Here || !BattleAim.Reaches(gun, dart, dart.Pilot.Position, outline)) continue;
                                float cost = BattleAim.AtOnce(gun, dart, out float takes) + (flights.Clock < gun.Loaded ? JustFired : 0f);
                                if (cost >= least) continue;
                                least = cost;
                                mark.Target = dart;
                                mark.Gun = gun;
                                mark.Falls = flights.Clock + MathF.Max(Quickest, MathF.Min(takes, flights.Lasts - InTime));
                            }
                        }
                    }
                }
                if (float.IsPositiveInfinity(least)) continue;
                mark.Target.Marked = true;
                marks[i] = mark;
                shot = Fire(marks, i, falls);
                return true;
            }
            return false;
        }

        // Nobody takes out the last one of a side as long as it is needed to shoot down others. If one is left for it, both
        // fire together.
        bool MayFall(bool defends, in Mark mark)
        {
            if (!IsLastGun(defends, mark.Falls, mark.Target)) return true;
            int needed = Unshot(!defends, true);
            if (needed != 1) return needed == 0;
            List<Mark> foes = Marks(!defends);
            for (int i = 0; i < foes.Count; i++)
            {
                Mark answer = foes[i];
                if (answer.Gun != mark.Target || answer.Fired || answer.Fires > flights.Clock + Together || answer.Falls <= flights.Clock) continue;
                answer.Agreed = true;
                foes[i] = answer;
                return true;
            }
            return false;
        }

        // Whether nobody of a side but this one is left at a moment.
        bool IsLastGun(bool defends, float at, FlownDart but)
        {
            int left = flights.Darts(defends);
            foreach (Mark mark in Marks(defends))
                if (mark.Target != null && mark.Target != but && (mark.Fired || mark.Falls <= at)) left--;
            return left <= 1;
        }

        // For how many of those of a side who are still to fall in this battle nobody has fired yet, or nobody is going to.
        int Unshot(bool defends, bool yet)
        {
            int left = flights.Darts(defends) - flights.Survivors(defends);
            foreach (Mark mark in Marks(defends))
                if (mark.Target != null && (mark.Fired || !yet)) left--;
            return Math.Max(0, left);
        }

        /// <summary>In how many seconds a Dart fires at one who is to fall, or infinity.</summary>
        public float FiresIn(FlownDart gun)
        {
            // Most have never been asked to, and this is asked of everyone in every frame.
            if (!gun.Aims) return float.PositiveInfinity;
            foreach (Mark mark in defending)
                if (mark.Gun == gun && !mark.Fired) return mark.Fires - flights.Clock;
            foreach (Mark mark in attacking)
                if (mark.Gun == gun && !mark.Fired) return mark.Fires - flights.Clock;
            gun.Aims = false;
            return float.PositiveInfinity;
        }

        /// <summary>
        /// Who falls now: the one a bolt has just got to. Null if nobody does, as a shot is still on its way or has yet to be
        /// fired. Once there is no more time for one, as when the battle has ended in the middle of a long frame, it is one who
        /// has been fired at, was just struck, is out of sight beyond the world or is near an enemy.
        /// </summary>
        /// <param name="owed">How many should have fallen but have not, or below zero how many have fallen too soon.</param>
        /// <param name="struck">Who was struck last by a shot that was not meant to kill, or 0.</param>
        /// <param name="within">How many seconds from now still count as now.</param>
        /// <param name="wait">Whether there is still time for them.</param>
        public FlownDart Fallen(bool defends, int owed, int struck, float within, bool wait)
        {
            List<Mark> marks = Marks(defends);
            for (int i = 0; i < marks.Count; i++)
            {
                Mark mark = marks[i];
                bool hit = mark.Fired && mark.Falls <= flights.Clock + within;
                if (!hit && (wait || !mark.Fired || owed <= 0)) continue;
                if (mark.Target != null && mark.Target.Here && mark.Target.Flight != null && mark.Target.Flight.Defends == defends)
                {
                    Remove(marks, i);
                    return mark.Target;
                }
                // It is gone otherwise, so somebody else has to be found.
                marks[i] = new Mark { Due = mark.Due };
            }
            if (wait || owed <= 0) return null;
            if (marks.Count > 0) marks.RemoveAt(0);
            return Any(defends, struck);
        }

        // Those before it take the later turns.
        static void Remove(List<Mark> marks, int index)
        {
            for (int i = index; i > 0; i--)
            {
                Mark mark = marks[i - 1];
                mark.Due = marks[i].Due;
                marks[i] = mark;
            }
            marks.RemoveAt(0);
        }

        // Rather one of the smallest flight there is in the fight, so that one flight is finished before the next.
        FlownDart Any(bool defends, int struck)
        {
            List<DartFlight> side = flights.Side(defends);
            foreach (DartFlight flight in side)
            {
                foreach (FlownDart dart in flight.Members)
                    if (dart.Here && dart.Id == struck) return dart;
            }
            foreach (DartFlight flight in side)
            {
                foreach (FlownDart dart in flight.Members)
                    if (dart.Here && dart.Beyond && !BattleAim.InSight(dart.Pilot.Position, flights.Space.Clear)) return dart;
            }

            FlownDart best = null;
            float least = float.PositiveInfinity;
            // Most often it is one of the smallest flights, so that the others need no closer look.
            for (int size = 1; size <= FlightSeats.Most; size++)
            {
                foreach (DartFlight flight in side)
                {
                    if (Math.Min(flight.Count, FlightSeats.Most) != size) continue;
                    float cost = Against(flight);
                    if (cost >= least) continue;
                    foreach (FlownDart dart in flight.Members)
                    {
                        if (!dart.Here) continue;
                        float apart = Threatened(flights.Side(!defends), dart.Pilot.Position, least - cost);
                        float all = cost + apart + (apart > InReach || dart.Beyond ? 10f : 0f) + (Marked(dart) ? 5f : 0f);
                        if (all >= least) continue;
                        least = all;
                        best = dart;
                    }
                }
            }
            return best;
        }

        // What speaks against losing somebody of a flight.
        float Against(DartFlight flight)
        {
            return (flights.Small ? -EvensOut : Finishes) * flight.Count + flights.Spares(flight);
        }

        // Whoever is in sight can be hit, also one that waits in the orbit, is only just coming or is on its way home. Beside the
        // outline of the world that goes for those beyond it too.
        bool CanBeHit(FlownDart dart, bool defends) => CanBeHit(dart, defends, flights.Space.Clear);

        static bool CanBeHit(FlownDart dart, bool defends, float outline)
        {
            DartFlight flight = dart.Flight;
            return flight != null && flight.Defends == defends && dart.Here && (!dart.Beyond || BattleAim.InSight(dart.Pilot.Position, outline));
        }

        // And so can everyone on this side of the world fire at an enemy ahead of it, unless it is only just moving over into a
        // flight: then its nose is not where its flight goes.
        static bool CanFire(FlownDart dart, bool defends)
        {
            DartFlight flight = dart.Flight;
            return flight != null && flight.Defends == defends && dart.Here && !dart.Beyond && MathF.Abs(dart.AsideSpeed) < MovesOver;
        }

        bool Marked(FlownDart dart)
        {
            if (!dart.Marked) return false;
            foreach (Mark mark in defending)
                if (mark.Target == dart) return true;
            foreach (Mark mark in attacking)
                if (mark.Target == dart) return true;
            dart.Marked = false;
            return false;
        }

        // Whether the one who is to fire can still do so. Either flight may have turned off in the meantime, or the one that the
        // last one of a side was to take with it may be out of its reach.
        bool StillGood(ref Mark mark, bool defends)
        {
            if (mark.Gun == null || !CanFire(mark.Gun, !defends) || !mark.Gun.Steady || !mark.Target.Steady) return false;
            float left = mark.Falls - flights.Clock;
            if (left <= 0f || mark.Falls < mark.Due - MaySoon(mark) - Close) return false;
            Vector2 there = mark.Target.Soon(left);
            if (float.IsPositiveInfinity(BattleAim.Shot(mark.Gun, mark.Target, there, left, MathF.Max(BattleAim.Fair, Pressing(mark, defends)), out float fires))) return false;
            mark.Fires = flights.Clock + fires;
            return !IsLastGun(defends, mark.Falls, mark.Target) || Unshot(!defends, false) == 0;
        }

        // How much sooner than its Dart in the battle a hull may fall. If the two sides pass each other before that and not again
        // for a while, it falls as they do rather than much too late.
        float MaySoon(in Mark mark)
        {
            if (mark.Due > flights.Clock + flights.Lasts - Endgame) return Endgame;
            if (!flights.Small) return Soon;
            float meets = flights.Meets(mark.Due + MeetsAfter);
            return meets > mark.Due + MeetsAfter ? Soon : Math.Clamp(mark.Due - meets + InPassing, Soon, MuchTooSoon);
        }

        // When a hull is to fall: as its Dart does, but at the end of a battle sooner.
        float Wanted(in Mark mark) => mark.Due - MathF.Max(0f, Early - (flights.Clock + flights.Lasts - mark.Due));

        // How pressing it is that somebody falls: as long as it is not due it isn't, and at the very end it is more than ever,
        // unless a fair shot is still to come.
        float Pressing(in Mark mark, bool defends)
        {
            float late = Math.Clamp((flights.Clock + Settles - Wanted(mark)) / Settles, 0f, 2f);
            if (comes[defends ? 0 : 1]) return MathF.Min(late, BattleAim.Fair);
            return MathF.Max(late, BattleAim.AtMost * Math.Clamp((Presses - flights.Lasts) / (Presses - PressesHard), 0f, 1f));
        }

        // Whether somebody is going to have a fair shot at one of a side before the battle ends, as they fly now.
        bool Comes(bool defends)
        {
            foreach (DartFlight flight in flights.Side(defends))
            {
                foreach (FlownDart dart in flight.Members)
                {
                    if (!CanBeHit(dart, defends) || !dart.Steady || IsShot(dart)) continue;
                    for (float left = Waits; left <= flights.Lasts - InTime; left += Waits)
                    {
                        Vector2 there = dart.Soon(left);
                        foreach (DartFlight foes in flights.Side(!defends))
                        {
                            foreach (FlownDart gun in foes.Members)
                            {
                                if (!CanFire(gun, !defends) || !gun.Steady) continue;
                                if (!float.IsPositiveInfinity(BattleAim.Shot(gun, dart, there, left, BattleAim.Fair, out _))) return true;
                            }
                        }
                    }
                }
            }
            return false;
        }

        // Whether somebody has been fired at who hasn't fallen yet.
        bool IsShot(FlownDart dart)
        {
            foreach (Mark mark in Marks(dart.Flight.Defends))
                if (mark.Target == dart && mark.Fired) return true;
            return false;
        }

        void Count(List<Mark> marks)
        {
            marked.Clear();
            foreach (Mark mark in marks)
                if (mark.Target != null) Count(mark.Falls);
        }

        void Count(float falls)
        {
            int at = marked.Count;
            while (at > 0 && marked[at - 1] > falls) at--;
            marked.Insert(at, falls);
        }

        // From when on one more may fall besides those who are marked already, so that too many never have.
        float Earliest(int free, List<float> falls)
        {
            float earliest = flights.Clock;
            for (int fallen = Math.Max(0, free); fallen <= marked.Count; fallen++)
            {
                // Once so many have fallen, one more may as soon as this one is due.
                int next = fallen - free;
                float due = next < falls.Count ? flights.Clock + falls[next] : float.PositiveInfinity;
                if (fallen == 0 || due > marked[fallen - 1]) earliest = MathF.Max(earliest, due);
            }
            return earliest;
        }

        // Finds who falls together with who can hit it, so that nobody falls whom nobody can hit. Rather a little sooner or
        // later than that.
        void Choose(bool defends, float earliest, ref Mark mark)
        {
            part++;
            float least = float.PositiveInfinity;
            float best = MathF.Max(Quickest, MathF.Min(Wanted(mark) - flights.Clock, Settles));
            foreach (float off in Off)
            {
                float left = best + off, falls = flights.Clock + left, against = PerSecondOff * MathF.Abs(off);
                if (left < Quickest || left > Time || mark.Due - falls > MaySoon(mark) || falls < earliest) continue;
                if (against >= least) break;
                Choose(defends, left, against, ref least, ref mark);
            }
        }

        void Choose(bool defends, float left, float against, ref float least, ref Mark mark)
        {
            // The last one of a side has to take the last one of the others with it that is still to fall.
            int answer = -1;
            if (IsLastGun(defends, flights.Clock + left, null))
            {
                int needed = Unshot(!defends, true);
                if (needed > 1) return;
                if (needed == 1)
                {
                    answer = FirstUnfired(Marks(!defends));
                    if (answer < 0) return;
                }
            }
            float pressing = Pressing(mark, defends);
            bool spares = pressing < NoChoice;
            List<DartFlight> side = flights.Side(defends);
            for (int size = 1; size <= FlightSeats.Most; size++)
            {
                for (int i = part % parts; i < side.Count; i += parts)
                {
                    DartFlight flight = side[i];
                    if (Math.Min(flight.Count, FlightSeats.Most) != size || size == 1 && spares && flights.Spares(flight) > 0f) continue;
                    float cost = against + Against(flight);
                    if (cost >= least) continue;
                    foreach (FlownDart dart in flight.Members)
                    {
                        if (!CanBeHit(dart, defends) || !dart.Steady || Marked(dart)) continue;
                        FlownDart gun = Gun(dart, flights.Side(!defends), left, pressing, least - cost, out float fires, out float shot);
                        if (gun == null || answer >= 0 && !Answers(dart, left, gun, fires, pressing, Marks(!defends), answer)) continue;
                        least = cost + shot;
                        mark.Target = dart;
                        mark.Gun = gun;
                        mark.Falls = flights.Clock + left;
                        mark.Fires = flights.Clock + fires;
                        if (shot < GoodShot) break;
                    }
                }
            }
        }

        static int FirstUnfired(List<Mark> marks)
        {
            for (int i = 0; i < marks.Count; i++)
                if (!marks[i].Fired) return i;
            return -1;
        }

        // Marks whom the last one of a side can hit before it falls. If that is the one who fires at it, both do so together.
        bool Answers(FlownDart last, float left, FlownDart by, float hit, float pressing, List<Mark> marks, int index)
        {
            Mark mark = marks[index];
            pressing = MathF.Max(pressing, Pressing(mark, !last.Flight.Defends));
            float least = float.PositiveInfinity;
            bool defends = !last.Flight.Defends;
            float latest = MathF.Min(left + LaterAtMost, flights.Lasts - InTime);
            foreach (DartFlight flight in flights.Side(defends))
            {
                foreach (FlownDart dart in flight.Members)
                {
                    if (!CanBeHit(dart, defends) || !dart.Steady || mark.Target != dart && Marked(dart)) continue;
                    for (float then = Tries; then <= latest; then += Tries)
                    {
                        Vector2 there = dart.Soon(then);
                        float against = BattleAim.Shot(last, dart, there, then, pressing, out float fires);
                        if (against >= least || fires >= left || flights.Clock + fires < last.Loaded) continue;
                        if (dart == by ? MathF.Abs(fires - hit) > Together || then <= hit : fires > hit) continue;
                        if (!BattleAim.Reaches(last, dart, there, flights.Space.Clear)) continue;
                        least = against;
                        mark.Target = dart;
                        mark.Gun = last;
                        mark.Falls = flights.Clock + then;
                        mark.Fires = flights.Clock + fires;
                    }
                }
            }
            if (float.IsPositiveInfinity(least)) return false;
            mark.Target.Marked = last.Aims = true;
            mark.Agreed = false;
            marks[index] = mark;
            return true;
        }

        // Who can hit a Dart best at a moment.
        FlownDart Gun(FlownDart target, List<DartFlight> foes, float left, float pressing, float most, out float fires, out float cost)
        {
            FlownDart best = null;
            fires = 0f;
            cost = most;
            Vector2 there = target.Soon(left);
            float reach = BattleAim.Reach(pressing) + Trails;
            foreach (DartFlight flight in foes)
            {
                if (Vector2.DistanceSquared(flight.Position, there) > reach * reach) continue;
                foreach (FlownDart gun in flight.Members)
                {
                    if (!CanFire(gun, flight.Defends) || !gun.Steady) continue;
                    float against = BattleAim.Shot(gun, target, there, left, pressing, out float after);
                    if (against >= cost || flights.Clock + after < gun.Loaded || !float.IsPositiveInfinity(FiresIn(gun)) || FallsWithin(gun, after)) continue;
                    if (!BattleAim.Reaches(gun, target, there, flights.Space.Clear)) continue;
                    cost = against;
                    fires = after;
                    best = gun;
                }
            }
            return best;
        }

        bool FallsWithin(FlownDart dart, float seconds)
        {
            foreach (Mark mark in Marks(dart.Flight.Defends))
                if (mark.Target == dart && mark.Falls < flights.Clock + seconds + Close) return true;
            return false;
        }

        // How near the nearest enemy is, if any is as near as that. One that has it before its nose counts as nearer than
        // the others.
        static float Threatened(List<DartFlight> foes, Vector2 at, float within)
        {
            float least = MathF.Min(1e3f, within);
            foreach (DartFlight flight in foes)
            {
                float reach = least + Trails;
                if (Vector2.DistanceSquared(flight.Position, at) > reach * reach) continue;
                foreach (FlownDart dart in flight.Members)
                {
                    Vector2 off = at - dart.Pilot.Position;
                    float apart = off.LengthSquared();
                    if (apart >= least * least) continue;
                    apart = MathF.Sqrt(apart);
                    if (Vector2.Dot(off, dart.Pilot.Nose) < 0.95f * apart) apart += Unaimed;
                    least = MathF.Min(least, apart);
                }
            }
            return least;
        }
    }
}
