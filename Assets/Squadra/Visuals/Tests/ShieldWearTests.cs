using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>When a shield that is running out of energy flares by itself.</summary>
    public class ShieldWearTests
    {
        // How many separate flares a shield with this much energy shows in a minute.
        static int Flares(float energy)
        {
            int flares = 0;
            bool lit = false;
            for (int i = 0; i < 60 * 120; i++)
            {
                bool now = ShieldWear.Sputter(energy, i / 120.0) > 0f;
                if (now && !lit) flares++;
                lit = now;
            }

            return flares;
        }

        [Test]
        public void A_shield_with_energy_to_spare_stays_unseen()
        {
            Assert.AreEqual(0, Flares(1f));
            Assert.AreEqual(0, Flares(ShieldWear.Unsteady));
        }

        [Test]
        public void A_nearly_spent_shield_flares_more_often_the_less_is_left()
        {
            Assert.That(Flares(0.3f), Is.GreaterThan(20));
            Assert.That(Flares(0.05f), Is.GreaterThan(Flares(0.3f) + 10));
        }

        [Test]
        public void Only_the_hit_that_takes_it_below_the_mark_turns_it_unsteady()
        {
            Assert.IsTrue(ShieldWear.TurnedUnsteady(0.4f, 0.3f));
            Assert.IsTrue(ShieldWear.TurnedUnsteady(0.55f, 0.3f));
            Assert.IsFalse(ShieldWear.TurnedUnsteady(0.5f, 0.4f), "still above it");
            Assert.IsFalse(ShieldWear.TurnedUnsteady(0.3f, 0.2f), "already below it");
            Assert.IsFalse(ShieldWear.TurnedUnsteady(0.35f, 0f), "broken, not unsteady");
        }

        [Test]
        public void Exactly_at_the_mark_the_shield_still_holds_steady()
        {
            const float mark = (float)35 / 100;
            Assert.IsFalse(ShieldWear.TurnedUnsteady(0.45f, mark));
            Assert.IsTrue(ShieldWear.TurnedUnsteady(mark, 0.25f));
        }

        [Test]
        public void A_shield_without_energy_is_gone()
        {
            Assert.AreEqual(0, Flares(0f));
        }

        [Test]
        public void A_flare_stays_between_nothing_and_full()
        {
            for (int i = 0; i < 5000; i++)
                Assert.That(ShieldWear.Sputter(0.02f, i * 0.0071), Is.InRange(0f, 1f));
        }

        [Test]
        public void The_same_moment_always_shows_the_same()
        {
            Assert.AreEqual(ShieldWear.Sputter(0.1f, 12.34), ShieldWear.Sputter(0.1f, 12.34));
        }
    }
}
