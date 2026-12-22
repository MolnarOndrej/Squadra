using System;
using System.Collections.Generic;

namespace Squadra.DodgePractice
{
    /// <summary>
    /// One run of dodge practice: a drill that lasts as long as the Dart's shield, keeping the Dart in the middle while
    /// bolts, salvos and, now and then, Orbs approach along four lanes. A fresh press of a direction starts a pulse: the Dart moves to
    /// the manoeuvre's spot and back to the middle on its own, whether the key is held or not, and a held key
    /// never repeats it. One pulse counts at a time. A new one can start once the one under way is back below the
    /// reach amount, where it already counts as centered, and cuts the rest of its return short; a press a little
    /// earlier than that waits for that moment and starts its pulse then, the latest such press replacing any
    /// earlier one; a press earlier still is dropped.
    ///
    /// Each launch's outcome is decided the moment it reaches the Dart, against the spot the Dart is at then: a
    /// threat that covers that spot hits, one that leaves it open misses. A bolt can be escaped more than one way,
    /// a salvo only by the move into its gap. A miss earns dodge experience and one more in the streak, or two and
    /// an Orb when a move that escapes it was started in its last call, the moment just before it arrives; a hit resets the streak and the
    /// pace for new launches (the next threat comes at base speed after the starting gap, while those already on
    /// their way keep theirs); an Orb is caught by a Dart still on its line. As the streak rises, launches come faster and closer
    /// together, but never so close that one asks for a response before the latest valid response to the one
    /// before could have returned the Dart to the middle.
    ///
    /// Every hit takes energy from the shield, a bar more than a bolt, and nothing gives it back within a run. The hit
    /// that takes the last of it breaks the shield and ends the run there and then: whatever is still on its way is
    /// called off without an outcome, nothing more is launched and no press starts a move. Time still passes, for what
    /// is shown to play out.
    ///
    /// With waves on, the pace alternates a calm stretch, launches a little further apart than the streak's pace,
    /// and a rush, closer together and faster, that sends threats only. A rush is cleared, for its own experience,
    /// when its last threat reaches the Dart and none of its threats has hit; a hit ends a rush at once and starts a
    /// fresh calm stretch. A launch can send a crossfire, two threats along two lanes that reach the Dart together
    /// and that one move escapes; each counts as its own outcome, and the two as one launch of their stretch.
    ///
    /// With training drones, every launch comes along a lane that a drone holds and is ready to fire along: as many
    /// drones fly as the level and the streak bring, each sending a few launches before it moves on to another lane,
    /// sending nothing while it flies (<see cref="DodgeDrones"/>). A launch due while no drone is ready waits for one,
    /// so drones only ever hold a launch back.
    ///
    /// Time only moves through <see cref="Advance"/> and <see cref="AdvanceTo"/>, and every event is taken at its
    /// own moment, so one large step gives the same outcomes as many small ones. Within one moment, outcomes come
    /// before launches. Experience and challenge credit go to the session's <see cref="DodgeProgress"/>; the
    /// streak, the run's Orbs and how much experience it earned belong to the run.
    /// </summary>
    public sealed class DodgeRun
    {
        readonly DodgeTuning tuning;
        readonly DodgeProgress progress;
        readonly IDodgeLaunches launches;
        readonly DodgeDrones drones;
        readonly List<Incoming> inFlight = new List<Incoming>();
        readonly bool[] held = new bool[DodgeControls.Keys.Count];

        DodgeManoeuvre pulse;
        double pulseStart;
        DodgeManoeuvre cut;
        double cutStart;
        DodgeManoeuvre waiting;
        bool hasWaiting;
        double nextLaunch;
        double launchFloor;
        bool waitingForDrone;
        double lastLaunch;
        double freeFrom;
        DodgeVolley pending;
        bool hasPending;
        bool rushing;
        int stretchLaunches;
        int rushes;
        int spoiledRush;
        bool paceReset;
        int launched;
        readonly int bestBefore;
        bool beatBest;

        /// <summary>A fresh run: the Dart centered, no streak, no Orbs, the base pace and the starting gap.</summary>
        public DodgeRun(DodgeTuning tuning, DodgeProgress progress, IDodgeLaunches launches)
        {
            this.tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            this.progress = progress ?? throw new ArgumentNullException(nameof(progress));
            this.launches = launches ?? throw new ArgumentNullException(nameof(launches));
            nextLaunch = tuning.StartGap;
            launchFloor = nextLaunch;
            bestBefore = progress.BestStreak;
            drones = new DodgeDrones(tuning, progress.Level);
        }

        public DodgeTuning Tuning => tuning;

