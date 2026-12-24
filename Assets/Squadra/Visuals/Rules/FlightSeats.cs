using System;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>How the Darts of a flight sit behind its leader, and how many fly together.</summary>
    public static class FlightSeats
    {
        /// <summary>The most Darts one flight holds.</summary>
        public const int Most = 6;

        // How far back along the way, and how far to the side. No two sit right behind each other.
        static readonly Vector2[] Places =
        {
            default, new Vector2(0.24f, 0.2f), new Vector2(0.29f, -0.19f), new Vector2(0.51f, 0.03f),
            new Vector2(0.73f, 0.22f), new Vector2(0.79f, -0.17f)
        };

        /// <summary>The place of a seat: how far back, and how far to the left.</summary>
        public static Vector2 Place(int seat, bool mirrored)
        {
            Vector2 place = Places[Math.Clamp(seat, 0, Most - 1)];
            return mirrored ? new Vector2(place.X, -place.Y) : place;
        }

        /// <summary>How many flights so many Darts make: the fewer there are, the smaller their flights.</summary>
        public static int Flights(int darts)
        {
            int size = darts <= 9 ? 3 : darts <= 16 ? 4 : darts <= 30 ? 5 : Most;
            return (darts + size - 1) / size;
        }
    }
}
