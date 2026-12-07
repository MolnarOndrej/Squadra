using System;
using System.Collections.Generic;

namespace Squadra.DodgePractice
{
    /// <summary>
    /// One run of dodge practice: an endless drill that keeps the Dart in the middle while bolts, salvos and, now
    /// and then, Orbs approach along four lanes. A fresh press of a direction starts a pulse: the Dart moves to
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
    /// their way keep theirs); an Orb is caught by a centered Dart. As the streak rises, launches come faster and closer
    /// together, but never so close that one asks for a response before the latest valid response to the one
    /// before could have returned the Dart to the middle.
    ///
    /// Time only moves through <see cref="Advance"/> and <see cref="AdvanceTo"/>, and every event is taken at its
    /// own moment, so one large step gives the same outcomes as many small ones. Within one moment, a waiting press
    /// starts first, then last calls open, then outcomes come, then launches. Experience and challenge credit go to the session's <see cref="DodgeProgress"/>; the
    /// streak and the run's Orbs belong to the run.
    /// </summary>
    public sealed class DodgeRun
    {
        readonly DodgeTuning tuning;
        readonly DodgeProgress progress;
        readonly IDodgeLaunches launches;
        readonly List<Incoming> inFlight = new List<Incoming>();
        readonly bool[] held = new bool[DodgeControls.Keys.Count];

        DodgeManoeuvre pulse;
        double pulseStart;
        DodgeManoeuvre cut;
        double cutStart;
        DodgeManoeuvre waiting;
        bool hasWaiting;
        double nextLaunch;
        double lastLaunch;
        double freeFrom;
        DodgeLaunch pending;
        bool hasPending;
        bool paceReset;
        int launched;

        /// <summary>A fresh run: the Dart centered, no streak, no Orbs, the base pace and the starting gap.</summary>
        public DodgeRun(DodgeTuning tuning, DodgeProgress progress, IDodgeLaunches launches)
        {
            this.tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            this.progress = progress ?? throw new ArgumentNullException(nameof(progress));
            this.launches = launches ?? throw new ArgumentNullException(nameof(launches));
            nextLaunch = tuning.StartGap;
        }

        public DodgeTuning Tuning => tuning;

        /// <summary>The session's dodge experience and challenge credit, which this run adds to.</summary>
        public DodgeProgress Progress => progress;

        /// <summary>Seconds since the run began.</summary>
        public double Time { get; private set; }

        /// <summary>The run's streak: one for each safe dodge, two for a last-call dodge, back to zero on a hit.</summary>
        public int Streak { get; private set; }

        /// <summary>The Orbs earned in this run.</summary>
        public int Orbs { get; private set; }

        /// <summary>The Dodge level of the session's experience.</summary>
        public DodgeLevel Level => progress.LevelWith(tuning);

        /// <summary>True while the help for learning shows: below the streak that hides it.</summary>
        public bool ShowsHelp => Streak < tuning.HelpUntilStreak;

        /// <summary>The speed the next threat would be launched at now: the base speed for the first after a hit.</summary>
        public double NextSpeed => paceReset ? tuning.BaseSpeed : tuning.SpeedAt(Streak);

        /// <summary>When the next launch is planned; a launch can be held back so it never crowds the one before.</summary>
        public double NextLaunch => nextLaunch;

        /// <summary>Bolts, salvos and Orbs on their way, in launch order. Each leaves the list once it reaches the Dart.</summary>
        public IReadOnlyList<Incoming> InFlight => inFlight;

        /// <summary>The Dart's pose now.</summary>
        public DartPose Pose => PoseAt(Time);

        /// <summary>True while a pulse is under way.</summary>
        public bool PulseActive => PulseActiveAt(Time);

        /// <summary>True while a press waits for the pulse under way to be cut short.</summary>
        public bool PressWaiting => hasWaiting;

        /// <summary>
        /// The threat that asks for the next response: of the threats whose last call has not yet ended, the one that
        /// reaches the Dart first. The pace lets only one ask at a time. Null when none does; never an Orb.
        /// </summary>
        public Incoming Awaiting
        {
            get
            {
                Incoming awaiting = null;
                foreach (Incoming incoming in inFlight)
                {
                    if (incoming.IsThreat && Time <= incoming.LastCallCloses
                        && (awaiting == null || incoming.CrossingTime < awaiting.CrossingTime))
                        awaiting = incoming;
                }

                return awaiting;
            }
        }

        /// <summary>Raised when a fresh press starts a pulse, at once or after waiting.</summary>
        public event Action<DodgeManoeuvre> ManoeuvreStarted;

