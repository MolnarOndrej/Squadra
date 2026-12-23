namespace Squadra.HomeBase
{
    /// <summary>What the player finds at a place of the base. The first that applies counts, in this order.</summary>
    public enum PlaceState
    {
        /// <summary>Not made yet: a building site that can't be entered.</summary>
        UnderConstruction,

        /// <summary>Its training was failed: it can't be entered until the wait is over.</summary>
        Closed,

        /// <summary>Something waits there that the player hasn't seen, such as a mission just unlocked.</summary>
        New,

        Open,
    }
}
