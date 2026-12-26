namespace Squadra
{
    /// <summary>
    /// What a <see cref="PlaceSign"/> shows. The emblems are chosen in the base's list of places, which keeps their numbers:
    /// add new ones at the end.
    /// </summary>
    public enum PlaceSignKind
    {
        None,

        /// <summary>Three slanting stripes, as on a barrier: a building site. Stands before its line, not an emblem.</summary>
        Works,

        /// <summary>A star under a crown: Command.</summary>
        CrownedStar,

        /// <summary>A Dart's path round a rock: the Evasion Field.</summary>
        Slip,

        /// <summary>A gabled roof with a Dart under it: the Hangar.</summary>
        Hangar,

        /// <summary>Three gates climbing away: the Flight Range.</summary>
        Gates,

        /// <summary>A target in a sight: the Gunnery Range.</summary>
        Target,

        /// <summary>A dome over what it guards: the Shield Lab.</summary>
        Dome,

        /// <summary>A drop: the Fuel Depot.</summary>
        Drop,

        /// <summary>A wrench: the Repair Dock.</summary>
        Wrench,
    }
}
