using System;
using System.Collections.Generic;
using Squadra.DodgePractice;

namespace Squadra.Tests
{
    /// <summary>
    /// Plays a <see cref="DodgeRun"/> for a test as a player would: waits for what comes next, taps keys at chosen
    /// moments, and records every outcome and launch in order.
    /// </summary>
    public sealed class DodgeDriver
    {
        readonly HashSet<int> handled = new HashSet<int>();

        public DodgeDriver(DodgeTuning tuning, params DodgeLaunch[] script)
            : this(tuning, new DodgeProgress(tuning.XpPerLevel), script)
        {
        }

        public DodgeDriver(DodgeTuning tuning, DodgeProgress progress, params DodgeLaunch[] script)
            : this(tuning, progress, new ScriptedLaunches(script))
        {
        }

        public DodgeDriver(DodgeTuning tuning, params DodgeVolley[] script)
            : this(tuning, new DodgeProgress(tuning.XpPerLevel), new ScriptedLaunches(script))
        {
        }

        public DodgeDriver(DodgeTuning tuning, DodgeProgress progress, IDodgeLaunches launches)
        {
            Run = new DodgeRun(tuning, progress, launches);
            Run.Resolved += outcome => Outcomes.Add(outcome);
            Run.Launched += incoming => Launches.Add(incoming);
            Run.ManoeuvreStarted += manoeuvre => Manoeuvres.Add(manoeuvre);
            Run.PressDropped += manoeuvre => Dropped.Add(manoeuvre);
        }

        public DodgeRun Run { get; }

        public DodgeTuning Tuning => Run.Tuning;

        public List<DodgeOutcome> Outcomes { get; } = new List<DodgeOutcome>();

        public List<Incoming> Launches { get; } = new List<Incoming>();

        public List<DodgeManoeuvre> Manoeuvres { get; } = new List<DodgeManoeuvre>();

        public List<DodgeManoeuvre> Dropped { get; } = new List<DodgeManoeuvre>();

        public DodgeOutcome LastOutcome => Outcomes[Outcomes.Count - 1];

        /// <summary>
        /// All the experience the run's progress has taken in: what each level it has passed took, and what it has
        /// earned into the level it is on. The progress keeps only the last, so the tests that add up awards count it
        /// here.
        /// </summary>
        public int XpEarned
        {
            get
            {
                DodgeProgress progress = Run.Progress;
                int earned = progress.CurrentXp;
                for (int level = 1; level < progress.Level; level++) earned += Tuning.XpPerLevel[level - 1];
                return earned;
            }
        }

        /// <summary>The next threat or Orb not yet handed out, the one asking for attention first, once launched.</summary>
        public Incoming Next()
        {
            for (int guard = 0; guard < 10000; guard++)
            {
                Incoming first = null;
                foreach (Incoming incoming in Run.InFlight)
                    if (!handled.Contains(incoming.Id) && (first == null || incoming.LastCallOpens < first.LastCallOpens))
                        first = incoming;
                if (first != null)
                {
                    handled.Add(first.Id);
                    return first;
                }

                if (Run.Over) break;
                Run.AdvanceTo(Run.NextLaunch);
            }

            throw new InvalidOperationException("Nothing was launched.");
        }

        /// <summary>Taps <paramref name="key"/> at <paramref name="time"/>: pressed and released at once.</summary>
        public void Tap(DodgeKey key, double time)
        {
            Run.AdvanceTo(time);
            Run.Press(key);
            Run.Release(key);
        }

        /// <summary>Lets <paramref name="incoming"/> reach the Dart and returns its outcome.</summary>
        public DodgeOutcome Finish(Incoming incoming)
        {
            Run.AdvanceTo(incoming.CrossingTime);
            foreach (DodgeOutcome outcome in Outcomes)
                if (outcome.Incoming == incoming)
                    return outcome;
            throw new InvalidOperationException("Launch " + incoming.Id + " has no outcome.");
        }

        /// <summary>
        /// Plays <paramref name="count"/> launches: a threat gets the first move that escapes it at the moment
        /// <paramref name="pressAt"/> gives, or nothing when that is NaN; an Orb gets no press at all. A crossfire's
        /// first threat gets a move that escapes both, and its partner, already past, none.
        /// </summary>
        public void Play(int count, Func<Incoming, double> pressAt)
        {
            for (int i = 0; i < count; i++)
            {
                Incoming incoming = Next();
                if (incoming.IsThreat && !incoming.Resolved)
                {
                    double time = pressAt(incoming);
                    if (!double.IsNaN(time)) Tap(KeyFor(EscapeOf(incoming)), time);
                }

                Finish(incoming);
            }
        }

        /// <summary>
        /// The first of the four moves, in the order W, S, A, D, that escapes a threat, and its crossfire partner
        /// too.
        /// </summary>
        public static DodgeManoeuvre EscapeOf(Incoming incoming)
        {
            foreach (DodgeManoeuvre manoeuvre in DodgeControls.Moves)
                if (incoming.EscapedBy(manoeuvre) && (incoming.Partner == null || incoming.Partner.EscapedBy(manoeuvre)))
                    return manoeuvre;
            throw new InvalidOperationException("Nothing escapes launch " + incoming.Id + ".");
        }

        /// <summary>The WASD key for a manoeuvre.</summary>
        public static DodgeKey KeyFor(DodgeManoeuvre manoeuvre)
        {
            switch (manoeuvre)
            {
                case DodgeManoeuvre.Lift: return DodgeKey.W;
                case DodgeManoeuvre.Lower: return DodgeKey.S;
                case DodgeManoeuvre.RollLeft: return DodgeKey.A;
                default: return DodgeKey.D;
            }
        }
    }
}
