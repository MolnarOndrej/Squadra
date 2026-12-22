using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>
    /// Exercises how an impact grows with what struck the shield: a bolt is the measure, everything grows from dust
    /// to a wide ray, and nothing gets too small to see or grows without end.
    /// </summary>
    public class ShieldStrengthTests
    {
        static readonly float[] FromWeakToStrong =
        {
            ShieldStrength.Dust, ShieldStrength.Rock, ShieldStrength.Bolt, ShieldStrength.Ray,
        };

        [Test]
        public void A_bolt_is_the_measure_of_the_rest()
        {
            Assert.That(ShieldStrength.Size(ShieldStrength.Bolt), Is.EqualTo(1f));
            Assert.That(ShieldStrength.Lasting(ShieldStrength.Bolt), Is.EqualTo(1f));
            Assert.That(ShieldStrength.Brightness(ShieldStrength.Bolt), Is.EqualTo(1f));
        }

        [Test]
        public void Each_stronger_thing_shows_larger_longer_and_brighter()
        {
            for (int i = 1; i < FromWeakToStrong.Length; i++)
            {
                float weaker = FromWeakToStrong[i - 1], stronger = FromWeakToStrong[i];
                Assert.That(ShieldStrength.Size(stronger), Is.GreaterThan(ShieldStrength.Size(weaker) * 1.3f), "told apart by size");
                Assert.That(ShieldStrength.Lasting(stronger), Is.GreaterThan(ShieldStrength.Lasting(weaker)));
                Assert.That(ShieldStrength.Brightness(stronger), Is.GreaterThan(ShieldStrength.Brightness(weaker)));
            }
        }

        [Test]
        public void The_time_it_shows_changes_less_than_its_size()
        {
            Assert.That(ShieldStrength.Lasting(ShieldStrength.Dust), Is.GreaterThan(ShieldStrength.Size(ShieldStrength.Dust)));
            Assert.That(ShieldStrength.Lasting(ShieldStrength.Ray), Is.LessThan(ShieldStrength.Size(ShieldStrength.Ray)));
        }

        [Test]
        public void Each_stronger_thing_sounds_louder_and_leaves_the_shield_humming_longer()
        {
            Assert.That(ShieldStrength.Loudness(ShieldStrength.Bolt), Is.EqualTo(1f));
            Assert.That(ShieldStrength.Humming(ShieldStrength.Bolt), Is.EqualTo(1f));
            for (int i = 1; i < FromWeakToStrong.Length; i++)
            {
                float weaker = FromWeakToStrong[i - 1], stronger = FromWeakToStrong[i];
                Assert.That(ShieldStrength.Loudness(stronger), Is.GreaterThan(ShieldStrength.Loudness(weaker) * 1.5f));
                Assert.That(ShieldStrength.Humming(stronger), Is.GreaterThan(ShieldStrength.Humming(weaker) * 1.5f));
            }
        }

        [Test]
        public void A_small_rock_is_quiet_and_short_beside_a_bolt()
        {
            Assert.That(ShieldStrength.Loudness(ShieldStrength.Rock), Is.InRange(0.2f, 0.5f), "about 10 dB below a bolt");
            Assert.That(ShieldStrength.Humming(ShieldStrength.Rock), Is.InRange(0.3f, 0.6f));
        }

        [Test]
        public void No_strength_is_silent_or_endless()
        {
            Assert.That(ShieldStrength.Loudness(-1f), Is.EqualTo(ShieldStrength.Loudness(0f)).And.GreaterThan(0f));
            Assert.That(ShieldStrength.Humming(-1f), Is.EqualTo(ShieldStrength.Humming(0f)).And.GreaterThan(0f));
            Assert.That(ShieldStrength.Loudness(1000f), Is.LessThan(2.5f));
            Assert.That(ShieldStrength.Humming(1000f), Is.LessThan(2f));
        }

        [Test]
        public void Nothing_shows_too_small_or_grows_without_end()
        {
            Assert.That(ShieldStrength.Size(0f), Is.GreaterThan(0.1f));
            Assert.That(ShieldStrength.Size(-1f), Is.EqualTo(ShieldStrength.Size(0f)));
            Assert.That(ShieldStrength.Lasting(0f), Is.GreaterThan(0f));
            Assert.That(ShieldStrength.Size(1000f), Is.LessThan(2f));
            Assert.That(ShieldStrength.Lasting(1000f), Is.LessThan(1.5f));
        }

        [Test]
        public void An_impact_goes_through_the_same_beats_slower_the_stronger_it_is()
        {
            var ray = new ShieldImpact(2.0, default, default, ShieldStrength.Ray);
            var bolt = new ShieldImpact(2.0, default, default, ShieldStrength.Bolt);
            var dust = new ShieldImpact(2.0, default, default, ShieldStrength.Dust);

            Assert.That(bolt.AgeAt(2.5), Is.EqualTo(0.5).Within(1e-9));
            Assert.That(ray.AgeAt(2.5), Is.LessThan(0.5));
            Assert.That(dust.AgeAt(2.5), Is.GreaterThan(0.5));
        }
    }
}
