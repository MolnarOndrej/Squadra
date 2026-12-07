namespace Squadra.DodgePractice
{
    /// <summary>How one bolt, salvo or incoming Orb ended, and what it earned. Each gets exactly one.</summary>
    public readonly struct DodgeOutcome
    {
        public DodgeOutcome(Incoming incoming, DodgeResult result, int xp, int streak)
        {
            Incoming = incoming;
            Result = result;
            Xp = xp;
            Streak = streak;
        }

        public Incoming Incoming { get; }

        public DodgeResult Result { get; }

        /// <summary>The dodge experience it earned, the Orb's bonus included.</summary>
        public int Xp { get; }

        /// <summary>The run's streak after it.</summary>
        public int Streak { get; }

        /// <summary>True when it earned an Orb: a last-call dodge or a caught Orb.</summary>
        public bool EarnedOrb => Result == DodgeResult.LastCallDodged || Result == DodgeResult.Caught;
    }
}
