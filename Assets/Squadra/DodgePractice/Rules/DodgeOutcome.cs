namespace Squadra.DodgePractice
{
    /// <summary>
    /// How one bolt, salvo or incoming Orb ended, and what it earned. Each that reaches the Dart gets exactly one; those
    /// still on their way as the shield breaks are called off and get none.
    /// </summary>
    public readonly struct DodgeOutcome
    {
        public DodgeOutcome(Incoming incoming, DodgeResult result, int xp, int streak, int milestone = 0,
            bool newBest = false, bool rushCleared = false, int shieldEnergy = DodgeTuning.FullShield, bool brokeShield = false)
        {
            RushCleared = rushCleared;
            ShieldEnergy = shieldEnergy;
            BrokeShield = brokeShield;
            Incoming = incoming;
            Result = result;
            Xp = xp;
            Streak = streak;
            Milestone = milestone;
            NewBest = newBest;
        }

        public Incoming Incoming { get; }

        public DodgeResult Result { get; }

        /// <summary>The dodge experience it earned, the Orb's bonus and a cleared rush's included.</summary>
        public int Xp { get; }

        /// <summary>The run's streak after it.</summary>
        public int Streak { get; }

        /// <summary>
        /// The streak milestone it reached, such as 10 or 20, or 0 when it reached none. A last-call dodge that adds
        /// two can step over a milestone, and still reaches it.
        /// </summary>
        public int Milestone { get; }

        /// <summary>
        /// True for the one outcome of a run whose streak first beats the session's best streak from before the run;
        /// never in a session's first streaks, when there is no best to beat yet.
        /// </summary>
        public bool NewBest { get; }

        /// <summary>
        /// True for the outcome of the last threat a rush launched, when none of the rush's threats hit the Dart:
        /// it earned the rush's experience too.
        /// </summary>
        public bool RushCleared { get; }

        /// <summary>The shield's energy after it, in percent: a hit takes some.</summary>
        public int ShieldEnergy { get; }

        /// <summary>True for the hit that took the last of the shield's energy: it ended the run.</summary>
        public bool BrokeShield { get; }

        /// <summary>True when it earned an Orb: a last-call dodge or a caught Orb.</summary>
        public bool EarnedOrb => Result == DodgeResult.LastCallDodged || Result == DodgeResult.Caught;
    }
}
