namespace Squadra.Visuals
{
    /// <summary>What a Dart is doing in a battle, one after another. See <see cref="DartSortie"/>.</summary>
    public enum SortiePhase
    {
        /// <summary>It still circles its world, waiting for its turn to leave.</summary>
        Circle,

        /// <summary>It flies to its post and faces the enemy there.</summary>
        Muster,

        /// <summary>It flies at an enemy with its guns on it.</summary>
        Strike,

        /// <summary>It turns away hard.</summary>
        Break,

        /// <summary>It flies back to its post to come in again.</summary>
        Regroup,

        /// <summary>The fight is over. It turns the way the orbit goes round and slows down to join it.</summary>
        Home
    }
}
