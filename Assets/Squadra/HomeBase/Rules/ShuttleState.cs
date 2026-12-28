namespace Squadra.HomeBase
{
    /// <summary>What a shuttle is doing on its round to the base and away again.</summary>
    public enum ShuttleState
    {
        /// <summary>Out of sight.</summary>
        Away,

        /// <summary>Flying in, to a point above its pad.</summary>
        Coming,

        /// <summary>Sinking onto the pad.</summary>
        Landing,

        Standing,

        /// <summary>Rising above the pad and turning to where it leaves for.</summary>
        Lifting,

        Leaving,
    }
}
