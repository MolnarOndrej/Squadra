using System;
using NUnit.Framework;

namespace Squadra.Visuals.Tests
{
    public sealed class EngineSurgeTests
    {
        static EngineSurge New()
        {
            return new EngineSurge(0.12, 0.2, 1.2);
        }

        [Test]
        public void TheFirstThrustDoesNotKick()
        {
            EngineSurge surge = New();

            Assert.That(surge.Open(1.0), Is.False);
            Assert.That(surge.Kick, Is.Zero);
        }

        [Test]
        public void OpeningUpKicksByHowMuchItOpens()
        {
            EngineSurge surge = New();
            surge.Open(0.4);

            Assert.That(surge.Open(1.0), Is.True);
            Assert.That(surge.Kick, Is.EqualTo(0.6).Within(1e-9));
            Assert.That(surge.SinceKick, Is.Zero);
        }

        [Test]
        public void ClosingOrHoldingTheThrustDoesNotKick()
        {
            EngineSurge surge = New();
            surge.Open(1.0);

            Assert.That(surge.Open(1.0), Is.False);
            Assert.That(surge.Open(0.2), Is.False);
            Assert.That(surge.Kick, Is.Zero);
        }

        [Test]
        public void KicksNeverAddUpPastFull()
        {
            EngineSurge surge = New();
            surge.Open(0.0);
            surge.Open(1.0);
            surge.Open(0.0);
            surge.Open(1.0);

            Assert.That(surge.Kick, Is.EqualTo(1.0));
        }

        [Test]
        public void TheBellHeatsFasterThanItCools()
        {
            EngineSurge heating = New();
            heating.Advance(0.2, 1.0);
            EngineSurge cooling = New();
            cooling.Settle(1.0);
            cooling.Advance(0.2, 0.0);

            Assert.That(heating.Heat, Is.GreaterThan(0.6));
            Assert.That(cooling.Heat, Is.GreaterThan(0.8));
        }

        [Test]
        public void OneLargeStepEqualsManySmallOnes()
        {
            EngineSurge large = New();
            EngineSurge small = New();
            foreach (EngineSurge surge in new[] { large, small })
            {
                surge.Open(0.0);
                surge.Open(1.0);
            }

            large.Advance(0.5, 1.4);
            for (int i = 0; i < 50; i++) small.Advance(0.01, 1.4);

            Assert.That(small.Kick, Is.EqualTo(large.Kick).Within(1e-9));
            Assert.That(small.SinceKick, Is.EqualTo(large.SinceKick).Within(1e-9));
            Assert.That(small.Heat, Is.EqualTo(large.Heat).Within(1e-9));
        }

        [Test]
        public void TimesAndThrustsMustMakeSense()
        {
            Assert.That(() => new EngineSurge(0.0, 1.0, 1.0), Throws.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(() => New().Open(-0.1), Throws.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(() => New().Advance(-0.1, 0.0), Throws.InstanceOf<ArgumentOutOfRangeException>());
        }
    }
}
