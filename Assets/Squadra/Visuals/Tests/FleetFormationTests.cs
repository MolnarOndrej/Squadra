using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>Exercises the formation a fleet travels in: whole flights behind their leaders, none through another.</summary>
    public class FleetFormationTests
    {
        static IEnumerable<int> Fleets() => new[] { 1, 2, 3, 6, 7, 12, 14, 24, 31, 60, 150, 500 };

        [TestCaseSource(nameof(Fleets))]
        public void Everyone_flies_in_a_flight_of_their_size(int darts)
        {
            var formation = new FleetFormation(darts);
            Assert.That(formation.Darts, Is.EqualTo(darts));
            Assert.That(formation.Flights, Is.EqualTo(FlightSeats.Flights(darts)));
            Assert.That(formation.First(0), Is.Zero);
            Assert.That(formation.First(formation.Flights), Is.EqualTo(darts));
            for (int f = 0; f < formation.Flights; f++)
            {
                Assert.That(formation.First(f + 1) - formation.First(f), Is.InRange(1, FlightSeats.Most));
                for (int i = formation.First(f); i < formation.First(f + 1); i++)
                {
                    Assert.That(formation.Flight(i), Is.EqualTo(f));
                    Assert.That(formation.FlightNumbers[i], Is.EqualTo(f));
                }
            }
        }

        [TestCaseSource(nameof(Fleets))]
        public void Flights_keep_their_seats_behind_their_leader(int darts)
        {
            var formation = new FleetFormation(darts);
            for (int f = 0; f < formation.Flights; f++)
            {
                int leader = formation.First(f);
                for (int i = leader; i < formation.First(f + 1); i++)
                {
                    Vector2 seat = FlightSeats.Place(i - leader, (f & 1) != 0);
                    Vector2 behind = formation.Place(leader) - formation.Place(i);
                    Assert.That((behind - new Vector2(seat.X, -seat.Y)).Length(), Is.LessThan(1e-4f));
                }
            }
        }

        [TestCaseSource(nameof(Fleets))]
        public void Nobody_flies_through_anybody_else(int darts)
        {
            // A Dart is 0.24 long.
            var formation = new FleetFormation(darts);
            for (int i = 0; i < darts; i++)
                for (int j = i + 1; j < darts; j++)
                    Assert.That(Vector2.Distance(formation.Place(i), formation.Place(j)), Is.GreaterThan(0.2f), i + " and " + j);
        }

        [TestCaseSource(nameof(Fleets))]
        public void It_lies_around_its_middle_with_the_first_flight_ahead(int darts)
        {
            var formation = new FleetFormation(darts);
            Vector2 middle = default;
            float lead = 0f, tail = 0f;
            for (int i = 0; i < darts; i++)
            {
                middle += formation.Place(i) / darts;
                lead = System.MathF.Max(lead, formation.Place(i).X);
                tail = System.MathF.Max(tail, -formation.Place(i).X);
            }
            Assert.That(middle.Length(), Is.LessThan(1e-3f));
            Assert.That(formation.Lead, Is.EqualTo(lead));
            Assert.That(formation.Tail, Is.EqualTo(tail));
            Assert.That(formation.Place(0).X, Is.EqualTo(lead));
        }

        [Test]
        public void A_huge_fleet_is_no_endless_column()
        {
            var formation = new FleetFormation(500);
            Assert.That(formation.Lead + formation.Tail, Is.LessThan(12f));
        }
    }
}
