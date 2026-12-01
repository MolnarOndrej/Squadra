namespace Squadra
{
    /// <summary>The Showcase's preset camera angles, each at the model's closest view.</summary>
    public enum ShowcaseView
    {
        /// <summary>Straight down and without perspective, front to the right: as the game's camera sees it.</summary>
        Top,

        /// <summary>From its right side, level with it, front to the right.</summary>
        Side,

        /// <summary>From ahead, level with it.</summary>
        Front,

        /// <summary>From behind, level with it.</summary>
        Rear,

        /// <summary>From above, behind and to its right.</summary>
        ThreeQuarter,
    }
}
