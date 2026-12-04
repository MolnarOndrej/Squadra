namespace Squadra
{
    /// <summary>What a <see cref="MenuIcon"/> shows.</summary>
    public enum MenuIconKind
    {
        Lock,
        Check,
        Previous,
        Next,

        /// <summary>A Dart seen from above, pointing up: Single Player, Resume, a mission to play.</summary>
        Dart,

        /// <summary>A cube: the Sandbox.</summary>
        Sandbox,

        /// <summary>Two people: Multi Player.</summary>
        Players,

        /// <summary>Three sliders: Settings.</summary>
        Settings,

        /// <summary>The power symbol: quitting the game.</summary>
        Power,

        /// <summary>A circling arrow: Restart.</summary>
        Restart,

        /// <summary>A door with an arrow leaving it: Quit to Menu.</summary>
        Exit,
    }
}
