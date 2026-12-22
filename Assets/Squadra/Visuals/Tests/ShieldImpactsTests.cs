using System;
using System.Numerics;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>
    /// Exercises the shots a shield shows at once: each kept apart with its own time, gone once it has faded, sooner
    /// or later by how hard it struck, and the weakest and oldest making room when there are too many.
    /// </summary>
    public class ShieldImpactsTests
    {
        static ShieldImpact Shot(double at, float x = 1f, float strength = ShieldStrength.Bolt)
        {
            return new ShieldImpact(at, new Vector3(x, 0f, 0f), Vector3.One, strength);
        }

        [Test]
        public void A_fresh_shield_shows_none()
        {
            Assert.That(new ShieldImpacts(4, 1).Count, Is.EqualTo(0));
        }

        [Test]
        public void A_second_hit_leaves_the_first_where_and_when_it_struck()
        {
            var impacts = new ShieldImpacts(4, 1);
            impacts.Add(Shot(2.0, 1f));
            impacts.Add(Shot(2.3, -1f));

            Assert.That(impacts.Count, Is.EqualTo(2));
            Assert.That(impacts[0].At, Is.EqualTo(2.0));
            Assert.That(impacts[0].Point.X, Is.EqualTo(1f));
            Assert.That(impacts[1].At, Is.EqualTo(2.3));
            Assert.That(impacts[1].Point.X, Is.EqualTo(-1f));
        }

        [Test]
        public void Hits_at_the_same_moment_both_show()
        {
            var impacts = new ShieldImpacts(4, 1);
            impacts.Add(Shot(2.0, 1f));
            impacts.Add(Shot(2.0, -1f));
            impacts.Fade(2.0);

            Assert.That(impacts.Count, Is.EqualTo(2));
        }

        [Test]
        public void Each_hit_fades_on_its_own_time()
        {
            var impacts = new ShieldImpacts(4, 1);
            impacts.Add(Shot(2.0));
            impacts.Add(Shot(2.5));

            impacts.Fade(2.99);
            Assert.That(impacts.Count, Is.EqualTo(2));
            impacts.Fade(3.0);
            Assert.That(impacts.Count, Is.EqualTo(1));
            Assert.That(impacts[0].At, Is.EqualTo(2.5));
            impacts.Fade(3.5);
            Assert.That(impacts.Count, Is.EqualTo(0));
        }

        [Test]
        public void Time_that_stands_still_fades_nothing()
        {
            var impacts = new ShieldImpacts(4, 1);
            impacts.Add(Shot(2.0));
            for (int i = 0; i < 100; i++) impacts.Fade(2.4);

            Assert.That(impacts.Count, Is.EqualTo(1));
        }

        [Test]
        public void One_too_many_takes_the_oldest_ones_place()
        {
            var impacts = new ShieldImpacts(3, 1);
            for (int i = 0; i < 4; i++) impacts.Add(Shot(i * 0.1));

            Assert.That(impacts.Count, Is.EqualTo(3));
            Assert.That(impacts[0].At, Is.EqualTo(0.1).Within(1e-9));
            Assert.That(impacts[2].At, Is.EqualTo(0.3).Within(1e-9));
        }

        [Test]
        public void A_strong_hit_shows_longer_than_a_weak_one()
        {
            var impacts = new ShieldImpacts(4, 1);
            impacts.Add(Shot(2.0, 1f, ShieldStrength.Ray));
            impacts.Add(Shot(2.0, 2f, ShieldStrength.Bolt));
            impacts.Add(Shot(2.0, 3f, ShieldStrength.Dust));

            impacts.Fade(2.9);
            Assert.That(impacts.Count, Is.EqualTo(2), "the dust is gone first");
            impacts.Fade(3.0);
            Assert.That(impacts.Count, Is.EqualTo(1));
            Assert.That(impacts[0].Point.X, Is.EqualTo(1f), "the ray stays longest");
            impacts.Fade(3.5);
            Assert.That(impacts.Count, Is.EqualTo(0));
        }

        [Test]
        public void A_shower_of_dust_never_takes_a_shots_place()
        {
            var impacts = new ShieldImpacts(3, 1);
            impacts.Add(Shot(0.0, -1f));
            for (int i = 1; i <= 20; i++) impacts.Add(Shot(i * 0.01, i, ShieldStrength.Dust));

            Assert.That(impacts.Count, Is.EqualTo(3));
            Assert.That(impacts[0].Point.X, Is.EqualTo(-1f), "the shot still shows");
            Assert.That(impacts[1].Point.X, Is.EqualTo(19f), "with the latest dust");
            Assert.That(impacts[2].Point.X, Is.EqualTo(20f));
        }

        [Test]
        public void Dust_finds_no_room_among_shots()
        {
            var impacts = new ShieldImpacts(2, 1);
            impacts.Add(Shot(0.0, 1f));
            impacts.Add(Shot(0.1, 2f));
            impacts.Add(Shot(0.2, 3f, ShieldStrength.Dust));

            Assert.That(impacts.Count, Is.EqualTo(2));
            Assert.That(impacts[0].Point.X, Is.EqualTo(1f));
            Assert.That(impacts[1].Point.X, Is.EqualTo(2f));
        }

        [Test]
        public void An_impact_that_does_not_show_cannot_be_read()
        {
            var impacts = new ShieldImpacts(3, 1);
            impacts.Add(Shot(0));

            Assert.That(() => impacts[1], Throws.InstanceOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void No_room_or_no_time_is_refused()
        {
            Assert.That(() => new ShieldImpacts(0, 1), Throws.InstanceOf<ArgumentOutOfRangeException>());
            Assert.That(() => new ShieldImpacts(1, 0), Throws.InstanceOf<ArgumentOutOfRangeException>());
        }
    }
}
