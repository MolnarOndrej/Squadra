using System.Collections.Generic;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>Exercises when a Dart's main drive leaves a wake, and that the wake always hangs on its nozzle.</summary>
    public class WakeStrengthTests
    {
        const float Step = 1f / 60f;
        const float Cruise = 1.9f;

        // What is seen of the wake, from the nozzle back, after a drive has pushed as told, a step at a time.
        static List<float> WakeAfter(params (float Drive, float Seconds)[] pushes)
        {
            var strength = new WakeStrength();
            var left = new List<float>();
            foreach ((float drive, float seconds) in pushes)
            {
                for (float time = 0f; time < seconds - 0.5f * Step; time += Step)
                {
                    strength.Advance(WakeStrength.Wanted(drive, 1f, Cruise), Step);
                    left.Insert(0, strength.Now);
                }
            }

            var shown = new List<float> { strength.Now };
            foreach (float piece in left) shown.Add(WakeStrength.Shown(shown[shown.Count - 1], piece));
            return shown;
        }

        [Test]
        public void A_drive_that_pushes_the_Dart_on_leaves_a_wake()
        {
            Assert.That(WakeStrength.Wanted(1f, 1f, Cruise), Is.EqualTo(1f));
            Assert.That(WakeStrength.Wanted(0.4f, 0.97f, Cruise), Is.GreaterThan(0.6f), "as in battle");
            Assert.That(WakeStrength.Wanted(0.3f, 1f, Cruise), Is.LessThan(WakeStrength.Wanted(0.5f, 1f, Cruise)));
        }

        [Test]
        public void A_Dart_that_coasts_or_is_parked_leaves_none()
        {
            Assert.That(WakeStrength.Wanted(0f, 1f, Cruise), Is.Zero);
            Assert.That(WakeStrength.Wanted(WakeStrength.LeastDrive, 1f, Cruise), Is.Zero);
            Assert.That(WakeStrength.Wanted(0.07f, 1f, 0.45f), Is.LessThan(0.01f), "a parked Dart that corrects its place");
            Assert.That(WakeStrength.Wanted(1f, 1f, 0f), Is.Zero, "one that stands still");
        }

        [TestCase(-1f)]
        [TestCase(0f)]
        [TestCase(0.5f)]
        public void One_that_brakes_tail_first_or_slides_leaves_none(float along)
        {
            Assert.That(WakeStrength.Wanted(1f, along, Cruise), Is.Zero);
        }

        [Test]
        public void It_grows_out_of_the_nozzle()
        {
            List<float> wake = WakeAfter((0f, 0.2f), (0.6f, 0.1f));

            Assert.That(wake[0], Is.GreaterThan(0.7f));
            Assert.That(wake[wake.Count - 1], Is.Zero, "from before the drive was lit");
        }

        [Test]
        public void It_dims_everywhere_at_once_when_the_drive_is_cut()
        {
            List<float> wake = WakeAfter((0.6f, 1f), (0f, 0.1f));

            Assert.That(wake[0], Is.GreaterThan(0.3f).And.LessThan(0.7f));
            for (int i = 0; i < 40; i++) Assert.That(wake[i], Is.EqualTo(wake[0]).Within(1e-6f), "piece " + i);
        }

        [Test]
        public void No_piece_shows_more_than_those_nearer_to_the_nozzle()
        {
            List<float> wake = WakeAfter((0.6f, 0.3f), (0f, 0.1f), (0.6f, 0.05f), (0.2f, 0.1f), (0.7f, 0.1f));

            for (int i = 1; i < wake.Count; i++) Assert.That(wake[i], Is.LessThanOrEqualTo(wake[i - 1]), "piece " + i);
        }

        [Test]
        public void It_dies_down_more_slowly_than_it_comes_up()
        {
            var rising = new WakeStrength();
            rising.Advance(1f, 0.1f);
            var fading = new WakeStrength();
            fading.Advance(1f, 100f);
            fading.Advance(0f, 0.1f);

            Assert.That(rising.Now, Is.GreaterThan(1f - fading.Now));
        }

        [Test]
        public void One_long_step_equals_many_short_ones()
        {
            var large = new WakeStrength();
            var small = new WakeStrength();
            foreach (float wanted in new[] { 0.8f, 0.1f })
            {
                large.Advance(wanted, 0.2f);
                for (int i = 0; i < 20; i++) small.Advance(wanted, 0.01f);
                Assert.That(small.Now, Is.EqualTo(large.Now).Within(1e-5f));
            }
        }

        [Test]
        public void No_time_changes_nothing()
        {
            var strength = new WakeStrength();
            strength.Advance(0.7f, 0.1f);
            float before = strength.Now;

            strength.Advance(0f, 0f);

            Assert.That(strength.Now, Is.EqualTo(before));
        }
    }
}