        /// <summary>The session's dodge experience and challenge credit, which this run adds to.</summary>
        public DodgeProgress Progress => progress;

        /// <summary>Seconds since the run began.</summary>
        public double Time { get; private set; }

        /// <summary>The run's streak: one for each safe dodge, two for a last-call dodge, back to zero on a hit.</summary>
        public int Streak { get; private set; }

        /// <summary>The longest the run's streak has been.</summary>
        public int LongestStreak { get; private set; }

        /// <summary>The Orbs earned in this run.</summary>
        public int Orbs { get; private set; }

        /// <summary>The dodge experience earned in this run, all of which the session's progress has taken in.</summary>
        public int Xp { get; private set; }

        /// <summary>The shield's energy, in percent: whole at the start, less with every hit.</summary>
        public int ShieldEnergy { get; private set; } = DodgeTuning.FullShield;

        /// <summary>
        /// True once a hit has taken the last of the shield's energy, or the player has left (<see cref="Leave"/>): the run
        /// has ended.
        /// </summary>
        public bool Over { get; private set; }

        /// <summary>The Dodge level of the session's experience.</summary>
        public DodgeLevel Level => progress.CurrentLevel;

        /// <summary>True while the help for learning shows: below the streak that hides it.</summary>
        public bool ShowsHelp => Streak < tuning.HelpUntilStreak;

        /// <summary>
        /// The speed the next threat would be launched at now: the base speed for the first after a hit, faster in a
        /// rush.
        /// </summary>
        public double NextSpeed => paceReset ? tuning.BaseSpeed : rushing ? tuning.RushSpeedAt(Streak) : tuning.SpeedAt(Streak);

        /// <summary>
        /// True while the launches to come belong to a rush: from the calm stretch's last launch until the rush's
        /// last, or a hit, ends it.
        /// </summary>
        public bool Rushing => rushing;

        // The pace comes in waves once the session's Dodge level has reached the tuning's level for rushes.
        bool Waves => tuning.HasWaves && progress.Level >= tuning.RushFromLevel;

        /// <summary>
        /// When the next launch is planned, never once the run is over; a launch can be held back so it never crowds the
        /// one before.
        /// </summary>
        public double NextLaunch => nextLaunch;

        /// <summary>
        /// Bolts, salvos and Orbs on their way, in launch order. Each leaves the list once it reaches the Dart, and all
        /// of them as the run ends.
        /// </summary>
        public IReadOnlyList<Incoming> InFlight => inFlight;

        /// <summary>
        /// The run's training drones, by slot, whether in the drill or not (<see cref="DodgeDrone.InDrillAt"/>); none
        /// is ever in it without drone levels.
        /// </summary>
        public IReadOnlyList<DodgeDrone> Drones => drones.All;

        /// <summary>The Dart's pose now.</summary>
        public DartPose Pose => PoseAt(Time);

        /// <summary>True while a pulse is under way.</summary>
        public bool PulseActive => PulseActiveAt(Time);

        /// <summary>True while a press waits for the pulse under way to be cut short.</summary>
        public bool PressWaiting => hasWaiting;

        /// <summary>Raised when a fresh press starts a pulse, at once or after waiting.</summary>
        public event Action<DodgeManoeuvre> ManoeuvreStarted;

        /// <summary>
        /// Raised when a fresh press will never start its pulse: made too early in the pulse under way to wait for
        /// it, replaced while waiting by a later press, or still waiting as the run ends.
        /// </summary>
        public event Action<DodgeManoeuvre> PressDropped;

        /// <summary>Raised when a bolt, a salvo or an Orb appears; twice for a crossfire, in launch order.</summary>
        public event Action<Incoming> Launched;

        /// <summary>Raised when a calm stretch's last launch has gone out: the launches to come are a rush.</summary>
        public event Action RushStarting;

        /// <summary>Raised once for each bolt, salvo or Orb, when it reaches the Dart, after the run has counted it.</summary>
        public event Action<DodgeOutcome> Resolved;

        // ------------------------------------------------------------------ input

        /// <summary>True while <paramref name="key"/> is held.</summary>
        public bool IsHeld(DodgeKey key)
        {
            return held[(int)key];
        }

