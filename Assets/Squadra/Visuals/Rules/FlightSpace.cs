namespace Squadra.Visuals
{
    /// <summary>The room flights have at a world: its orbit, and how much of the map it takes up.</summary>
    public struct FlightSpace
    {
        public WorldOrbit Orbit;

        /// <summary>How far from the world its middle lane is, in the plane of the orbit.</summary>
        public float Ring;

        /// <summary>From here on a hull no longer overlaps the world.</summary>
        public float Clear;

        /// <summary>The way Darts circle: 1 counter-clockwise, -1 clockwise.</summary>
        public float Way;

        /// <summary>How fast they do, in units per second along the middle lane.</summary>
        public float Pace;

        /// <summary>
        /// How many Darts circle here that are in no flight, spread round the orbit. Those who land pass them on the outside,
        /// and join them where there is room.
        /// </summary>
        public int Residents;
    }
}
