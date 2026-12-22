using System;
using System.Collections.Generic;
using System.Globalization;

namespace Squadra.DodgePractice
{
    /// <summary>
    /// Everything about the drill the author tunes: the pulse, the last call, the pace, its ramp and its waves,
    /// salvos, crossfires and incoming Orbs, what hits take from the shield, how long a failed run grounds the player, and rewards.
    /// Distances are in Dart lengths, times in seconds and speeds in Dart lengths per second, along a lane.
    ///
    /// A manoeuvre counts as having taken the Dart to its spot once it is <see cref="ReachAmount"/> of the way
    /// there, so a move started later than <see cref="LatestEscapeLead"/> before a threat arrives is too late.
    /// The last call is the moment just before that: <see cref="LastCallSeconds"/> long at base speed and
    /// shorter in proportion for a faster threat. A threat appears its cue lead before its last call opens,
    /// whatever its speed, so a faster one appears further away. <see cref="Problems"/> says what keeps a tuning
    /// from guaranteeing that every escape started in the last call reaches its spot in time, at every pace it
    /// offers.
    /// </summary>
    public sealed class DodgeTuning
    {
        /// <summary>How far a pulse rolls the Dart, in degrees: a wing raised edge-on.</summary>
        public const double RollDegrees = 90d;

        /// <summary>The energy of a whole shield, in percent.</summary>
        public const int FullShield = 100;

        // Presses tried across each last call, both edges included, when checking a tuning.
        const int WindowSamples = 12;

        // How far short of the reach amount a move may be and still count as there: a press at the last call's
        // very end reaches it exactly, which rounding can leave a hair short.
        const double ReachSlack = 1e-9;

        // ------------------------------------------------------------------ the pulse

        /// <summary>How far Lift and Lower move the Dart from the middle.</summary>
        public double LiftTravel { get; set; } = 0.5d;

        /// <summary>How far the rolls slide the Dart to the side.</summary>
        public double SlideTravel { get; set; } = 0.55d;

        /// <summary>Seconds from a press to the full manoeuvre.</summary>
        public double RiseSeconds { get; set; } = 0.15d;

        /// <summary>Seconds the Dart stays fully moved.</summary>
        public double HoldSeconds { get; set; } = 0.2d;

        /// <summary>Seconds it takes the Dart to come back to the middle, level.</summary>
        public double ReturnSeconds { get; set; } = 0.25d;

        /// <summary>
        /// Seconds before a new move can start in which a press waits for it, rather than being dropped.
        /// </summary>
        public double PressBufferSeconds { get; set; } = 0.12d;

        /// <summary>How far into a manoeuvre, from 0 to 1, the Dart has to be to count as at its spot.</summary>
        public double ReachAmount { get; set; } = 0.5d;

        // ------------------------------------------------------------------ the cue and the last call

        /// <summary>Seconds from a threat's appearance to the opening of its last call: the time to read its cue.</summary>
        public double CueLeadSeconds { get; set; } = 1.2d;

        /// <summary>
        /// Seconds the last call lasts at base speed: the moment just before a threat arrives in which a move that
        /// escapes it still reaches its spot in time and earns an Orb. A faster threat lets it pass sooner, so it
        /// shrinks in proportion to the speed.
        /// </summary>
        public double LastCallSeconds { get; set; } = 0.12d;

        // ------------------------------------------------------------------ the pace

        /// <summary>The speed of a threat launched with no streak.</summary>
        public double BaseSpeed { get; set; } = 5d;

        /// <summary>The fastest a threat is ever launched.</summary>
        public double MaxSpeed { get; set; } = 10d;

        /// <summary>How much faster each point of streak launches threats.</summary>
        public double SpeedPerStreak { get; set; } = 0.25d;

        /// <summary>Seconds between launches with no streak, and before the first.</summary>
        public double StartGap { get; set; } = 2d;

        /// <summary>The shortest time ever planned between launches.</summary>
        public double MinGap { get; set; } = 0.9d;

