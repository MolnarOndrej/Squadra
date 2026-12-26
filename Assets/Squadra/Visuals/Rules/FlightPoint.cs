using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>One point of the way a flight takes, as seen on the map from the middle of the world it is at.</summary>
    public struct FlightPoint
    {
        public Vector2 Position;

        /// <summary>Where a Dart one unit to the left of the way is seen. Shorter where an orbit is seen at a slant.</summary>
        public Vector2 Side;

        /// <summary>True on the part of an orbit beyond the world.</summary>
        public bool Beyond;
    }
}
