namespace Squadra.Visuals
{
    /// <summary>What a Dart that flies on its own is doing, in a battle or on its way into an orbit. See <see cref="DartSortie"/>.</summary>
    public enum SortiePhase
    {
        /// <summary>It still circles its world, waiting for its turn to leave.</summary>
        Circle,

        /// <summary>It flies to its post, to be there when the fight begins, and on toward the enemy.</summary>
        Muster,

        /// <summary>It flies at an enemy with its guns on it.</summary>
        Strike,

        /// <summary>It turns away hard.</summary>
        Break,

        /// <summary>It flies back to its post to come in again.</summary>
        Regroup,

        /// <summary>The fight is over. It turns the way the orbit goes round and slows down to join it.</summary>
        Home,

        /// <summary>
        /// It has come to stay, and flies round the world against the way of the orbit until it is near its place
        /// there. Then it swings round and joins it.
        /// </summary>
        Pass
    }
}