        /// <summary>How much each point of streak shortens the time between launches.</summary>
        public double GapPerStreak { get; set; } = 0.05d;

        /// <summary>
        /// Seconds left free after the latest valid response to one launch, beyond the Dart's return to the middle,
        /// before the next asks for one.
        /// </summary>
        public double ResponseMargin { get; set; } = 0.15d;

        // ------------------------------------------------------------------ waves

        /// <summary>Launches in a calm stretch, between rushes.</summary>
        public int CalmLaunches { get; set; } = 6;

        /// <summary>Launches in a rush; 0 turns the waves off, for a steady pace at <see cref="GapAt"/>.</summary>
        public int RushLaunches { get; set; } = 5;

        /// <summary>Seconds a calm stretch adds to the streak's time between launches.</summary>
        public double CalmGapExtra { get; set; } = 0.3d;

        /// <summary>Seconds a rush takes off the streak's time between launches, down to the shortest.</summary>
        public double RushGapCut { get; set; } = 0.8d;

        /// <summary>How much faster than the streak's speed a rush launches its threats, up to the fastest.</summary>
        public double RushSpeedUp { get; set; } = 1d;

        /// <summary>
        /// The Dodge level from which the pace comes in waves. Below it the pace is steady at <see cref="GapAt"/>, so
        /// a new player learns the lanes before the first rush; once the level is reached, even partway through a
        /// run, the next launch starts a calm stretch.
        /// </summary>
        public int RushFromLevel { get; set; } = 5;

        // ------------------------------------------------------------------ training drones

        /// <summary>
        /// The Dodge levels from which each drone of a run's standing count flies, rising from 1: with { 1, 3 }, one
        /// drone at level 1 and two from level 3. None turns the drones off, and launches come along every lane, as
        /// they do in a tuning made in code; the drill's tuning asset gives the levels.
        /// </summary>
        public IReadOnlyList<int> DroneLevels { get; set; } = Array.Empty<int>();

        /// <summary>The streaks from each of which one more drone flies, for the run until a hit.</summary>
        public IReadOnlyList<int> DroneStreaks { get; set; } = Array.Empty<int>();

        /// <summary>Launches a drone sends along its lane before it moves to another, when one is free.</summary>
        public int DroneVolleys { get; set; } = 3;

        /// <summary>Seconds a drone flies to its lane, from another or into the drill, or out of the drill.</summary>
        public double DroneMoveSeconds { get; set; } = 1.2d;

        // ------------------------------------------------------------------ the shield

        /// <summary>
        /// How much of its shield's energy a hit costs the Dart, in percent of a whole shield, whether from a bolt or
        /// from a salvo, of which one shot strikes. With 0 for this and for <see cref="BarDrain"/> the shield never
        /// wears down and the drill has no end.
        /// </summary>
        public int BoltDrain { get; set; } = 10;

        /// <summary>How much of its shield's energy a bar's hit costs the Dart, in percent of a whole shield.</summary>
        public int BarDrain { get; set; } = 25;

        /// <summary>
        /// Seconds the player is grounded once a run has failed, its shield gone, before another run can start; 0 lets
        /// one start at once.
        /// </summary>
        public double GroundedSeconds { get; set; } = 300d;

        /// <summary>The energy a hit by a threat of <paramref name="kind"/> takes from the shield, in percent.</summary>
        public int DrainOf(IncomingKind kind)
        {
            switch (kind)
            {
                case IncomingKind.Orb: return 0;
                case IncomingKind.Bar: return BarDrain;
                default: return BoltDrain;
            }
        }

        // ------------------------------------------------------------------ salvos, Orbs and rewards

        /// <summary>The chance that a threat is a salvo, with one way out, rather than a bolt, from 0 to 1.</summary>
        public double SalvoChance { get; set; } = 0.35d;

        /// <summary>
        /// The chance that a threat from ahead that is not a salvo is a bar, escaped by a roll, rather than a
        /// bolt, which any move escapes; from 0 to 1.
        /// </summary>
        public double BarChance { get; set; } = 0.6d;