        /// <summary>
        /// A key goes down now. Only a fresh press of its direction (neither key of the direction already held)
        /// does anything. It starts a pulse at once when none is under way or the one under way is free to be cut
        /// short; it waits when that moment is no more than the press buffer away, replacing any press already
        /// waiting; otherwise it is dropped. A pulse that starts in a threat's last call, toward a spot it leaves
        /// open, qualifies it for an Orb, however long its press waited. Once the run is over it only counts as held.
        /// </summary>
        public void Press(DodgeKey key)
        {
            DodgeManoeuvre manoeuvre = DodgeControls.ManoeuvreOf(key);
            if (held[(int)key]) return;

            bool fresh = !DirectionHeld(manoeuvre);
            held[(int)key] = true;
            if (!fresh || Over) return;

            if (!PulseActiveAt(Time) || Time >= FreeAt)
            {
                StartPulse(manoeuvre);
                return;
            }

            if (FreeAt - Time <= tuning.PressBufferSeconds)
            {
                if (hasWaiting) PressDropped?.Invoke(waiting);
                waiting = manoeuvre;
                hasWaiting = true;
                return;
            }

            PressDropped?.Invoke(manoeuvre);
        }

        // When the pulse under way can be cut short.
        double FreeAt => pulseStart + tuning.FreeAfterSeconds;

        // The pulse starts now; the return of one under way goes on only as what is left of it.
        void StartPulse(DodgeManoeuvre manoeuvre)
        {
            cut = PulseActiveAt(Time) ? pulse : DodgeManoeuvre.None;
            cutStart = pulseStart;
            pulse = manoeuvre;
            pulseStart = Time;
            foreach (Incoming incoming in inFlight)
            {
                if (incoming.InLastCallAt(Time) && incoming.EscapedBy(manoeuvre))
                    incoming.Qualified = true;
            }

            ManoeuvreStarted?.Invoke(manoeuvre);
        }

        /// <summary>
        /// A key goes down while the run takes no directions, as under the pause menu: it counts as held, so it
        /// must be released before it can start a pulse, but starts nothing.
        /// </summary>
        public void Hold(DodgeKey key)
        {
            held[(int)key] = true;
        }

        /// <summary>A key comes up. The pulse it started, if any, carries on to its end.</summary>
        public void Release(DodgeKey key)
        {
            held[(int)key] = false;
        }

        bool DirectionHeld(DodgeManoeuvre manoeuvre)
        {
            for (int i = 0; i < held.Length; i++)
                if (held[i] && DodgeControls.ManoeuvreOf((DodgeKey)i) == manoeuvre)
                    return true;
            return false;
        }

        // ------------------------------------------------------------------ pose

        /// <summary>
        /// The Dart's pose at <paramref name="time"/>, from the latest pulse started by then, the middle once it
        /// has ended, with what is left of a return it cut short.
        /// </summary>
        public DartPose PoseAt(double time)
        {
            DartPose pose = PulseActiveAt(time) ? tuning.PoseOf(pulse, tuning.PulseAmount(time - pulseStart)) : DartPose.Neutral;
            double left = cut != DodgeManoeuvre.None && time >= pulseStart ? tuning.PulseAmount(time - cutStart) : 0d;
            if (left <= 0d) return pose;

            DartPose rest = tuning.PoseOf(cut, left);
            return new DartPose(pose.Manoeuvre, pose.Amount, pose.Lift + rest.Lift, pose.Slide + rest.Slide,
                pose.Roll + rest.Roll, left);
        }

        bool PulseActiveAt(double time)
        {
            return pulse != DodgeManoeuvre.None && time >= pulseStart && time - pulseStart < tuning.PulseSeconds;
        }

        // ------------------------------------------------------------------ time

        /// <summary>Lets <paramref name="seconds"/> pass, taking every launch and outcome at its own moment.</summary>
        public void Advance(double seconds)
        {
            if (seconds > 0d) AdvanceTo(Time + seconds);
        }

        /// <summary>
        /// Lets time pass up to <paramref name="time"/>, taking every waiting press, launch and outcome due by then
        /// at its own moment, those due right now included. A time already past changes nothing. Within one
        /// moment a waiting press starts its pulse first, as its key went down earlier.
        /// </summary>
        public void AdvanceTo(double time)
        {
            if (time < Time) return;

            while (true)
            {
                Incoming next = EarliestCrossing();
                double crossing = next != null ? next.CrossingTime : double.PositiveInfinity;
                double start = hasWaiting ? FreeAt : double.PositiveInfinity;
                double moment = Math.Min(start, Math.Min(crossing, nextLaunch));
                if (moment > time || double.IsPositiveInfinity(moment)) break; // nothing is to come once the run is over

                Time = Math.Max(Time, moment);
                if (start <= crossing && start <= nextLaunch)
                {
                    hasWaiting = false;
                    StartPulse(waiting);
                }
                else if (crossing <= nextLaunch) Resolve(next);
                else Launch();
            }

            Time = time;
        }

