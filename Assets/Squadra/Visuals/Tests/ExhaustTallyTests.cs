using System;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>
    /// Exercises how an exhaust's rate becomes whole particles step by step: the fraction carried over, the same
    /// count whatever the steps are, nothing for no rate or no time, and a capped step that owes nothing after.
    /// </summary>
    public class ExhaustTallyTests
    {
        const int Plenty = 100000;

        [Test]
        public void A_step_gives_the_whole_particles_its_rate_and_length_make()
        {
            var tally = new ExhaustTally();

            Assert.That(tally.Take(900, 1.0 / 60.0, Plenty), Is.EqualTo(15));
        }

        [Test]
        public void The_fraction_of_a_particle_is_carried_to_the_next_step()
        {
            var tally = new ExhaustTally();

            Assert.That(tally.Take(40, 0.01, Plenty), Is.EqualTo(0));
            Assert.That(tally.Owed, Is.EqualTo(0.4).Within(1e-9));
            Assert.That(tally.Take(40, 0.01, Plenty), Is.EqualTo(0));
            Assert.That(tally.Take(40, 0.01, Plenty), Is.EqualTo(1));
            Assert.That(tally.Owed, Is.EqualTo(0.2).Within(1e-9));
        }

        [Test]
        public void One_long_step_gives_as_many_as_many_short_ones()
        {
            var once = new ExhaustTally();
            var often = new ExhaustTally();

            int inSteps = 0;
            for (int i = 0; i < 30; i++)
                inSteps += often.Take(310, 1.0 / 60.0, Plenty);

            Assert.That(once.Take(310, 0.5, Plenty), Is.EqualTo(155));
            Assert.That(inSteps, Is.InRange(154, 155));
        }

        [TestCase(0.0, 0.1)]
        [TestCase(-50.0, 0.1)]
        [TestCase(double.NaN, 0.1)]
        [TestCase(500.0, 0.0)]
        [TestCase(500.0, -0.1)]
        public void No_rate_or_no_time_gives_nothing_and_owes_nothing_more(double perSecond, double seconds)
        {
            var tally = new ExhaustTally();
            tally.Take(30, 0.01, Plenty);

            Assert.That(tally.Take(perSecond, seconds, Plenty), Is.EqualTo(0));
            Assert.That(tally.Owed, Is.EqualTo(0.3).Within(1e-9));
        }

        [Test]
        public void A_step_that_gives_more_than_can_be_shown_gives_the_most_and_owes_nothing()
        {
            var tally = new ExhaustTally();

            Assert.That(tally.Take(1000, 2.0, 64), Is.EqualTo(64));
            Assert.That(tally.Owed, Is.EqualTo(0));
            Assert.That(tally.Take(1000, 0.0105, 64), Is.EqualTo(10));
        }

        [Test]
        public void Clearing_forgets_what_is_owed()
        {
            var tally = new ExhaustTally();
            tally.Take(90, 0.01, Plenty);

            tally.Clear();

            Assert.That(tally.Owed, Is.EqualTo(0));
            Assert.That(tally.Take(90, 0.01, Plenty), Is.EqualTo(0));
        }

        [Test]
        public void The_most_cannot_be_negative()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ExhaustTally().Take(10, 1, -1));
        }
    }
}