        /// <summary>The chance that a launch sends an Orb instead of a threat, from 0 to 1; a rush sends none.</summary>
        public double OrbChance { get; set; } = 0.12d;

        /// <summary>
        /// The chance that a threat launched in a calm stretch comes as a crossfire, two threats at once that one
        /// move escapes, from 0 to 1.
        /// </summary>
        public double CrossfireChance { get; set; } = 0.25d;

        /// <summary>The streak from which a calm stretch can send a crossfire.</summary>
        public int CrossfireFromStreak { get; set; } = 10;

        /// <summary>
        /// How far off an incoming Orb's line the Dart may be, as a share of a move's travel, and still catch it.
        /// </summary>
        public double CatchTolerance { get; set; } = 0.1d;

        /// <summary>Dodge experience for every threat that misses the Dart.</summary>
        public int DodgeXp { get; set; } = 10;

        /// <summary>The bonus dodge experience every Orb brings.</summary>
        public int OrbXp { get; set; } = 25;

        /// <summary>The dodge experience for clearing a rush: none of its threats hit the Dart.</summary>
        public int RushXp { get; set; } = 50;

        /// <summary>
        /// The dodge experience each level takes to reach the next, from the first; the level after the last of them
        /// is the last.
        /// </summary>
        public IReadOnlyList<int> XpPerLevel { get; set; } = new[] { 100, 150, 200, 250, 300, 400, 500, 600, 700, 800 };

        /// <summary>The Orbs the practice challenge asks for.</summary>
        public int ChallengeTarget { get; set; } = 10;

        /// <summary>
        /// The streak from which the help for learning, the key hints beside the lanes, stays hidden; a hit,
        /// which resets the streak, brings it back.
        /// </summary>
        public int HelpUntilStreak { get; set; } = 20;

        /// <summary>
        /// How many points of streak apart the streak's milestones stand, which the run calls out as the streak
        /// reaches each: 10 makes them 10, 20, 30 and on; 0 calls out none.
        /// </summary>
        public int StreakMilestone { get; set; } = 10;

        // ------------------------------------------------------------------ derived

        /// <summary>Seconds from a press until the Dart is back in the middle.</summary>
        public double PulseSeconds => RiseSeconds + HoldSeconds + ReturnSeconds;

        /// <summary>
        /// Seconds before a threat arrives at which a move started then just reaches its spot as it arrives: the
        /// end of the last call. Any later and the move is too late.
        /// </summary>
        public double LatestEscapeLead => RiseSeconds * RiseInverse(Math.Min(1d, Math.Max(0d, ReachAmount)));

        /// <summary>
        /// Seconds from the start of a pulse until a new one can cut it short: once it is back below
        /// <see cref="ReachAmount"/> on its way to the middle, where it already counts as centered.
        /// </summary>
        public double FreeAfterSeconds => RiseSeconds + HoldSeconds + ReturnSeconds * EaseInverse(1d - Math.Min(1d, Math.Max(0d, ReachAmount)));

        /// <summary>How long the last call lasts for a threat at <paramref name="speed"/>.</summary>
        public double LastCallSecondsAt(double speed)
        {
            return LastCallSeconds * BaseSpeed / speed;
        }

        /// <summary>Seconds before a threat at <paramref name="speed"/> arrives that its last call opens.</summary>
        public double LastCallLead(double speed)
        {
            return LatestEscapeLead + LastCallSecondsAt(speed);
        }

        /// <summary>The speed of a threat launched at <paramref name="streak"/>, up to the maximum.</summary>
        public double SpeedAt(int streak)
        {
            return Math.Min(MaxSpeed, BaseSpeed + SpeedPerStreak * Math.Max(0, streak));
        }

        /// <summary>
        /// The time planned between launches at <paramref name="streak"/>, down to the minimum: the steady pace,
        /// which the waves stretch and squeeze.
        /// </summary>
        public double GapAt(int streak)
        {
            return Math.Max(MinGap, StartGap - GapPerStreak * Math.Max(0, streak));
        }

