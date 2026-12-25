using System.Numerics;
using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class BuilderFlightTests
    {
        static readonly Vector3 FarLamp = new Vector3(0f, 50f, 0f);

        [Test]
        public void It_waits_then_flies_and_stays_where_it_arrives()
        {
            var from = new Vector3(1f, 0f, 0f);
            var to = new Vector3(3f, 1f, 0f);
            var flight = new BuilderFlight(from, Vector3.UnitZ, to, Vector3.UnitZ, FarLamp, Vector3.Zero, 0.7f);

            Assert.AreEqual(from, flight.At(0f));
            Assert.AreEqual(from, flight.At(0.7f));
            Assert.AreEqual(0f, flight.ShareAt(0.7f));
            Assert.AreEqual(0.7f + GentleFlight.SecondsFor(Vector3.Distance(from, to)), flight.Seconds, 0.0001f);
            Assert.AreEqual(to, flight.At(flight.Seconds));
            Assert.AreEqual(1f, flight.ShareAt(flight.Seconds + 5f));
        }

        [Test]
        public void It_swings_aside_most_at_the_middle_and_sets_off_and_arrives_as_gently_as_without()
        {
            var to = new Vector3(2f, 0f, 0f);
            var aside = new Vector3(0f, 0.5f, 0f);
            var straight = new BuilderFlight(Vector3.Zero, Vector3.UnitZ, to, Vector3.UnitZ, FarLamp, Vector3.Zero, 0f);
            var swings = new BuilderFlight(Vector3.Zero, Vector3.UnitZ, to, Vector3.UnitZ, FarLamp, aside, 0f);

            Assert.AreEqual(0.5f, swings.At(swings.Seconds * 0.5f).Y - straight.At(straight.Seconds * 0.5f).Y, 0.001f);
            Assert.Greater(swings.Seconds, straight.Seconds);
            Assert.Less(Vector3.Distance(swings.At(0.05f), Vector3.Zero), 0.001f);
            Assert.Less(Vector3.Distance(swings.At(swings.Seconds - 0.05f), to), 0.001f);
        }

        [Test]
        public void It_keeps_off_the_light_on_its_way()
        {
            var lamp = new Vector3(2f, 0.2f, 0.4f);
            var flight = new BuilderFlight(Vector3.Zero, Vector3.UnitX, new Vector3(4f, 0f, 0f), -Vector3.UnitX, lamp, Vector3.Zero, 0f);

            for (int i = 20; i <= 80; i++)
                Assert.GreaterOrEqual(Vector3.Distance(flight.At(flight.Seconds * i / 100f), lamp), 1.199f);
        }

        [Test]
        public void A_still_one_is_there_at_once()
        {
            BuilderFlight still = BuilderFlight.Still(Vector3.One);

            Assert.AreEqual(0f, still.Seconds);
            Assert.AreEqual(1f, still.ShareAt(0f));
            Assert.AreEqual(Vector3.One, still.At(0f));
        }
    }
}
