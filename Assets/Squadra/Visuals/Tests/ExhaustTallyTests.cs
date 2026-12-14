using System;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>
    /// Exercises how an exhaust's rate becomes whole particles step by step: the fraction carried over, the same
    /// count whatever the steps are, nothing for no rate or no time, and a capped step that owes nothing after; and
    /// how old each particle is at the step's end, due evenly at the rate, so births fall at the same moments
    /// whatever the steps are.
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
        public void Each_particle_is_as_old_as_how_long_before_the_steps_end_it_was_due()
        {
            var tally = new ExhaustTally();

            Assert.That(tally.Take(100, 0.035, Plenty), Is.EqualTo(3));
            Assert.That(tally.AgeOf(0), Is.EqualTo(0.005).Within(1e-9));
            Assert.That(tally.AgeOf(1), Is.EqualTo(0.015).Within(1e-9));
            Assert.That(tally.AgeOf(2), Is.EqualTo(0.025).Within(1e-9));
        }

        [Test]
        public void A_particle_owed_from_the_last_step_is_due_early_in_the_next()
        {
            var tally = new ExhaustTally();
            tally.Take(100, 0.007, Plenty);

            Assert.That(tally.Take(100, 0.007, Plenty), Is.EqualTo(1));
            Assert.That(tally.AgeOf(0), Is.EqualTo(0.004).Within(1e-9));
        }

        [Test]
        public void A_long_frame_shows_its_particles_as_old_as_many_short_frames_do()
        {
            var once = new ExhaustTally();
            var often = new ExhaustTally();
            const double Rate = 310;
            const double Step = 1.0 / 60.0;

            int given = once.Take(Rate, 30 * Step, Plenty);
            var inOneStep = new double[given];
            for (int i = 0; i < given; i++)
                inOneStep[i] = 30 * Step - once.AgeOf(i);
            Array.Sort(inOneStep);

            var inSteps = new System.Collections.Generic.List<double>();
            for (int k = 1; k <= 30; k++)
            {
                int count = often.Take(Rate, Step, Plenty);
                for (int i = 0; i < count; i++)
                    inSteps.Add(k * Step - often.AgeOf(i));
            }
            inSteps.Sort();

            int shared = Math.Min(inOneStep.Length, inSteps.Count);
            Assert.That(shared, Is.GreaterThanOrEqualTo(154));
            for (int i = 0; i < shared; i++)
                Assert.That(inSteps[i], Is.EqualTo(inOneStep[i]).Within(1e-9), "birth " + i);
        }

        [Test]
        public void A_capped_step_gives_its_youngest_particles()
        {
            var tally = new ExhaustTally();

            Assert.That(tally.Take(1000, 2.0005, 64), Is.EqualTo(64));
            Assert.That(tally.AgeOf(0), Is.EqualTo(0.0005).Within(1e-9));
            Assert.That(tally.AgeOf(63), Is.EqualTo(0.0635).Within(1e-9));
        }

        [Test]
        public void Only_the_particles_a_step_gave_have_an_age()
        {
            var tally = new ExhaustTally();
            Assert.That(tally.Take(100, 0.025, Plenty), Is.EqualTo(2));

            Assert.Throws<ArgumentOutOfRangeException>(() => tally.AgeOf(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => tally.AgeOf(2));

            tally.Take(0, 0.025, Plenty);
            Assert.Throws<ArgumentOutOfRangeException>(() => tally.AgeOf(0));
        }

        [Test]
        public void The_most_cannot_be_negative()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ExhaustTally().Take(10, 1, -1));
        }
    }
}