        /// <summary>True when the pace comes in waves, calm stretches and rushes: a rush has launches.</summary>
        public bool HasWaves => RushLaunches > 0;

        /// <summary>True when training drones fire the launches, each along the lane it holds.</summary>
        public bool HasDrones => DroneLevels != null && DroneLevels.Count > 0;

        /// <summary>
        /// The drones that fly at <paramref name="level"/> with <paramref name="streak"/>: one for each drone level
        /// reached and each drone streak reached, at most one for each lane; none without drones.
        /// </summary>
        public int DronesAt(int level, int streak)
        {
            if (!HasDrones) return 0;

            int count = 0;
            for (int i = 0; i < DroneLevels.Count; i++)
                if (level >= DroneLevels[i])
                    count++;
            if (DroneStreaks != null)
                for (int i = 0; i < DroneStreaks.Count; i++)
                    if (streak >= DroneStreaks[i])
                        count++;
            return Math.Min(count, DodgeControls.Lanes.Count);
        }

        /// <summary>The time planned between launches in a calm stretch at <paramref name="streak"/>.</summary>
        public double CalmGapAt(int streak)
        {
            return GapAt(streak) + CalmGapExtra;
        }

        /// <summary>The time planned between launches in a rush at <paramref name="streak"/>, down to the minimum.</summary>
        public double RushGapAt(int streak)
        {
            return Math.Max(MinGap, GapAt(streak) - RushGapCut);
        }

        /// <summary>The speed of a threat a rush launches at <paramref name="streak"/>, up to the maximum.</summary>
        public double RushSpeedAt(int streak)
        {
            return Math.Min(MaxSpeed, SpeedAt(streak) + RushSpeedUp);
        }

        /// <summary>How far before the Dart a threat at <paramref name="speed"/> appears.</summary>
        public double SpawnDistance(double speed)
        {
            return speed * (CueLeadSeconds + LastCallLead(speed));
        }

        /// <summary>
        /// How far into its manoeuvre a pulse has taken the Dart <paramref name="elapsed"/> seconds after it began:
        /// leaving at once at full speed and easing into 1, holding, and easing back to 0, where it stays. The
        /// rise starts fast so a press is seen to move the Dart at once.
        /// </summary>
        public double PulseAmount(double elapsed)
        {
            if (elapsed <= 0d) return 0d;
            if (elapsed < RiseSeconds) return Rise(elapsed / RiseSeconds);

            double back = elapsed - RiseSeconds - HoldSeconds;
            if (back <= 0d) return 1d;
            if (back >= ReturnSeconds) return 0d;
            return 1d - Ease(back / ReturnSeconds);
        }

        /// <summary>The pose of a Dart <paramref name="amount"/> of the way into <paramref name="manoeuvre"/>.</summary>
        public DartPose PoseOf(DodgeManoeuvre manoeuvre, double amount)
        {
            if (manoeuvre == DodgeManoeuvre.None || amount <= 0d) return DartPose.Neutral;

            switch (manoeuvre)
            {
                case DodgeManoeuvre.Lift: return new DartPose(manoeuvre, amount, LiftTravel * amount, 0d, 0d);
                case DodgeManoeuvre.Lower: return new DartPose(manoeuvre, amount, -LiftTravel * amount, 0d, 0d);
                case DodgeManoeuvre.RollLeft:
                    return new DartPose(manoeuvre, amount, 0d, -SlideTravel * amount, RollDegrees * amount);
                default:
                    return new DartPose(manoeuvre, amount, 0d, SlideTravel * amount, -RollDegrees * amount);
            }
        }

        /// <summary>
        /// The spot the Dart is at in <paramref name="pose"/>: its manoeuvre's spot once the manoeuvre is at least
        /// <see cref="ReachAmount"/> of the way there, the middle before that.
        /// </summary>
        public DodgeSpot SpotOf(DartPose pose)
        {
            return pose.Amount >= ReachAmount - ReachSlack ? DodgeControls.SpotOf(pose.Manoeuvre) : DodgeSpot.Center;
        }

