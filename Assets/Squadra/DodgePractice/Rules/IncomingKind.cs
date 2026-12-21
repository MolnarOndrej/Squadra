namespace Squadra.DodgePractice
{
    /// <summary>What approaches the Dart along a lane.</summary>
    public enum IncomingKind
    {
        /// <summary>
        /// A single shot at the Dart's middle. It covers the spots along its path through the middle, so more
        /// than one move escapes it: up or down from a side bolt, left or right from one below, any move from one
        /// ahead.
        /// </summary>
        Bolt,

        /// <summary>
        /// A tall shot from ahead, standing up through the Dart's middle column (up, middle and down): a roll to
        /// either side escapes it. Only ahead sends one.
        /// </summary>
        Bar,

        /// <summary>
        /// A spread of shots fired together that covers every spot but one, its gap: the one move into the gap
        /// is the only escape.
        /// </summary>
        Salvo,

        /// <summary>An Orb to catch by staying on its line, centered or moved along it, as it reaches the Dart.</summary>
        Orb,
    }
}
