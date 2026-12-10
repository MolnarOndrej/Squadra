using System;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>
    /// Exercises how a Dart's three positioning thrusters share a lift, a roll and a pitch about its centre of
    /// mass, on the Dart's own layout: the spine thruster ahead of the centre of mass, the wing thrusters behind.
    /// </summary>
    public class ThrusterLayoutTests
    {
        const double Tolerance = 1e-9;
        const int Spine = 0, Left = 1, Right = 2;

        static readonly double[] Along = { 0.04, -0.29, -0.29 };
        static readonly double[] Across = { 0.0, -0.14, 0.14 };
        const double MassAlong = -0.13;

        readonly ThrusterLayout layout = new ThrusterLayout(Along, Across, MassAlong, 0.0);
        readonly double[] thrusts = new double[ThrusterLayout.Count];

        static double Lift(double[] t) => t[0] + t[1] + t[2];

        static double Roll(double[] t)
        {
            double sum = 0;
            for (int i = 0; i < 3; i++) sum += t[i] * Across[i];
            return sum;
        }

        static double Pitch(double[] t)
        {
            double sum = 0;
            for (int i = 0; i < 3; i++) sum += t[i] * (Along[i] - MassAlong);
            return sum;
        }

        [Test]
        public void A_lift_fires_all_three_toward_the_top_without_pitch_or_roll()
        {
            layout.Split(0.5, 0, 0, thrusts);

            Assert.That(thrusts, Has.All.GreaterThan(0.0));
            Assert.AreEqual(0.0, Pitch(thrusts), Tolerance);
            Assert.AreEqual(0.0, Roll(thrusts), Tolerance);
        }

        [Test]
        public void A_lower_fires_all_three_the_other_way()
        {
            layout.Split(-0.5, 0, 0, thrusts);

            Assert.That(thrusts, Has.All.LessThan(0.0));
            Assert.AreEqual(0.0, Pitch(thrusts), Tolerance);
        }

        [Test]
        public void A_full_lift_fires_the_hardest_working_thruster_at_full()
        {
            layout.Split(1, 0, 0, thrusts);

            Assert.AreEqual(1.0, Math.Max(thrusts[Spine], Math.Max(thrusts[Left], thrusts[Right])), Tolerance);
        }

        // The spine thruster stands about as far ahead of the centre of mass as the wing thrusters stand behind
        // it, so it pushes about as hard as both together.
        [Test]
        public void The_spine_thruster_balances_both_wing_thrusters()
        {
            layout.Split(1, 0, 0, thrusts);

            Assert.AreEqual(thrusts[Left], thrusts[Right], Tolerance);
            Assert.AreEqual(thrusts[Left] + thrusts[Right], thrusts[Spine], 0.1);
        }

        [Test]
        public void A_roll_fires_the_wing_thrusters_opposite_ways_and_not_the_spine()
        {
            layout.Split(0, 1, 0, thrusts);

            Assert.AreEqual(0.0, thrusts[Spine], Tolerance);
            Assert.AreEqual(1.0, thrusts[Right], Tolerance, "Raising the right wing pushes it up.");
            Assert.AreEqual(-1.0, thrusts[Left], Tolerance);
            Assert.AreEqual(0.0, Lift(thrusts), Tolerance);
        }

        [Test]
        public void A_roll_the_other_way_swaps_the_wing_thrusters()
        {
            layout.Split(0, -1, 0, thrusts);

            Assert.AreEqual(-1.0, thrusts[Right], Tolerance);
            Assert.AreEqual(1.0, thrusts[Left], Tolerance);
        }

        [Test]
        public void A_pitch_fires_the_spine_against_the_wings_without_lift()
        {
            layout.Split(0, 0, 0.5, thrusts);

            Assert.That(thrusts[Spine], Is.GreaterThan(0.0), "Raising the nose pushes the spine up.");
            Assert.That(thrusts[Left], Is.LessThan(0.0));
            Assert.AreEqual(thrusts[Left], thrusts[Right], Tolerance);
            Assert.AreEqual(0.0, Lift(thrusts), Tolerance);
            Assert.AreEqual(0.0, Roll(thrusts), Tolerance);
        }

        [TestCase(0.3, 0.2, -0.1)]
        [TestCase(-0.4, -0.3, 0.2)]
        [TestCase(0.1, 0.0, 0.5)]
        public void Motions_add_up(double lift, double roll, double pitch)
        {
            var alone = new double[3];
            var sum = new double[3];
            layout.Split(lift, 0, 0, alone);
            for (int i = 0; i < 3; i++) sum[i] += alone[i];
            layout.Split(0, roll, 0, alone);
            for (int i = 0; i < 3; i++) sum[i] += alone[i];
            layout.Split(0, 0, pitch, alone);
            for (int i = 0; i < 3; i++) sum[i] += alone[i];

            layout.Split(lift, roll, pitch, thrusts);

            for (int i = 0; i < 3; i++) Assert.AreEqual(sum[i], thrusts[i], Tolerance);
        }

        [Test]
        public void Thrust_beyond_a_full_jet_is_held_at_full()
        {
            layout.Split(3, 2, 0, thrusts);

            Assert.That(thrusts, Has.All.InRange(-1.0, 1.0));
            Assert.AreEqual(1.0, thrusts[Right], Tolerance);
        }

        [Test]
        public void Thrusters_on_one_line_are_rejected()
        {
            Assert.Throws<ArgumentException>(() =>
                new ThrusterLayout(new[] { 0.1, 0.0, -0.1 }, new[] { 0.0, 0.0, 0.0 }, 0.0, 0.0));
        }

        [Test]
        public void A_centre_of_mass_outside_the_thrusters_is_rejected()
        {
            Assert.Throws<ArgumentException>(() => new ThrusterLayout(Along, Across, 0.2, 0.0));
            Assert.Throws<ArgumentException>(() => new ThrusterLayout(Along, Across, MassAlong, 0.3));
        }

        [Test]
        public void Anything_but_three_thrusters_is_rejected()
        {
            Assert.Throws<ArgumentException>(() => new ThrusterLayout(new[] { 0.0, 1.0 }, new[] { 0.0, 1.0 }, 0.0, 0.0));
            Assert.Throws<ArgumentException>(() => layout.Split(0, 0, 0, new double[2]));
        }

        [Test]
        public void Places_and_motions_that_are_not_finite_are_rejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new ThrusterLayout(new[] { double.NaN, -0.29, -0.29 }, Across, MassAlong, 0.0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ThrusterLayout(Along, Across, double.PositiveInfinity, 0.0));
            Assert.Throws<ArgumentOutOfRangeException>(() => layout.Split(double.NaN, 0, 0, thrusts));
            Assert.Throws<ArgumentOutOfRangeException>(() => layout.Split(0, double.PositiveInfinity, 0, thrusts));
        }
    }
}