        Incoming EarliestCrossing()
        {
            Incoming earliest = null;
            foreach (Incoming incoming in inFlight)
                if (earliest == null || incoming.CrossingTime < earliest.CrossingTime)
                    earliest = incoming;
            return earliest;
        }

        // A launch is held back until whatever it sends would ask for attention no earlier than the latest valid
        // response to the one before leaves the Dart free: a threat asks from the opening of its last call, an Orb
        // from the moment it reaches the Dart. It is also held back until a drone is ready to send it; one drawn
        // for a drone that has since been sent away is drawn again.
        void Launch()
        {
            // A drone due to move that found no lane free at its last outcome may find one now.
            drones.Settle(Time, tuning.DronesAt(progress.Level, Streak));
            IReadOnlyList<DodgeLane> lanes = drones.ReadyLanes(Time);
            if (hasPending && !Along(pending, lanes)) hasPending = false;
            if (lanes.Count == 0)
            {
                waitingForDrone = true;
                nextLaunch = WhenDroneReady();
                return;
            }

            waitingForDrone = false;
            if (!hasPending)
            {
                pending = launches.Next(tuning, Streak, rushing, lanes);
                if (!Along(pending, lanes))
                    throw new InvalidOperationException("A launch came along a lane no ready training drone holds.");
                hasPending = true;
            }

            double speed = NextSpeed;
            double spawnDistance = tuning.SpawnDistance(speed);
            bool orb = pending.First.Kind == IncomingKind.Orb;
            double attention = orb ? spawnDistance / speed : spawnDistance / speed - tuning.LastCallLead(speed);
            double earliest = freeFrom - attention;
            if (earliest > Time)
            {
                nextLaunch = earliest;
                return;
            }

            hasPending = false;
            if (!orb) paceReset = false;
            int rush = rushing ? rushes : 0;
            var incoming = new Incoming(++launched, pending.First, speed, Time, tuning, rush);
            incoming.Drone = drones.Send(incoming.Lane, incoming.CrossingTime);
            inFlight.Add(incoming);
            Incoming partner = null;
            if (pending.IsCrossfire)
            {
                // Launched together at one speed, the two reach the Dart together: one response answers both.
                partner = new Incoming(++launched, pending.Second, speed, Time, tuning, rush);
                partner.Drone = drones.Send(partner.Lane, partner.CrossingTime);
                incoming.Partner = partner;
                partner.Partner = incoming;
                inFlight.Add(partner);
            }

            // The latest valid dodge is pressed before the threat reaches the Dart, so its pulse is over a
            // pulse after the crossing at the latest. An Orb needs the Dart centered only as it arrives.
            freeFrom = !orb
                ? incoming.CrossingTime + tuning.PulseSeconds + tuning.ResponseMargin
                : incoming.CrossingTime + tuning.ResponseMargin;
            lastLaunch = Time;
            bool rushStarts = CountLaunch(partner ?? incoming);
            nextLaunch = Time + PlannedGap();
            launchFloor = nextLaunch;
            Launched?.Invoke(incoming);
            if (partner != null) Launched?.Invoke(partner);
            if (rushStarts) RushStarting?.Invoke();
        }

        // True when everything the volley sends comes along one of the lanes.
        static bool Along(DodgeVolley volley, IReadOnlyList<DodgeLane> lanes)
        {
            if (!Contains(lanes, volley.First.Lane)) return false;
            return !volley.IsCrossfire || Contains(lanes, volley.Second.Lane);
        }

        static bool Contains(IReadOnlyList<DodgeLane> lanes, DodgeLane lane)
        {
            for (int i = 0; i < lanes.Count; i++)
                if (lanes[i] == lane)
                    return true;
            return false;
        }

        // The next launch, held back for a drone: when the first can be ready, never before the pace allows. A drone
        // is never ready now when none is, but should that ever fail, the launch waits for the next outcome rather
        // than being tried again at this same moment forever.
        double WhenDroneReady()
        {
            double ready = Math.Max(launchFloor, drones.ReadyAt(Time));
            return ready > Time ? ready : double.PositiveInfinity;
        }

        // Counts a launch toward the stretch under way, given the last threat or Orb it sent. True when it completes a
        // calm stretch, so a rush comes next; one that completes a rush marks its last threat.
        bool CountLaunch(Incoming last)
        {
            if (!Waves) return false;

            stretchLaunches++;
            if (rushing)
            {
                if (stretchLaunches < tuning.RushLaunches) return false;

                last.EndsRush = true;
                rushing = false;
                stretchLaunches = 0;
                return false;
            }

            if (stretchLaunches < tuning.CalmLaunches) return false;

            rushing = true;
            rushes++;
            stretchLaunches = 0;
            return true;
        }

