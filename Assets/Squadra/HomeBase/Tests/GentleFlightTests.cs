using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class GentleFlightTests
    {
        [Test]
        public void It_gets_there_without_a_jolt()
        {
            Assert.AreEqual(0f, GentleFlight.At(0f, out float push), 1e-5f);
            Assert.AreEqual(0f, push, 1e-5f);
            Assert.AreEqual(0.5f, GentleFlight.At(0.5f, out push), 1e-5f);
            Assert.AreEqual(0f, push, 1e-5f);
            Assert.AreEqual(1f, GentleFlight.At(1f, out push), 1e-5f);
            Assert.AreEqual(0f, push, 1e-5f);
        }

        [Test]
        public void It_is_pushed_at_first_and_braked_at_last()
        {
            float most = 0f;
            for (float t = 0.01f; t < 0.5f; t += 0.01f)
            {
                GentleFlight.At(t, out float push);
                GentleFlight.At(1f - t, out float brake);
                Assert.Greater(push, 0f);
                Assert.AreEqual(-push, brake, 1e-4f);
                if (push > most) most = push;
            }

            Assert.AreEqual(1f, most, 0.01f);
        }

        [Test]
        public void A_longer_way_takes_longer()
        {
            Assert.Greater(GentleFlight.SecondsFor(2f), GentleFlight.SecondsFor(1f));
            Assert.Greater(GentleFlight.SecondsFor(0f), 0.5f);
        }
    }
}