        /// <summary>
        /// True when a Dart in <paramref name="pose"/> catches an Orb from <paramref name="lane"/> as it arrives: when
        /// it is no further off the Orb's line than <see cref="CatchTolerance"/> of a move's travel. An Orb flies a
        /// bolt's line through the Dart's middle: from the side along the middle row, which a roll slides along and
        /// only a lift or a lower leaves; from below up the middle column, which only a roll leaves; from ahead to the
        /// middle alone, which any move leaves. What is left of a cut return counts by where it puts the Dart, as drawn.
        /// </summary>
        public bool Catches(DodgeLane lane, DartPose pose)
        {
            double offRow = Math.Abs(pose.Lift) / LiftTravel;
            double offColumn = Math.Abs(pose.Slide) / SlideTravel;
            switch (lane)
            {
                case DodgeLane.Left:
                case DodgeLane.Right:
                    return offRow <= CatchTolerance;
                case DodgeLane.Below:
                    return offColumn <= CatchTolerance;
                default:
                    return Math.Max(offRow, offColumn) <= CatchTolerance;
            }
        }

        // Out at full speed, easing into the spot.
        static double Rise(double t)
        {
            double left = 1d - t;
            return 1d - left * left * left;
        }

        // The t from 0 to 1 at which Rise(t) is y.
        static double RiseInverse(double y)
        {
            return 1d - Math.Pow(1d - y, 1d / 3d);
        }

        static double Ease(double t)
        {
            return t * t * (3d - 2d * t);
        }

        // The t from 0 to 1 at which Ease(t) is y.
        static double EaseInverse(double y)
        {
            return 0.5d - Math.Sin(Math.Asin(1d - 2d * y) / 3d);
        }

        // ------------------------------------------------------------------ checking

        /// <summary>
        /// What is wrong with this tuning, empty when nothing is: values out of range, and a pace, the base one or
        /// the cap, at which a move pressed somewhere in a last call, edges included, would not have reached its
        /// spot when the threat arrives.
        /// </summary>
        public IReadOnlyList<string> Problems()
        {
            var problems = new List<string>();
            CheckRanges(problems);
            if (problems.Count > 0) return problems;

            CheckWindow(BaseSpeed, "the base pace", problems);
            CheckWindow(MaxSpeed, "the cap", problems);
            return problems;
        }

