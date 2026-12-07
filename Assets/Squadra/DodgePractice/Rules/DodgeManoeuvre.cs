namespace Squadra.DodgePractice
{
    /// <summary>What a pulse does to the Dart, seen from the camera behind it.</summary>
    public enum DodgeManoeuvre
    {
        /// <summary>No pulse: the Dart is centered and level.</summary>
        None,

        /// <summary>The Dart rises and comes back down.</summary>
        Lift,

        /// <summary>The Dart sinks and comes back up.</summary>
        Lower,

        /// <summary>The Dart rolls left, its right wing raised by 90°, slides left, and comes back.</summary>
        RollLeft,

        /// <summary>The Dart rolls right, its left wing raised by 90°, slides right, and comes back.</summary>
        RollRight,
    }
}