        double PlannedGap()
        {
            if (!Waves) return tuning.GapAt(Streak);
            return rushing ? tuning.RushGapAt(Streak) : tuning.CalmGapAt(Streak);
        }

        // A hit ends a rush at once and starts a fresh calm stretch. A crossfire waiting to launch comes as its first
        // threat alone, as the streak that allowed it is gone.
        void EndWave(Incoming hit)
        {
            if (hit.Rush > 0) spoiledRush = hit.Rush;
            rushing = false;
            stretchLaunches = 0;
            if (hasPending && pending.IsCrossfire) pending = new DodgeVolley(pending.First);
        }

        void Resolve(Incoming incoming)
        {
            inFlight.Remove(incoming);
            incoming.Resolved = true;
            DartPose pose = PoseAt(incoming.CrossingTime);
            int streakBefore = Streak;
            bool brokeShield = false;

            DodgeResult result;
            int xp = 0;
            if (incoming.Kind == IncomingKind.Orb)
            {
                // Caught by a Dart still on the Orb's line, wherever a move along it has taken it.
                result = tuning.Catches(incoming.Lane, pose) ? DodgeResult.Caught : DodgeResult.Missed;
                if (result == DodgeResult.Caught) xp = EarnOrb();
            }
            else if (incoming.Covers(tuning.SpotOf(pose)))
            {
                result = DodgeResult.Hit;
                Streak = 0;
                // The pace starts over: the next threat comes at base speed, whatever its elders earn meanwhile,
                // the starting gap after the latest launch.
                paceReset = true;
                nextLaunch = Math.Max(Time, lastLaunch + tuning.StartGap);
                launchFloor = nextLaunch;
                EndWave(incoming);
                ShieldEnergy = Math.Max(0, ShieldEnergy - tuning.DrainOf(incoming.Kind));
                brokeShield = ShieldEnergy == 0;
            }
            else
            {
                xp = tuning.DodgeXp;
                progress.AddXp(xp);
                if (incoming.Qualified)
                {
                    result = DodgeResult.LastCallDodged;
                    Streak += 2;
                    xp += EarnOrb();
                }
                else
                {
                    result = DodgeResult.Dodged;
                    Streak += 1;
                }
            }

            bool rushCleared = incoming.EndsRush && result != DodgeResult.Hit && incoming.Rush != spoiledRush;
            if (rushCleared)
            {
                progress.AddXp(tuning.RushXp);
                xp += tuning.RushXp;
            }

            Xp += xp;

            int milestone = 0;
            bool newBest = false;
            if (Streak > streakBefore)
            {
                progress.RecordStreak(Streak);
                LongestStreak = Math.Max(LongestStreak, Streak);

                // The highest milestone this outcome's streak reached or stepped over.
                int every = tuning.StreakMilestone;
                if (every > 0 && Streak / every > streakBefore / every) milestone = Streak / every * every;

                newBest = !beatBest && bestBefore > 0 && Streak > bestBefore;
                beatBest |= newBest;
            }

            if (brokeShield) End();
            else
            {
                // The drones follow the outcome: those free to move or leave go now, and the level and streak may bring
                // or send away some. A launch waiting for a drone looks again at when one is ready.
                drones.Settle(Time, tuning.DronesAt(progress.Level, Streak));
                if (waitingForDrone) nextLaunch = WhenDroneReady();
            }

            Resolved?.Invoke(new DodgeOutcome(incoming, result, xp, Streak, milestone, newBest, rushCleared,
                ShieldEnergy, brokeShield));
        }

        /// <summary>
        /// The player leaves the drill now, whatever the shield still holds: the run is over, and nothing more is launched
        /// or reaches the Dart. What it earned stays. Once the run is over it changes nothing.
        /// </summary>
        public void Leave()
        {
            if (!Over) End();
        }

        // The shield is gone or the player is, so nothing may reach the Dart any more: the drones hold their lanes and
        // their fire, what they sent is called off, a crossfire's other threat arriving at this same moment included, and
        // the move under way, if any, is the last.
        void End()
        {
            Over = true;
            rushing = false;
            inFlight.Clear();
            hasPending = false;
            waitingForDrone = false;
            nextLaunch = double.PositiveInfinity;
            launchFloor = nextLaunch;
            if (!hasWaiting) return;

            hasWaiting = false;
            PressDropped?.Invoke(waiting);
        }

        int EarnOrb()
        {
            Orbs++;
            progress.AddXp(tuning.OrbXp);
            progress.AddChallengeCredit();
            return tuning.OrbXp;
        }
    }
}
