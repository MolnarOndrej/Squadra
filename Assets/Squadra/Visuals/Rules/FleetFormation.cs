using System;
using System.Collections.Generic;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// The formation a fleet travels in: one flight ahead, and the others behind it in two wings, or in more files if the
    /// fleet is very large. The Darts of a flight sit as in <see cref="FlightSeats"/>, so they fly on in the same flights
    /// where they arrive. Darts are numbered flight by flight from the front, and in a flight by their seats, the leader
    /// first. Places are seen along the course from the middle of the formation: how far ahead, and how far to the left.
    /// </summary>
    public sealed class FleetFormation
    {
        // How far behind the first flight the wings begin, from one flight of a wing to the next, and how much further back
        // the left wing is. A flight is 0.62 long.
        const float Wings = 0.68f;
        const float Apart = 0.78f;
        const float SetBack = 0.3f;

        // How far a wing is to the side, how much wider every row is, and from one file of a wing to the next.
        const float Beside = 0.42f;
        const float Widens = 0.05f;
        const float Files = 0.66f;

        // The least flights that follow each other in a wing before it takes another file.
        const int Rows = 3;

        readonly int[] first;
        readonly int[] flights;
        readonly Vector2[] places;

        /// <summary>How many flights there are.</summary>
        public int Flights => first.Length - 1;

        public int Darts => flights.Length;

        /// <summary>The flight of every Dart.</summary>
        public IReadOnlyList<int> FlightNumbers => flights;

        /// <summary>How far the first Dart is ahead of the middle, and how far the last one is behind it.</summary>
        public float Lead { get; }
        public float Tail { get; }

        public FleetFormation(int darts)
        {
            flights = new int[darts];
            places = new Vector2[darts];
            int count = darts > 0 ? FlightSeats.Flights(darts) : 0;
            first = new int[count + 1];
            int rows = Math.Max(Rows, (int)MathF.Ceiling(MathF.Sqrt(count)));
            int files = Math.Max(1, (int)MathF.Ceiling((count - 1) / (2f * rows)));
            Vector2 middle = default;
            for (int f = 0; f < count; f++)
            {
                first[f + 1] = (f + 1) * darts / count;
                bool left = (f & 1) == 0;
                int number = (f - 1) / 2, row = number / files, file = number % files;
                Vector2 leader = f == 0 ? default
                    : new Vector2(-Wings - Apart * row - (left ? SetBack : 0f) - SetBack * (file & 1),
                        (Beside + Widens * row + Files * file) * (left ? 1f : -1f));
                for (int i = first[f]; i < first[f + 1]; i++)
                {
                    Vector2 seat = FlightSeats.Place(i - first[f], !left);
                    flights[i] = f;
                    places[i] = leader + new Vector2(-seat.X, seat.Y);
                    middle += places[i] / darts;
                }
            }
            for (int i = 0; i < darts; i++)
            {
                places[i] -= middle;
                Lead = MathF.Max(Lead, places[i].X);
                Tail = MathF.Max(Tail, -places[i].X);
            }
        }

        /// <summary>The number of the first Dart in a flight, its leader. For the flight after the last one, how many Darts there are.</summary>
        public int First(int flight) => first[flight];

        /// <summary>The flight a Dart is in.</summary>
        public int Flight(int dart) => flights[dart];

        /// <summary>The place of a Dart.</summary>
        public Vector2 Place(int dart) => places[dart];
    }
}