        void CheckRanges(List<string> problems)
        {
            Positive(LiftTravel, "Lift travel", problems);
            Positive(SlideTravel, "Slide travel", problems);
            Positive(RiseSeconds, "Rise", problems);
            NotNegative(HoldSeconds, "Hold", problems);
            Positive(ReturnSeconds, "Return", problems);
            NotNegative(PressBufferSeconds, "Press buffer", problems);
            if (!(ReachAmount > 0d && ReachAmount <= 1d)) problems.Add("Reach amount must be above 0 and at most 1.");
            Positive(CueLeadSeconds, "Cue lead", problems);
            Positive(LastCallSeconds, "Last call", problems);
            Positive(BaseSpeed, "Base speed", problems);
            if (!(MaxSpeed >= BaseSpeed)) problems.Add("Max speed must be at least the base speed.");
            NotNegative(SpeedPerStreak, "Speed per streak", problems);
            Positive(MinGap, "Min gap", problems);
            if (!(StartGap >= MinGap)) problems.Add("Start gap must be at least the min gap.");
            NotNegative(GapPerStreak, "Gap per streak", problems);
            NotNegative(ResponseMargin, "Response margin", problems);
            if (CalmLaunches < 1) problems.Add("A calm stretch must have at least one launch.");
            if (RushLaunches < 0) problems.Add("The launches in a rush cannot be negative.");
            NotNegative(CalmGapExtra, "Calm gap extra", problems);
            NotNegative(RushGapCut, "Rush gap cut", problems);
            NotNegative(RushSpeedUp, "Rush speed up", problems);
            if (RushFromLevel < 1) problems.Add("The level that brings rushes must be at least 1.");
            if (!(SalvoChance >= 0d && SalvoChance <= 1d)) problems.Add("Salvo chance must be between 0 and 1.");
            if (!(BarChance >= 0d && BarChance <= 1d)) problems.Add("Bar chance must be between 0 and 1.");
            if (!(OrbChance >= 0d && OrbChance <= 1d)) problems.Add("Orb chance must be between 0 and 1.");
            if (!(CrossfireChance >= 0d && CrossfireChance <= 1d)) problems.Add("Crossfire chance must be between 0 and 1.");
            if (CrossfireFromStreak < 0) problems.Add("The streak that brings crossfires cannot be negative.");
            if (!(CatchTolerance >= 0d && CatchTolerance < ReachAmount))
                problems.Add("Catch tolerance must be from 0 up to, not including, the reach amount.");
            if (BoltDrain < 0 || BoltDrain > FullShield || BarDrain < 0 || BarDrain > FullShield)
                problems.Add("What a hit takes from the shield must be between 0 and 100 percent.");
            NotNegative(GroundedSeconds, "Grounded seconds", problems);
            if (DodgeXp < 0 || OrbXp < 0 || RushXp < 0) problems.Add("Experience awards cannot be negative.");
            if (ChallengeTarget < 1) problems.Add("The challenge target must be at least one Orb.");
            if (HelpUntilStreak < 0) problems.Add("The streak that hides the help cannot be negative.");
            if (StreakMilestone < 0) problems.Add("The streak between milestones cannot be negative.");

            if (DroneLevels == null) problems.Add("The levels that bring drones are missing.");
            else if (DroneLevels.Count > 0)
            {
                if (DroneLevels[0] != 1) problems.Add("The first drone must fly from level 1, or no launch could come.");
                for (int i = 1; i < DroneLevels.Count; i++)
                    if (DroneLevels[i] < DroneLevels[i - 1])
                    {
                        problems.Add("The levels that bring drones must not fall.");
                        break;
                    }
            }

            if (DroneStreaks == null) problems.Add("The streaks that bring drones are missing.");
            else
                for (int i = 0; i < DroneStreaks.Count; i++)
                    if (DroneStreaks[i] < 0)
                    {
                        problems.Add("The streaks that bring drones cannot be negative.");
                        break;
                    }

            if (DroneVolleys < 1) problems.Add("A drone must send at least one launch before it moves.");
            NotNegative(DroneMoveSeconds, "Drone move seconds", problems);

            IReadOnlyList<int> perLevel = XpPerLevel;
            if (perLevel == null) problems.Add("The experience per level is missing.");
            else
                for (int i = 0; i < perLevel.Count; i++)
                    if (perLevel[i] <= 0)
                    {
                        problems.Add("Every level must take some experience to reach the next.");
                        break;
                    }
        }

        void CheckWindow(double speed, string pace, List<string> problems)
        {
            // A press as the last call opens is the earliest before the arrival, one as it ends the latest.
            double earliest = LastCallLead(speed);
            double latest = LatestEscapeLead;
            for (int i = 0; i <= WindowSamples; i++)
            {
                double lead = earliest + (latest - earliest) * i / WindowSamples;
                if (PulseAmount(lead) >= ReachAmount - ReachSlack) continue;

                problems.Add("At " + pace + ", a move pressed " + lead.ToString("0.###", CultureInfo.InvariantCulture)
                    + " s before a threat arrives is in its last call but does not reach its spot in time.");
                return;
            }
        }

        static void Positive(double value, string name, List<string> problems)
        {
            if (!(value > 0d) || double.IsInfinity(value)) problems.Add(name + " must be above zero.");
        }

        static void NotNegative(double value, string name, List<string> problems)
        {
            if (!(value >= 0d) || double.IsInfinity(value)) problems.Add(name + " cannot be negative.");
        }
    }
}
