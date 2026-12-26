namespace Squadra.Pause
{
    /// <summary>Where a confirmed quit leads.</summary>
    public enum QuitDestination
    {
        /// <summary>Out of the run: to the base from a mission or a training, to the main menu from a sandbox run.</summary>
        Menu,

        /// <summary>Out of the game.</summary>
        Desktop,
    }
}
