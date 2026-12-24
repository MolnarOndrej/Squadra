using System;
using System.Collections.Generic;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// The flights at one world: who flies with whom, and what each flight is up to. In a battle both sides fly the
    /// same ovals, in opposite directions, one flight behind the other, so that they charge at each other again and
    /// again. Defenders come out of their orbit for it, one flight after another, and whoever is left flies back
    /// into it. Nothing here is left to chance.
    /// </summary>
    public sealed class WorldFlights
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

        // How long after a battle has begun the first flights are to meet. That goes for later charges and the moments
        // when somebody falls as well: then they have each other right before their guns.
        const float FirstCharge = 0.17f;

        // How fast the attackers get up to their charge.
        const float RunIn = 1.75f;

        // How far past the place where it joins the orbit a flight may slow down at the latest, which is sooner after a
        // battle. How much of the orbit may be filled with flights that make room for each other, and how near to each other
        // two count as in the same place.
        const float FurthestOn = 4f;
        const int LooksAgain = 2;
        const float HomeAfter = 0.8f;
        const float Filled = 0.92f;
        const float MostRoom = 1.2f;
        const float Same = 0.3f;

        // How far outside those who circle here already the others pass them.
        const float Passes = 0.3f;

        // How fast a fleet comes in: no faster than it has travelled.
        const float ComesIn = 1.6f;

        // How much slower each further one comes in than the one ahead of it, so that they draw apart. Those who break
        // out of their line one by one need less of that.
        const float LaterSlower = 0.14f;
        const float LaterBreaks = 0.05f;

        // How quickly it slows down: so gently that it is still well above the pace of the orbit as it breaks out of its
        // line, and has that pace at the end of the bend. Whoever comes from a battle is in more of a hurry.
        const float LandsGently = 0.65f;
        const float FromBattle = 1f;
        const float FromBattleSpeed = 1.75f;

        // Where a way home that is clear of the others costs more than this, a flight flies this slowly and lets them go
        // first.
        const float Dear = 12f;
        const float Waits = 1.3f;

        const int Around = 24;
        const float LongestStep = 0.05f;

        // How many seconds more a flight takes to get to another oval for each Dart of its side on the nearer one.
        const float Spreading = 0.3f;

        // The most flights a side has on one oval, which has room for one more, so that a gap shows where a side begins. The
        // attackers may have that one as well on the larger oval, as they can't wait elsewhere. Nor has a side more than this
        // many more flights on an oval than the enemy.
        const int MostOnOval = 4;
        const int ForFlights = 5;
        const int MoreThanFoes = 1;

        // Nobody joins a battle that is over so soon.
        const float WorthIt = 1.2f;

        // Those who are too many look for a way to the other oval or home after so long, and then this often. What a good
        // way may cost at most, and by how much they lower their sights for every second they have looked.
        const float Patience = 0.3f;
        const float AsksEvery = 0.2f;
        const float GoodWay = 2.8f;
        const float GoodWayHome = 4f;
        const float Settles = 1.5f;

        // So few are the rest of a flight. They join another one that is no further off, nor further to the side, as they
        // would have to fly too fast round its bends, and that flies about the same way, as the cosine of the angle.
        const int Scraps = 2;
        const float Joinable = 1.3f;
        const float FromBeside = 0.45f;
        const float SameWay = 0.6f;


        // How much rather a Dart falls where many of its side fight, for each of them. So neither oval runs out of enemies
        // long before the other.
        const float ThinsOut = 0.04f;

        // How far beside the oval a flight keeps, by turns, so that they don't all fly on one rail.
        static readonly float[] Lines = { 0f, 0.06f, -0.05f, 0.03f, -0.03f };

        // Only a fleet that comes this straight at a battle flies on into the charge as it is.
        const float HeadOn = 0.8f;

        readonly List<DartFlight> defending = new List<DartFlight>();
        readonly List<DartFlight> attacking = new List<DartFlight>();
        readonly Stack<DartFlight> spare = new Stack<DartFlight>();
        readonly List<DartFlight> homing = new List<DartFlight>();
        readonly FlightPlanner planner = new FlightPlanner();
        readonly BattleOval[] ovals = new BattleOval[2];
        int made;
        float[] keys = new float[64];
        FlownDart[] sorted = new FlownDart[64];
        FlightSpace space;
        int ovalCount;
        float opens;
        float ends = float.PositiveInfinity;
        readonly int[] survive = new int[2];
        readonly int[] foreseen = new int[4];
        bool begun;        // both sides are here

        public WorldFlights()
        {
            Losses = new BattleLosses(this);
            Guns = new BattleGuns(this);
        }

        public float Clock { get; private set; }

        /// <summary>Who falls in a battle here, and by whose bolt.</summary>
        public BattleLosses Losses { get; }

        /// <summary>Who else fires in it.</summary>
        public BattleGuns Guns { get; }

        /// <summary>For how many seconds the battle has gone on.</summary>
        internal float IntoBattle => Clock - opens;

        public IReadOnlyList<DartFlight> Defending => defending;
        public IReadOnlyList<DartFlight> Attacking => attacking;

        internal List<DartFlight> Side(bool defends) => defends ? defending : attacking;

        /// <summary>How many Darts of a side fly here.</summary>
        internal int Darts(bool defends)
        {
            int darts = 0;
            foreach (DartFlight flight in Side(defends)) darts += flight.Count;
            return darts;
        }

        public void Set(in FlightSpace room) => space = room;

        /// <summary>Takes everyone out of their flights.</summary>
        public void Clear()
        {
            Drop(defending);
            Drop(attacking);
            Losses.Clear();
            Guns.Clear();
            ovalCount = 0;
            begun = false;
            ends = float.PositiveInfinity;
            survive[0] = survive[1] = 0;
        }

        /// <summary>Lays out a battle, in front of the side of the world that faces the attackers.</summary>
        /// <param name="axis">The way they come from, seen from the world.</param>
        /// <param name="beginsIn">Seconds until it begins, below zero once it has.</param>
        /// <param name="lasts">Seconds from its beginning to its end.</param>
        public void Prepare(float axis, float body, int defenders, int attackers, float beginsIn, float lasts)
        {
            int defending = FlightSeats.Flights(defenders), attacking = FlightSeats.Flights(attackers);
            ovalCount = Math.Max(defending, attacking) >= ForTwoOvals ? 2 : 1;
            float lap = ovalCount > 1 ? 0f : LoneLap(lasts, Math.Min(defenders, attackers), defending, attacking);
            int turns = ovalCount > 1 ? ForFlights : 2 * Turns(defending, attacking);
            opens = Clock + beginsIn;
            // It turns away from the counts below the world as far as that helps.
            float up = MathF.Cos(axis) >= 0f ? 1f : -1f;
            float least = float.PositiveInfinity, best = axis;
            for (int i = 0; i <= Turnings && least > 0f; i++)
            {
                float turned = axis + up * MostTurned * i / Turnings;
                Lay(turned, body, lap, turns);
                float over = 0f;
                for (int k = 0; k < ovalCount; k++) over += FlightPlanner.OverCounts(space, ovals[k]);
                if (over >= least) continue;
                least = over;
                best = turned;
            }
            Lay(best, body, lap, turns);
            begun = false;
            Foresee(defending, attacking);
        }

        /// <summary>Tells how a battle is going to end, so that those who are too many for it can leave it early.</summary>
        /// <param name="lasts">Seconds until it ends.</param>
        /// <param name="defenders">How many of the defenders are left then, and below, how many of the attackers.</param>
        public void Expect(float lasts, int defenders, int attackers)
        {
            ends = Clock + lasts;
            survive[0] = defenders;
            survive[1] = attackers;
        }

        // How many flights of each side the ovals are for, before both sides are here.
        void Foresee(int defending, int attacking)
        {
            for (int side = 0; side < 2; side++)
            {
                int flights = side == 0 ? defending : attacking;
                int main = ovalCount < 2 ? flights : Math.Clamp((int)MathF.Round(MainShare * flights), 1, Holds(0, side == 0));
                foreseen[2 * side] = main;
                foreseen[2 * side + 1] = Math.Max(0, flights - main);
            }
        }

        // How many flights of a side there is room for on an oval.
        int Holds(int oval, bool defends)
        {
            if (ovalCount < 2) return int.MaxValue;
            return MostOnOval + (oval == 0 && !defends ? 1 : 0);
        }

        // How many flights of a side fight or are about to on an oval, but for one.
        int Flying(bool defends, int oval, DartFlight but = null)
        {
            int flights = 0;
            foreach (DartFlight flight in Side(defends))
                if (flight != but && flight.Count > 0 && flight.Plan.Oval == oval && flight.Task is FlightTask.Joins or FlightTask.Fights) flights++;
            return flights;
        }

        // How many flights of a side may be on an oval, seeing how many enemies are there.
        int Room(bool defends, int oval)
        {
            if (ovalCount < 2) return int.MaxValue;
            int foes = begun ? Flying(!defends, oval) : foreseen[(defends ? 2 : 0) + oval];
            return foes == 0 ? 0 : Math.Min(Holds(oval, defends), foes + MoreThanFoes);
        }

        // Whether a flight can leave the battle: those who are out of it must be among those who are left in the end.
        bool MayLeave(DartFlight flight)
        {
            int darts = flight.Count;
            foreach (DartFlight other in Side(flight.Defends))
                if (other != flight && other.Done) darts += other.Count;
            return darts <= survive[flight.Defends ? 0 : 1];
        }

        void Lay(float axis, float body, float lap, int turns)
        {
            // The main fight wheels upwards, off the count below the world.
            bool left = MathF.Cos(axis) >= 0f;
            if (ovalCount == 2)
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
        float First(bool defends)
        {
            if (ovalCount > 1) return opens + FirstCharge;
            float sooner = 0.5f * MathF.Max(0f, Sooner - MakesUp * MathF.Max(0f, Clock - opens));
            return opens + FirstCharge + (defends ? sooner : -sooner);
        }

        // The share of the flights that is to fight on an oval.
        float Share(int oval) => ovalCount < 2 ? 1f : oval == 0 ? MainShare : 1f - MainShare;

        // Which of two ovals lies to the left of those who come this way, straight at the battle. Below zero if they don't.
        int OnTheLeft(Vector2 way)
        {
            if (ovalCount < 2) return -1;
            ovals[0].At(0f, false, out _, out Vector2 first);
            ovals[1].At(0f, false, out _, out Vector2 second);
            if (Vector2.Dot(way, first) < HeadOn || Vector2.Dot(way, second) < HeadOn) return -1;
            var left = new Vector2(-way.Y, way.X);
            return Vector2.Dot(ovals[0].Middle - ovals[1].Middle, left) > 0f ? 0 : 1;
        }

        /// <summary>Has Darts parked in orbit set out for the battle, each flight made of neighbours.</summary>
        public void Scramble(List<FlownDart> darts)
        {
            if (darts.Count == 0) return;
            Room(darts.Count);
            float exit = Exit() + space.Way * 0.35f;
            for (int i = 0; i < darts.Count; i++)
            {
                FlownDart dart = darts[i];
                Vector2 place = space.Orbit.PlaceAt(dart.Pilot.Position, 1f);
                keys[i] = Round(space.Way * (exit - MathF.Atan2(place.Y, place.X)));
                sorted[i] = dart;
            }
            Array.Sort(keys, sorted, 0, darts.Count);
            int flights = FlightSeats.Flights(darts.Count);
            int first = 0;
            for (int f = 0; f < flights; f++)
            {
                int end = (f + 1) * darts.Count / flights;
                // Of two in a small battle the second one is the larger: it is the one that meets the enemy as the last one falls.
                if (ovalCount > 1 && f + 1 < flights) end = Break(first, end, darts.Count, flights - f - 1);
                DartFlight flight = Rent(defending, true);
                flight.Begin(FlightRoute.Round(space.Orbit, space.Ring, space.Way, exit - space.Way * keys[first]), 0f, (f & 1) != 0);
                flight.Set(space.Pace);
                for (int i = first; i < end; i++) flight.Join(sorted[i]);
                flight.Seat();
                Engage(flight);
                first = end;
            }
        }

        // Rather between two that are far apart, but so that the others have room for the rest.
        int Break(int first, int about, int count, int others)
        {
            int best = about;
            float widest = 0f;
            for (int i = Math.Max(Math.Max(first + 2, about - 1), count - others * FlightSeats.Most); i <= Math.Min(Math.Min(first + FlightSeats.Most, count - 2), about + 1); i++)
            {
                float gap = keys[i] - keys[i - 1];
                if (gap <= widest) continue;
                widest = gap;
                best = i;
            }
            return best;
        }

        /// <summary>Has Darts that have come from elsewhere fly on in flights, one or two abreast.</summary>
        /// <param name="way">The way they fly.</param>
        /// <param name="arrivesIn">Seconds until they are really here.</param>
        public void Enter(List<FlownDart> darts, bool defends, Vector2 way, float speed, float arrivesIn = 0f)
        {
            int count = darts.Count;
            if (count == 0) return;
            Room(count);
            way /= MathF.Max(1e-3f, way.Length());
            var left = new Vector2(-way.Y, way.X);
            int flights = FlightSeats.Flights(count);
            for (int i = 0; i < count; i++)
            {
                sorted[i] = darts[i];
                keys[i] = Vector2.Dot(darts[i].Pilot.Position, left);
            }
            Array.Sort(keys, sorted, 0, count);
            // They part where they are, so that nobody has to cross over: as many to the left as the oval there takes.
            int oval = defends ? -1 : OnTheLeft(way);
            if (!defends && ovalCount == 1)
            {
                Line(0, count, flights, 0, defends, way, speed, Clock + arrivesIn);
                return;
            }
            int onRight = flights - (int)MathF.Round((oval < 0 ? 0.5f : Share(oval)) * flights + 0.01f);
            if (flights > 1) onRight = Math.Clamp(onRight, 1, flights - 1);
            int split = onRight * count / flights;
            Line(0, split, onRight, -1, defends, way, speed, Clock + arrivesIn);
            Line(split, count, flights - onRight, 1, defends, way, speed, Clock + arrivesIn);
        }

        // Makes flights of those who fly on one side, one behind the other.
        void Line(int from, int to, int flights, int flank, bool defends, Vector2 way, float speed, float arrives)
        {
            for (int i = from; i < to; i++) keys[i] = -Vector2.Dot(sorted[i].Pilot.Position, way);
            Array.Sort(keys, sorted, from, to - from);
            for (int f = 0; f < flights; f++)
            {
                int start = from + f * (to - from) / flights, end = from + (f + 1) * (to - from) / flights;
                Vector2 middle = default;
                for (int i = start; i < end; i++) middle += sorted[i].Pilot.Position / (end - start);
                Vector2 lead = middle + (-keys[start] - Vector2.Dot(middle, way)) * way;
                DartFlight flight = Rent(defends ? defending : attacking, defends);
                flight.Begin(FlightRoute.Straight(lead, MathF.Atan2(way.Y, way.X)), speed, (f & 1) != 0);
                flight.Row = f;
                flight.Behind = flights - 1 - f;
                flight.Flank = flank;
                flight.Arrives = arrives;
                for (int i = start; i < end; i++) flight.Join(sorted[i]);
                flight.Seat();
            }
        }

        /// <summary>Has every flight of a side that has nothing to do there yet take part in the battle.</summary>
        /// <param name="again">The battle has been laid out anew: those that are on their way already make for the new place.</param>
        public void Engage(bool defends, bool again = false)
        {
            List<DartFlight> side = defends ? defending : attacking;
            begun = begun && !again || attacking.Count > 0 && defending.Count > 0;
            for (int i = 0; i < side.Count; i++)
                if (again || side[i].Task is FlightTask.Orbit or FlightTask.Home && !side[i].Done) Engage(side[i]);
        }

        void Engage(DartFlight flight)
        {
            if (ovalCount == 0 || flight.Count == 0 || Clock > ends - WorthIt && flight.Circles) return;
            // One that has yet to get here does not fight before it does.
            float first = First(flight.Defends);
            float begins = MathF.Max(0f, flight.Arrives - opens) + first;
            List<DartFlight> side = flight.Defends ? defending : attacking;
            FlightPlan best = FlightPlan.None;
            // A fleet goes on to the ovals the way it has parted.
            int onLeft = flight.Flank == 0 || flight.Defends ? -1 : OnTheLeft(new Vector2(MathF.Cos(flight.Heading), MathF.Sin(flight.Heading)));
            bool room = false;
            for (int i = 0; i < ovalCount; i++) room |= Flying(flight.Defends, i, flight) < Room(flight.Defends, i);
            if (!room)
            {
                // Whoever circles here waits there until somebody is needed. Whoever comes from elsewhere can't.
                if (flight.Circles) return;
                if (MayLeave(flight) && LeaveForHome(flight, side, float.PositiveInfinity)) return;
            }
            for (int i = 0; i < ovalCount; i++)
            {
                if (room && Flying(flight.Defends, i, flight) >= Room(flight.Defends, i)) continue;
                if (onLeft >= 0 && (i == onLeft) != (flight.Flank > 0)) continue;
                FlightPlan plan = flight.Plan.Route.Orbits(flight.Along) ? FlightPlan.None : RunsIn(flight, side, i, begins);
                if (!plan.Found) plan = planner.ToOval(space, flight, side, ovals[i], i, Clock, first, begins);
                // Both sides spread over the ovals, or each would end up alone on one.
                plan.Cost += Spreading * On(side, i, flight) / (ovalCount * Share(i));
                if (plan.Cost < best.Cost) best = plan;
            }
            if (!best.Found) return;
            flight.Take(best, best.Task == FlightTask.Joins ? 0.6f : best.Entry, space.Clear);
        }

        // How many Darts of a side fight or are about to on an oval, but for one flight.
        static int On(List<DartFlight> side, int oval, DartFlight but = null)
        {
            int darts = 0;
            foreach (DartFlight flight in side)
                if (flight != but && flight.Plan.Oval == oval && flight.Task is FlightTask.Joins or FlightTask.Fights) darts += flight.Count;
            return darts;
        }

        // One that flies the way of the first charge already only has to move over to it.
        FlightPlan RunsIn(DartFlight flight, List<DartFlight> side, int number, float begins)
        {
            ovals[number].At(0f, flight.Defends, out Vector2 middle, out Vector2 way);
            var nose = new Vector2(MathF.Cos(flight.Heading), MathF.Sin(flight.Heading));
            Vector2 off = flight.Position - middle;
            float from = Vector2.Dot(off, way);
            float aside = MathF.Abs(way.X * off.Y - way.Y * off.X);
            if (Vector2.Dot(nose, way) < HeadOn || from > 0f || aside > 1.3f) return FlightPlan.None;
            float arrives = MathF.Max(begins, Clock - from / RunIn);
            float turn = FlightPlanner.Turn(side, flight, ovals[number], number, First(flight.Defends), arrives);
            return new FlightPlan
            {
                Route = FlightRoute.On(ovals[number], flight.Defends, from),
                Task = FlightTask.Fights,
                Cost = turn - Clock + 0.8f * aside,
                Oval = number,
                Middle = turn,
                Entry = Math.Clamp(3.4f * aside, 1f, 2.6f)
            };
        }

        /// <summary>Has every flight fly into the orbit: after a battle, or because none comes about.</summary>
        public void GoHome(bool defends)
        {
            List<DartFlight> side = defends ? defending : attacking;
            // Those who fly toward the world already choose first. The others need longer anyway.
            while (true)
            {
                DartFlight next = null;
                float least = float.PositiveInfinity;
                foreach (DartFlight flight in side)
                {
                    if (!(flight.Task is FlightTask.Joins or FlightTask.Fights) || flight.Count == 0) continue;
                    float needs = flight.Position.X * MathF.Cos(flight.Heading) + flight.Position.Y * MathF.Sin(flight.Heading);
                    if (needs >= least) continue;
                    least = needs;
                    next = flight;
                }
                if (next == null) break;
                GoHome(next, side, FromBattleSpeed, FromBattle, 0);
                if (next.Task != FlightTask.Home) break;
            }
            MakeRoom(side, HomeAfter);
        }

        /// <summary>Has the flights that have just come in land: some the way the orbit runs, the others round the far side.</summary>
        public void Land(bool defends)
        {
            List<DartFlight> side = defends ? defending : attacking;
            foreach (DartFlight flight in side) flight.Lands = Lands(flight);
            // The first ones to choose don't know yet what the others are going to do. So everyone looks again.
            for (int turn = 0; turn < LooksAgain; turn++)
            {
                foreach (DartFlight flight in side)
                {
                    if (!flight.Lands) continue;
                    // Those who are to pass the world where the orbit runs their way join it there.
                    float aside = Aside(flight);
                    int with = 0, against = 0;
                    foreach (DartFlight other in side)
                    {
                        if (other == flight || !other.Lands) continue;
                        if (Aside(other) > aside) with++;
                        else against++;
                    }
                    bool far = with > against || with == against && with > 0 && aside < 0f;
                    GoHome(flight, side, ComesIn - (far ? LaterBreaks : LaterSlower) * flight.Row, LandsGently, far ? -1 : 1);
                    MakeRoom(side, FurthestOn);
                }
            }
            foreach (DartFlight flight in side) flight.Lands = false;
        }

        static bool Lands(DartFlight flight) => flight.Task == FlightTask.Orbit && !flight.Plan.Route.EndsInOrbit;

        // How far to the side where the orbit runs its way a flight is going to pass the world.
        float Aside(DartFlight flight)
        {
            return -space.Way * (MathF.Cos(flight.Heading) * flight.Position.Y - MathF.Sin(flight.Heading) * flight.Position.X);
        }

        void GoHome(DartFlight flight, List<DartFlight> side, float speed, float slowing, int round)
        {
            flight.Outside = space.Inhabited ? -space.Way * Passes : 0f;
            FlightPlan plan;
            if (flight.Plan.Route.Orbits(flight.Along))
            {
                // It has not left yet.
                float at = flight.Plan.Route.AngleAt(flight.Along);
                plan = new FlightPlan
                {
                    Route = FlightRoute.Round(space.Orbit, space.Ring, space.Way, at),
                    Task = FlightTask.Home,
                    Entry = at,
                    Due = Clock,
                    Cruise = speed,
                    Slowing = slowing
                };
                flight.Take(plan, 0.6f, space.Clear);
                return;
            }
            plan = round < 0 ? planner.RoundTheFarSide(space, flight, side, Clock, speed, slowing) : planner.ToOrbit(space, flight, side, Clock, speed, slowing, round);
            if (!plan.Found) plan = planner.ToOrbit(space, flight, side, Clock, speed, slowing, 0);
            if (round == 0 && plan.Found && plan.Cost > Dear)
            {
                // The others are in its way: rather than flying round them it takes its time.
                FlightPlan slower = planner.ToOrbit(space, flight, side, Clock, Waits, slowing, round);
                if (slower.Cost < plan.Cost) plan = slower;
            }
            if (plan.Found) flight.Take(plan, 0.6f, space.Clear);
        }

        // Spreads those who are to circle here round the orbit: whoever has another one too close behind it flies on further
        // before it slows down.
        void MakeRoom(List<DartFlight> side, float furthest)
        {
            float round = 2f * MathF.PI * space.Ring;
            homing.Clear();
            foreach (DartFlight flight in side)
            {
                if (flight.Task != FlightTask.Home || flight.Count == 0) continue;
                float place = flight.Plan.Place(space, flight.Along, Clock);
                flight.EndsUp = place - round * MathF.Floor(place / round);
                int i = homing.Count;
                homing.Add(flight);
                for (; i > 0 && Ahead(homing[i - 1], flight); i--) homing[i] = homing[i - 1];
                homing[i] = flight;
            }
            int count = homing.Count;
            if (count < 2) return;
            // Whoever has the widest gap behind it comes last, and gives way to nobody if that can be.
            int first = 0;
            float widest = 0f;
            for (int i = 0; i < count; i++)
            {
                float gap = homing[i].EndsUp - homing[(i + count - 1) % count].EndsUp + (i == 0 ? round : 0f);
                if (gap <= widest) continue;
                widest = gap;
                first = i;
            }
            float room = MathF.Min(MostRoom, Filled * round / count), last = float.NegativeInfinity;
            for (int k = 0; k < 2 * count; k++)
            {
                DartFlight flight = homing[(first + k) % count];
                float at = flight.EndsUp + round * ((first + k) / count);
                float push = last + room - at;
                last = MathF.Max(at, last + room);
                if (push < 0.02f || flight.Plan.Stops >= furthest) continue;
                flight.EndsUp += push;
                flight.Plan.Stops = MathF.Min(furthest, flight.Plan.Stops + push / (1f - space.Pace / flight.Plan.Cruise));
            }
        }

        // Whether one is further round the orbit than another. Of two in the same place it is the first to get there.
        static bool Ahead(DartFlight one, DartFlight other)
        {
            float ahead = one.EndsUp - other.EndsUp;
            return MathF.Abs(ahead) < Same ? one.Plan.Due < other.Plan.Due : ahead > 0f;
        }

        /// <summary>Has the flight of a Dart take the other side from now on, as when a world has changed hands.</summary>
        public void Side(FlownDart dart, bool defends)
        {
            DartFlight flight = dart.Flight;
            if (flight == null || flight.Defends == defends) return;
            (defends ? attacking : defending).Remove(flight);
            (defends ? defending : attacking).Add(flight);
            flight.Defends = defends;
        }

        /// <summary>Flies everyone on.</summary>
        public void Fly(float seconds)
        {
            if (!(seconds > 0f)) return;
            // A long frame takes the same ways as many short ones.
            int steps = Math.Max(1, (int)MathF.Ceiling(seconds / LongestStep));
            for (int i = 0; i < steps; i++)
            {
                Clock += seconds / steps;
                Rearrange(defending);
                Rearrange(attacking);
                KeepTime(defending, seconds / steps);
                KeepTime(attacking, seconds / steps);
                Fly(defending, seconds / steps);
                Fly(attacking, seconds / steps);
            }
        }

        void Fly(List<DartFlight> side, float seconds)
        {
            CloseUp(side);
            for (int i = side.Count - 1; i >= 0; i--)
            {
                if (side[i].Count > 0) continue;
                spare.Push(side[i]);
                side.RemoveAt(i);
            }
            foreach (DartFlight flight in side) flight.Fly(space, Clock, seconds);
        }

        /// <summary>True once a flight circles its world with the rest, so that its Darts can take their places.</summary>
        public static bool Parked(DartFlight flight)
        {
            if (flight.Task == FlightTask.Orbit) return flight.Plan.Route.EndsInOrbit;
            return flight.Back;
        }

        // Those who are too many on an oval, or without an enemy there, leave it: for the other one where there is room and an
        // enemy, or else home. Those who wait in the orbit come in as there is room.
        void Rearrange(List<DartFlight> side)
        {
            if (ovalCount < 2 || !begun) return;
            for (int i = 0; i < side.Count; i++)
            {
                DartFlight flight = side[i];
                if (flight.Count == 0) continue;
                if (flight.Task == FlightTask.Orbit)
                {
                    if (flight.Circles && Clock >= flight.Asks)
                    {
                        flight.Asks = Clock + AsksEvery;
                        Engage(flight);
                    }
                    continue;
                }
                if (flight.Task != FlightTask.Fights) continue;
                int oval = flight.Plan.Oval, other = 1 - oval;
                if (Flying(flight.Defends, oval) <= Room(flight.Defends, oval))
                {
                    flight.Alone = Clock;
                    continue;
                }
                float looks = Clock - flight.Alone - Patience;
                if (looks < 0f || Clock < flight.Asks) continue;
                flight.Asks = Clock + AsksEvery;
                if (Flying(flight.Defends, other) < Room(flight.Defends, other))
                {
                    FlightPlan plan = planner.ToOval(space, flight, side, ovals[other], other, Clock, First(flight.Defends), float.NegativeInfinity);
                    if (plan.Cost > GoodWay + Settles * looks) continue;
                    flight.Take(plan, 0.6f, space.Clear);
                }
                else if (MayLeave(flight)) LeaveForHome(flight, side, GoodWayHome + Settles * looks);
            }
        }

        // Has a flight leave the battle before it ends.
        bool LeaveForHome(DartFlight flight, List<DartFlight> side, float most)
        {
            bool fights = flight.Task is FlightTask.Joins or FlightTask.Fights;
            FlightPlan plan = planner.ToOrbit(space, flight, side, Clock, fights ? FromBattleSpeed : ComesIn, fights ? FromBattle : LandsGently, 0);
            if (!plan.Found || plan.Cost > most) return false;
            flight.Take(plan, 0.6f, space.Clear);
            flight.Done = true;
            return true;
        }

        // In a small battle every flight keeps its turn, whoever else is still there: hurrying or dawdling a little, it meets
        // the enemy who has the same turn just as somebody is to fall.
        void KeepTime(List<DartFlight> side, float seconds)
        {
            if (ovalCount != 1) return;
            foreach (DartFlight flight in side)
            {
                if (flight.Task != FlightTask.Fights || flight.Count == 0) continue;
                float off = MathF.IEEERemainder(flight.Plan.Middle - First(flight.Defends), ovals[0].Follows);
                flight.Plan.Middle -= Math.Clamp(off, -MakesUp * seconds, MakesUp * seconds);
            }
        }

        // What is left of a flight takes the empty seats of the nearest one that flies the same way.
        void CloseUp(List<DartFlight> side)
        {
            if (ovalCount == 1) return;
            for (int i = 0; i < side.Count; i++)
            {
                DartFlight flight = side[i];
                if (flight.Count == 0 || flight.Count > Scraps || !(flight.Task is FlightTask.Fights or FlightTask.Home) || flight.Circles) continue;
                DartFlight nearest = null;
                float least = Joinable;
                foreach (DartFlight other in side)
                {
                    if (other == flight || other.Count == 0 || other.Task != flight.Task || other.Count + flight.Count > FlightSeats.Most || other.Circles) continue;
                    float apart = Vector2.Distance(other.Position, flight.Position);
                    if (apart >= least || MathF.Cos(other.Heading - flight.Heading) < SameWay || !Trails(flight, other)) continue;
                    least = apart;
                    nearest = other;
                }
                if (nearest == null) continue;
                while (flight.Count > 0) nearest.Join(flight.Members[0]);
            }
        }

        // Whether all of a flight are close to the way another one has just come.
        static bool Trails(DartFlight flight, DartFlight other)
        {
            foreach (FlownDart dart in flight.Members)
            {
                other.Find(dart.Pilot.Position, out float back, out float aside);
                if (back > Joinable || MathF.Abs(aside) > FromBeside) return false;
            }
            return true;
        }

        /// <summary>How many seconds are left of the battle.</summary>
        internal float Lasts => ends - Clock;

        /// <summary>Whether the battle is flown on one oval only.</summary>
        internal bool Small => ovalCount == 1;

        /// <summary>How much rather a Dart falls on the oval of a flight because of how many of its side fight there.</summary>
        internal float Crowd(DartFlight flight)
        {
            int oval = flight.Plan.Oval == 0 ? 0 : 1;
            return ovalCount < 2 ? 0f : ThinsOut * On(Side(flight.Defends), oval) / Share(oval);
        }

        /// <summary>How far below the world the ovals of a battle reach, not looking further aside than this.</summary>
        public float ReachBelow(float aside)
        {
            float below = 0f;
            for (int i = 0; i < ovalCount; i++)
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
        float Exit()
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

        DartFlight Rent(List<DartFlight> side, bool defends)
        {
            DartFlight flight = spare.Count > 0 ? spare.Pop() : new DartFlight();
            flight.Defends = defends;
            flight.Line = ovalCount == 1 ? 0f : Lines[made++ % Lines.Length];
            side.Add(flight);
            return flight;
        }

        void Drop(List<DartFlight> side)
        {
            foreach (DartFlight flight in side)
            {
                flight.Clear();
                spare.Push(flight);
            }
            side.Clear();
        }

        void Room(int count)
        {
            if (keys.Length >= count) return;
            keys = new float[2 * count];
            sorted = new FlownDart[2 * count];
        }

        static float Round(float angle) => angle - 2f * MathF.PI * MathF.Floor(angle / (2f * MathF.PI));
    }
}
