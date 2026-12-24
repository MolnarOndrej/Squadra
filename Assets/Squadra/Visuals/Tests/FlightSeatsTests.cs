using System.Numerics;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>Exercises how Darts are shared out over flights and seated in them.</summary>
    public class FlightSeatsTests
    {
        [Test]
        public void No_flight_is_too_large_and_few_fly_in_small_ones()
        {
            for (int darts = 1; darts <= 200; darts++)
            {
                int flights = FlightSeats.Flights(darts);
                Assert.That(flights * FlightSeats.Most, Is.GreaterThanOrEqualTo(darts));
                Assert.That(flights, Is.LessThanOrEqualTo(darts));
            }
            Assert.That(FlightSeats.Flights(5), Is.EqualTo(2));
            Assert.That(FlightSeats.Flights(24), Is.EqualTo(5));
        }

        [Test]
        public void Nobody_sits_on_another_one_even_in_a_bend()
        {
            for (int a = 0; a < FlightSeats.Most; a++)
            {
                for (int b = 0; b < a; b++)
                {
                    Vector2 apart = FlightSeats.Place(a, false) - FlightSeats.Place(b, false);
                    apart.Y *= 0.6f;
                    Assert.That(apart.Length(), Is.GreaterThan(0.2f), $"{a} and {b}");
                }
            }
        }

        [Test]
        public void A_mirrored_flight_is_the_other_way_round()
        {
            Assert.That(FlightSeats.Place(1, true), Is.EqualTo(FlightSeats.Place(1, false) * new Vector2(1f, -1f)));
        }
    }
}
