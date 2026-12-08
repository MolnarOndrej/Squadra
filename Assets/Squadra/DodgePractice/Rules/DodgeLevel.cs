namespace Squadra.DodgePractice
{
    /// <summary>
    /// The Dodge level as <see cref="DodgeProgress"/> holds it, and how far it is toward the next. A later per-Dart
    /// battle can turn the level into a small, capped chance to evade a shot; nothing here decides that.
    /// </summary>
    public readonly struct DodgeLevel
    {
        internal DodgeLevel(int number, int currentXp, int xpNeededToNextLevel)
        {
            Number = number;
            CurrentXp = currentXp;
            XpNeededToNextLevel = xpNeededToNextLevel;
        }

        /// <summary>The level, from 1.</summary>
        public int Number { get; }

        /// <summary>Experience earned since this level was reached.</summary>
        public int CurrentXp { get; }

        /// <summary>Experience this level takes to reach the next; 0 at the last level.</summary>
        public int XpNeededToNextLevel { get; }

        /// <summary>True at the last level there is.</summary>
        public bool IsLast => XpNeededToNextLevel == 0;

        /// <summary>How far toward the next level, from 0 to 1; 1 at the last level.</summary>
        public double Progress => IsLast ? 1d : (double)CurrentXp / XpNeededToNextLevel;
    }
}