        /// <summary>
        /// Raised when a fresh press will never start its pulse: made too early in the pulse under way to wait for
        /// it, or replaced while waiting by a later press.
        /// </summary>
        public event Action<DodgeManoeuvre> PressDropped;

        /// <summary>Raised when a bolt, a salvo or an Orb appears.</summary>
        public event Action<Incoming> Launched;

        /// <summary>Raised once for each threat, at the moment its last call opens; never for an Orb.</summary>
        public event Action<Incoming> LastCallOpened;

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
        /// open, qualifies it for an Orb, however long its press waited.
        /// </summary>
        public void Press(DodgeKey key)
        {
            DodgeManoeuvre manoeuvre = DodgeControls.ManoeuvreOf(key);
            if (held[(int)key]) return;

            bool fresh = !DirectionHeld(manoeuvre);
            held[(int)key] = true;
            if (!fresh) return;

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
        /// Lets time pass up to <paramref name="time"/>, taking every waiting press, last call, launch and outcome
        /// due by then at its own moment, those due right now included. A time already past changes nothing. Within
        /// one moment a waiting press starts its pulse first, as its key went down earlier, then last calls open,
        /// so a pulse starting right then counts in them.
        /// </summary>
        public void AdvanceTo(double time)
        {
            if (time < Time) return;

            while (true)
            {
                Incoming next = EarliestCrossing();
                double crossing = next != null ? next.CrossingTime : double.PositiveInfinity;
                Incoming calling = EarliestUnannounced();
                double opening = calling != null ? calling.LastCallOpens : double.PositiveInfinity;
                double start = hasWaiting ? FreeAt : double.PositiveInfinity;
                double moment = Math.Min(Math.Min(start, opening), Math.Min(crossing, nextLaunch));
                if (moment > time) break;

                Time = Math.Max(Time, moment);
                if (start <= opening && start <= crossing && start <= nextLaunch)
                {
                    hasWaiting = false;
                    StartPulse(waiting);
                }
                else if (opening <= crossing && opening <= nextLaunch)
                {
                    calling.LastCallAnnounced = true;
                    LastCallOpened?.Invoke(calling);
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

        Incoming EarliestUnannounced()
        {
            Incoming earliest = null;
            foreach (Incoming incoming in inFlight)
            {
                if (incoming.IsThreat && !incoming.LastCallAnnounced
                    && (earliest == null || incoming.LastCallOpens < earliest.LastCallOpens))
                    earliest = incoming;
            }

            return earliest;
        }

        // A launch is held back until whatever it sends would ask for attention no earlier than the latest valid
        // response to the one before leaves the Dart free: a threat asks from the opening of its last call, an Orb
        // from the moment it reaches the Dart.
        void Launch()
        {
            if (!hasPending)
            {
                pending = launches.Next(tuning);
                hasPending = true;
            }

            double speed = NextSpeed;
            double spawnDistance = tuning.SpawnDistance(speed);
            bool orb = pending.Kind == IncomingKind.Orb;
            double attention = orb ? spawnDistance / speed : spawnDistance / speed - tuning.LastCallLead(speed);
            double earliest = freeFrom - attention;
            if (earliest > Time)
            {
                nextLaunch = earliest;
                return;
            }

            hasPending = false;
            if (!orb) paceReset = false;
            var incoming = new Incoming(++launched, pending, speed, Time, tuning);
            inFlight.Add(incoming);

            // The latest valid dodge is pressed before the threat reaches the Dart, so its pulse is over a
            // pulse after the crossing at the latest. An Orb needs the Dart centered only as it arrives.
            freeFrom = !orb
                ? incoming.CrossingTime + tuning.PulseSeconds + tuning.ResponseMargin
                : incoming.CrossingTime + tuning.ResponseMargin;
            lastLaunch = Time;
            nextLaunch = Time + tuning.GapAt(Streak);
            Launched?.Invoke(incoming);
        }

        void Resolve(Incoming incoming)
        {
            inFlight.Remove(incoming);
            incoming.Resolved = true;
            DartPose pose = PoseAt(incoming.CrossingTime);

            DodgeResult result;
            int xp = 0;
            if (incoming.Kind == IncomingKind.Orb)
            {
                // Caught only by a Dart truly centered: what is left of a cut return counts too.
                result = Math.Max(pose.Amount, pose.Trailing) <= tuning.CatchTolerance ? DodgeResult.Caught : DodgeResult.Missed;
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

            Resolved?.Invoke(new DodgeOutcome(incoming, result, xp, Streak));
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
