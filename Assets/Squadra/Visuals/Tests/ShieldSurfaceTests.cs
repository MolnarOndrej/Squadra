using System;
using System.Numerics;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>
    /// Exercises where a shot meets a shield: on its surface, on the side it came from, off to the side when its line
    /// runs off the middle, and still on the side it came from when its line passes the shield by.
    /// </summary>
    public class ShieldSurfaceTests
    {
        const float Near = 1e-5f;
        static readonly ShieldSurface Shield = new ShieldSurface(new Vector3(4f, 2f, 6f));

        static float Across(Vector3 point)
        {
            return (point / Shield.Half).Length();
        }

        [Test]
        public void A_shot_through_the_middle_meets_the_side_it_came_from()
        {
            Assert.That(Vector3.Distance(Shield.Contact(Vector3.Zero, Vector3.UnitX), new Vector3(2f, 0f, 0f)), Is.LessThan(Near));
            Assert.That(Vector3.Distance(Shield.Contact(Vector3.Zero, -Vector3.UnitY), new Vector3(0f, -1f, 0f)), Is.LessThan(Near));
            Assert.That(Vector3.Distance(Shield.Contact(Vector3.Zero, Vector3.UnitZ), new Vector3(0f, 0f, 3f)), Is.LessThan(Near));
        }

        [Test]
        public void A_shot_at_any_angle_meets_the_surface()
        {
            var random = new Random(7);
            for (int i = 0; i < 200; i++)
            {
                var from = new Vector3(random.NextSingle() - 0.5f, random.NextSingle() - 0.5f, random.NextSingle() - 0.5f);
                var through = new Vector3(random.NextSingle() - 0.5f, random.NextSingle() - 0.5f, random.NextSingle() - 0.5f);
                Vector3 contact = Shield.Contact(through, from);

                Assert.That(Across(contact), Is.EqualTo(1f).Within(1e-4f));
                Assert.That(Vector3.Dot(contact - through, from), Is.GreaterThan(0f), "met on the side it came from");
            }
        }

        [Test]
        public void A_shot_off_the_middle_meets_the_surface_on_its_own_line()
        {
            Vector3 contact = Shield.Contact(new Vector3(0f, 0.5f, 0f), Vector3.UnitX);

            Assert.That(contact.Y, Is.EqualTo(0.5f).Within(Near));
            Assert.That(contact.Z, Is.EqualTo(0f).Within(Near));
            Assert.That(contact.X, Is.GreaterThan(0f).And.LessThan(2f));
        }

        [Test]
        public void How_far_along_its_line_the_shot_is_changes_nothing()
        {
            Vector3 near = Shield.Contact(new Vector3(0f, 0.5f, 1f), Vector3.UnitX);
            Vector3 far = Shield.Contact(new Vector3(50f, 0.5f, 1f), Vector3.UnitX * 9f);

            Assert.That(Vector3.Distance(near, far), Is.LessThan(1e-3f));
        }

        [Test]
        public void A_shot_passing_the_shield_by_meets_the_edge_it_passed_facing_it()
        {
            Vector3 contact = Shield.Contact(new Vector3(0f, 5f, 0f), Vector3.UnitX);

            Assert.That(Across(contact), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(contact.Y, Is.GreaterThan(0.8f));
            Assert.That(contact.X, Is.GreaterThan(0f));
        }

        [Test]
        public void A_line_through_the_shield_runs_inside_it_from_side_to_side()
        {
            Assert.IsTrue(Shield.Span(Vector3.Zero, Vector3.UnitY, out float from, out float to));
            Assert.That(from, Is.EqualTo(-1f).Within(Near));
            Assert.That(to, Is.EqualTo(1f).Within(Near));

            // Told from where the line is taken, whatever length its direction is given in.
            Assert.IsTrue(Shield.Span(new Vector3(0f, 5f, 0f), Vector3.UnitY * 3f, out from, out to));
            Assert.That(from, Is.EqualTo(-6f).Within(1e-4f));
            Assert.That(to, Is.EqualTo(-4f).Within(1e-4f));
        }

        [Test]
        public void Toward_the_shields_ends_less_of_the_line_runs_inside_it()
        {
            Assert.IsTrue(Shield.Span(new Vector3(0f, 0f, 2.4f), Vector3.UnitY, out float from, out float to));

            Assert.That(to, Is.EqualTo(0.6f).Within(1e-4f));
            Assert.That(from, Is.EqualTo(-0.6f).Within(1e-4f));
        }

        [Test]
        public void A_line_passing_the_shield_by_runs_nowhere_inside_it()
        {
            Assert.IsFalse(Shield.Span(new Vector3(0f, 0f, 3.01f), Vector3.UnitY, out _, out _));
            Assert.IsFalse(Shield.Span(new Vector3(2.5f, 0f, 0f), Vector3.UnitZ, out _, out _));
        }

        [Test]
        public void A_shield_without_size_is_refused()
        {
            Assert.That(() => new ShieldSurface(new Vector3(1f, 0f, 1f)), Throws.InstanceOf<ArgumentOutOfRangeException>());
        }
    }
}
