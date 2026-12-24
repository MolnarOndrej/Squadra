using System;
using System.Collections.Generic;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// Who falls in a battle, and by whose bolt. A battle only says how many fall and when, which is known a moment ahead.
    /// So the one to fall is marked in time, together with an enemy that has it before its guns, and that one fires so
    /// that its bolt gets there just as the other falls. Nothing here decides the battle.
    /// </summary>
    public sealed class BattleLosses
    {
        /// <summary>For how long ahead the losses of the battle have to be known.</summary>
        public const float Foresees = Settles + SoonAtLast;

        // How long before somebody falls it is settled who.
        const float Settles = 0.36f;

        // How fast a bolt flies that is to be somewhere at a time, and the fastest that still passes for one.
        const float Speed = 5.5f;
        const float TopSpeed = 7.5f;
        const float LowSpeed = 3.6f;

        // How near and how far off an enemy may be for a shot, how far off the nose as it leaves, and how far off the nose a
        // bolt may go, as the cosines of the angles. Before nobody at all fires, a poorer shot will do.
        const float Nearest = 0.35f;
        const float NearestOfAll = 0.2f;
        const float Furthest = 1.6f;
        const float FurthestOfAll = 2.2f;
        const float Before = 0.906f;
        const float BeforeAtMost = 0.82f;
        const float Swivels = 0.966f;
        const float SwivelsAtMost = 0.92f;

        // What speaks against a shot: to bend it off the nose, and to be off the best distance by a unit.
        const float PerBend = 4f;
        const float Best = 1f;
        const float PerUnitOff = 0.3f;

        // A mark that somebody can hit this well, for its flight, needs no better one.
        const float GoodShot = 0.25f;

        // Each Dart more in its flight speaks this much against one, so that rather one flight is finished than two are worn
        // down. In a small battle it is the other way round: the flights keep meeting by turns until the end.
        const float Finishes = 0.5f;
        const float EvensOut = 0.5f;

        // A flight this near an enemy is in the fight. One that has it before its nose counts as this much nearer.
        const float InReach = 1.4f;
        const float Unaimed = 0.8f;

        // None of its Darts is further than this from the leader of a flight.
        internal const float Trails = 1.5f;

        // How much sooner or later than its Dart in the battle a hull may fall, so that it falls to a shot, in the order in
        // which that is tried, and what speaks against each of them.
        const float Soon = 0.54f;
        const float SoonAtLast = 0.72f;
        const float AtLast = 0.6f;
        const float Late = 0.36f;
        const float Slack = 0.02f;
        static readonly float[] Off = { 0f, -0.09f, 0.09f, -0.18f, 0.18f, -0.27f, 0.27f, -0.36f, 0.36f, -0.45f, -0.54f, -0.63f, -0.72f };
        const float PerSecondOff = 1.5f;

        // Nor do more than this many fall ahead of the battle, and one more for each so many a side has begun with: whoever
        // counts them sees how it stands. Of the last ones, that can't be late, one more does.
        const int Ahead = 1;
        const int OneMoreFor = 20;
        const int MoreAtLast = 1;

        // For so many it looks for somebody in one frame, for the next ones first.
        const int LooksAtOnce = 6;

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
            public float Asks;      // when it is worth looking for somebody again
        }

        readonly WorldFlights flights;
        readonly List<Mark> defending = new List<Mark>();
        readonly List<Mark> attacking = new List<Mark>();
        readonly List<float> marked = new List<float>();     // when those fall who are marked already, in order
        readonly int[] most = new int[2];                    // how many a side has had in this battle
        int parts = 1, part;

        internal BattleLosses(WorldFlights flights) => this.flights = flights;

        List<Mark> Marks(bool defends) => defends ? defending : attacking;

        /// <summary>Forgets what is to come: the battle is over.</summary>
        public void Clear()
        {
            defending.Clear();
            attacking.Clear();
            most[0] = most[1] = 0;
        }

        /// <summary>
        /// Settles who falls next on a side: for those who should have fallen already, and for every loss that is less than
        /// <see cref="Foresees"/> away. To be told anew all the time: when it turns out otherwise, as when another fleet
        /// joins, whoever has not been fired at is let off.
        /// </summary>
        /// <param name="owed">
        /// How many have yet to fall although the battle has gone on without them, or below zero how many have fallen already.
        /// </param>
        /// <param name="falls">In how many seconds the next ones fall, one after another.</param>
        public void Expect(bool defends, int owed, List<float> falls)
        {
            List<Mark> marks = Marks(defends);
            // Whoever has fallen too soon may be the only one for now.
            int count = Math.Max(0, owed + falls.Count);
            if (marks.Count > count) marks.RemoveRange(count, marks.Count - count);
            // Where nobody could be found for one, nobody is looked for a moment later for another that leaves no more time.
            float from = float.PositiveInfinity, to = float.NegativeInfinity;
            int darts = flights.Darts(defends), side = defends ? 0 : 1;
            parts = 1 + 2 * ((darts - 1) / Many);
            most[side] = Math.Max(most[side], darts);
            int ahead = Ahead + most[side] / OneMoreFor;
            bool counted = false;
            int looks = 0;
            for (int i = 0; i < count; i++)
            {
                if (i == marks.Count) marks.Add(new Mark { Due = i < owed ? flights.Clock : flights.Clock + falls[i - owed] });
                Mark mark = marks[i];
                float due = i < owed ? MathF.Min(mark.Due, flights.Clock) : flights.Clock + falls[i - owed];
                mark.Due = due;
                bool had = mark.Target != null;
                if (had && !Fights(mark.Target, defends)) mark = new Mark { Due = due };
                if (!mark.Fired && !StillGood(ref mark, defends))
                {
                    counted &= !had;
                    mark.Gun = mark.Target = null;
                    marks[i] = mark;
                    if (flights.Clock >= mark.Asks && looks < LooksAtOnce)
                    {
                        mark.Asks = flights.Clock + AsksEvery;
                        if (!counted) Count(marks);
                        counted = true;
                        float earliest = MathF.Max(Earliest(owed + ahead + (IsLast(mark) ? MoreAtLast : 0), falls), due - MaySoon(mark));
                        float latest = MathF.Min(flights.Clock + Settles, due + Late);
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
        }

        /// <summary>The next bolt that has to leave now, or false if none has to.</summary>
        /// <param name="within">How many seconds from now still count as now.</param>
        public bool Fires(float within, out BattleShot shot)
        {
            return Fires(true, within, out shot) || Fires(false, within, out shot);
        }

        bool Fires(bool falls, float within, out BattleShot shot)
        {
            shot = default;
            List<Mark> marks = Marks(falls);
            for (int i = 0; i < marks.Count; i++)
            {
                Mark mark = marks[i];
                if (mark.Fired || mark.Gun == null || mark.Fires > flights.Clock + within) continue;
                float takes = MathF.Max(1e-3f, mark.Falls - flights.Clock);
                mark.Target.Soon(takes, out Vector2 there, out _);
                mark.Fired = true;
                marks[i] = mark;
                shot = new BattleShot { Gun = mark.Gun, Target = mark.Target, Aim = there, Takes = takes, Defends = !falls, Kills = true };
                return true;
            }
            return false;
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
        /// Who falls now: the one a bolt has just got to, or once it is too late for that the one just struck, or one near
        /// an enemy, from the smallest flight there is in the fight, so that one flight is finished before the next. Null if
        /// nobody does, as a shot is still on its way or may still be fired.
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
                bool late = i < owed && (!wait || !mark.Fired && mark.Due + Late <= flights.Clock);
                if (!hit && !late) continue;
                Remove(marks, i);
                if (mark.Target != null && Fights(mark.Target, defends)) return mark.Target;
                return i < owed ? Any(defends, struck) : null;
            }
            return marks.Count >= owed ? null : Any(defends, struck);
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

        FlownDart Any(bool defends, int struck)
        {
            List<DartFlight> side = flights.Side(defends);
            foreach (DartFlight flight in side)
            {
                foreach (FlownDart dart in flight.Members)
                    if (dart.Here && dart.Id == struck) return dart;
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
            return flights.Small ? -EvensOut * flight.Count : Finishes * flight.Count - flights.Crowd(flight);
        }

        static bool Fights(FlownDart dart, bool defends)
        {
            DartFlight flight = dart.Flight;
            return flight != null && flight.Defends == defends && dart.Here && !dart.Beyond && flight.Task is FlightTask.Fights or FlightTask.Joins
                && !flight.Circles;
        }

        // One that is only just coming, or already on its way home, still fires at an enemy ahead of it.
        static bool Shoots(FlownDart dart, bool defends)
        {
            DartFlight flight = dart.Flight;
            return flight != null && flight.Defends == defends && dart.Here && !dart.Beyond && !flight.Circles;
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

        // Whether the one who is to fire can still do so. Either flight may have turned off in the meantime.
        bool StillGood(ref Mark mark, bool defends)
        {
            if (mark.Gun == null || !Shoots(mark.Gun, !defends) || !mark.Gun.Steady || !mark.Target.Steady) return false;
            float left = mark.Falls - flights.Clock;
            if (left <= 0f || mark.Falls < mark.Due - MaySoon(mark) - Slack || mark.Falls > mark.Due + Late + Slack) return false;
            mark.Target.Soon(left, out Vector2 there, out _);
            if (float.IsPositiveInfinity(Shot(mark.Gun, mark.Target, there, left, true, out float fires))) return false;
            mark.Fires = flights.Clock + fires;
            return true;
        }

        // The last ones of a battle may fall sooner still, for there is no later for them.
        float MaySoon(in Mark mark) => IsLast(mark) ? SoonAtLast : Soon;

        bool IsLast(in Mark mark) => mark.Due - flights.Clock > flights.Lasts - AtLast;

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
            foreach (float off in Off)
            {
                float falls = mark.Due + off, left = falls - flights.Clock, against = PerSecondOff * MathF.Abs(off);
                if (left < 0.05f || left > Settles || -off > MaySoon(mark) || falls < earliest) continue;
                if (against >= least) break;
                Choose(defends, falls, against, ref least, ref mark);
            }
        }

        void Choose(bool defends, float falls, float against, ref float least, ref Mark mark)
        {
            float left = falls - flights.Clock;
            // As the moment comes nearer, a shot that is not so good will do.
            bool any = left < 0.75f * Settles;
            List<DartFlight> side = flights.Side(defends);
            for (int size = 1; size <= FlightSeats.Most; size++)
            {
                for (int i = part % parts; i < side.Count; i += parts)
                {
                    DartFlight flight = side[i];
                    if (Math.Min(flight.Count, FlightSeats.Most) != size) continue;
                    float cost = against + Against(flight);
                    if (cost >= least) continue;
                    foreach (FlownDart dart in flight.Members)
                    {
                        if (!Fights(dart, defends) || !dart.Steady || Marked(dart)) continue;
                        FlownDart gun = Gun(dart, flights.Side(!defends), left, any, least - cost, out float fires, out float shot);
                        if (gun == null) continue;
                        least = cost + shot;
                        mark.Target = dart;
                        mark.Gun = gun;
                        mark.Falls = falls;
                        mark.Fires = flights.Clock + fires;
                        if (shot < GoodShot) break;
                    }
                }
            }
        }

        // Who can hit a Dart best at a moment.
        FlownDart Gun(FlownDart target, List<DartFlight> foes, float left, bool any, float most, out float fires, out float cost)
        {
            FlownDart best = null;
            fires = 0f;
            cost = most;
            target.Soon(left, out Vector2 there, out _);
            float reach = (any ? FurthestOfAll : Furthest) + Trails;
            foreach (DartFlight flight in foes)
            {
                if (Vector2.DistanceSquared(flight.Position, there) > reach * reach) continue;
                foreach (FlownDart gun in flight.Members)
                {
                    if (!Shoots(gun, flight.Defends) || !gun.Steady) continue;
                    float against = Shot(gun, target, there, left, any, out float after);
                    if (against >= cost || !float.IsPositiveInfinity(FiresIn(gun)) || FallsWithin(gun, after)) continue;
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
                if (mark.Target == dart && mark.Falls < flights.Clock + seconds + 0.02f) return true;
            return false;
        }

        // What speaks against a shot that is to be there at a moment, and when it leaves. Infinity if it can't be done.
        static float Shot(FlownDart gun, FlownDart target, Vector2 there, float left, bool any, out float fires)
        {
            fires = 0f;
            float furthest = any ? FurthestOfAll : Furthest;
            Vector2 way = there - gun.Pilot.Position;
            float far = way.Length();
            // It turns less than a quarter round until then.
            if (far > furthest + 1f || Vector2.Dot(way, gun.Pilot.Nose) < 0f) return float.PositiveInfinity;
            Vector2 nose = default, from = default;
            for (int i = 0; i < 2; i++)
            {
                fires = MathF.Max(0f, left - far / Speed);
                gun.Soon(fires, out from, out nose);
                way = there - from;
                far = way.Length();
            }
            float speed = far / (left - fires);
            float ahead = Vector2.Dot(way, nose) / MathF.Max(1e-3f, far);
            if (speed > TopSpeed || speed < LowSpeed || ahead < (any ? SwivelsAtMost : Swivels)) return float.PositiveInfinity;
            target.Soon(fires, out Vector2 at, out _);
            Vector2 off = at - from;
            float apart = off.Length();
            if (apart < (any ? NearestOfAll : Nearest) || apart > furthest || Vector2.Dot(off, nose) < (any ? BeforeAtMost : Before) * apart) return float.PositiveInfinity;
            return PerBend * (1f - ahead) + PerUnitOff * MathF.Abs(apart - Best);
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
