namespace Squadra.Viewpoint
{
    /// <summary>
    /// The values that tune how the camera zooms and moves, as a designer sets them in the Inspector. They
    /// may change while the game runs; the camera uses them as they are at each step.
    /// </summary>
    public sealed class CameraTuning
    {
        /// <summary>
        /// Width of the area every mission and Sandbox run opens on, in map units: the view the battlefield
        /// was designed for, fitted to the window. Also the smallest area the whole-map view shows.
        /// </summary>
        public double StartingWidth { get; set; }

        /// <summary>Height of that area, in map units.</summary>
        public double StartingHeight { get; set; }

        /// <summary>
        /// How much larger than the starting area, as a factor on its height, the worlds may be for a scene to
        /// open on the whole map rather than on the starting world. The room the covered edges take is left
        /// out. 1 or less opens on the whole map only when the worlds fit the starting area.
        /// </summary>
        public double WholeMapOpeningLimit { get; set; }

        /// <summary>The height of the map shown when zoomed in as close as the camera goes, in map units.</summary>
        public double ClosestHeight { get; set; }

        /// <summary>How far past the outermost worlds the uncovered part of the screen can go, in map units.</summary>
        public double Border { get; set; }

        /// <summary>The factor on the height of the map shown that one zoom step, such as one wheel notch, makes.</summary>
        public double ZoomStep { get; set; }

        /// <summary>Seconds a zoom, or the way to the whole map, takes to reach its target.</summary>
        public double ZoomEaseSeconds { get; set; }

        /// <summary>How fast the keys and the screen edges move the view, in screen heights per second.</summary>
        public double MoveSpeed { get; set; }

        /// <summary>Seconds that movement takes to reach its full speed. It stops at once.</summary>
        public double MoveEaseSeconds { get; set; }

        /// <summary>Seconds the view takes to ease back to the whole map when a mission ends.</summary>
        public double WholeMapEaseSeconds { get; set; }
    }
}
