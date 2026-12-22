namespace Squadra.DodgePractice
{
    /// <summary>How something that reached the Dart ended.</summary>
    public enum DodgeResult
    {
        /// <summary>A bolt or a salvo missed the Dart: dodge experience and one more in the streak.</summary>
        Dodged,

        /// <summary>
        /// A bolt or a salvo missed the Dart after a move that escapes it was started in its last call: dodge
        /// experience, two more in the streak and an Orb.
        /// </summary>
        LastCallDodged,

        /// <summary>A bolt or a salvo hit the Dart: nothing earned, the streak and the pace start over, and the shield loses energy.</summary>
        Hit,

        /// <summary>An incoming Orb reached the Dart while it was centered: an Orb. The streak is left alone.</summary>
        Caught,

        /// <summary>An incoming Orb reached the Dart while it was away: nothing. The streak is left alone.</summary>
        Missed,
    }
}
