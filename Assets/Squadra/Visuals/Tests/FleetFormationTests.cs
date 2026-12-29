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

        [TestCase(64, 1.4f)]
        [TestCase(300, 2.4f)]
        [TestCase(500, 3f)]
        [TestCase(1000, 3f)]
        [TestCase(3000, 3f)]
        public void The_larger_it_is_the_longer_but_never_wider_than_a_few_files(int darts, float most)
        {
            var formation = new FleetFormation(darts);
            float wide = 0f;
            for (int i = 0; i < darts; i++) wide = System.MathF.Max(wide, System.MathF.Abs(formation.Place(i).Y));
            Assert.That(wide, Is.LessThan(most));
            Assert.That(formation.Lead + formation.Tail, Is.GreaterThan(2f * wide));
        }

        [Test]
        public void A_huge_fleet_is_no_endless_column()
        {
            var formation = new FleetFormation(500);
            Assert.That(formation.Lead + formation.Tail, Is.LessThan(12f));
        }

        [TestCaseSource(nameof(Fleets))]
        public void The_flight_that_another_one_follows_is_right_ahead_of_it(int darts)
        {
            var formation = new FleetFormation(darts);
            for (int f = 0; f < formation.Flights; f++)
            {
                int leads = formation.Follows(f);
                if (leads < 0) continue;
                Vector2 gap = formation.Place(formation.First(leads)) - formation.Place(formation.First(f));
                Assert.That(leads, Is.LessThan(f));
                Assert.That(gap.X, Is.InRange(0.6f, 1.1f));
                Assert.That(System.MathF.Abs(gap.Y), Is.LessThan(0.5f));
            }
        }

        [TestCaseSource(nameof(Fleets))]
        public void Flights_next_to_each_other_in_a_wing_fly_at_two_heights(int darts)
        {
            var formation = new FleetFormation(darts);
            int row = 2 * formation.Files;
            for (int f = 1; f < formation.Flights; f++)
            {
                if (f + row < formation.Flights) Assert.That(formation.Lower(f + row), Is.Not.EqualTo(formation.Lower(f)));
                bool outermost = (f - 1) / 2 % formation.Files == formation.Files - 1;
                if (!outermost && f + 2 < formation.Flights)
                    Assert.That(formation.Lower(f + 2), Is.Not.EqualTo(formation.Lower(f)));
            }
            for (int f = 1; f < System.Math.Min(3, formation.Flights); f++)
                Assert.That(formation.Lower(f), Is.Not.EqualTo(formation.Lower(0)));
        }
    }
}
