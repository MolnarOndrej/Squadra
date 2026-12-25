using System;
using System.Numerics;
using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class AttitudesTests
    {
        const double Quarter = 0.5 * Math.PI;

        static void Same(Vector3 expected, Vector3 actual, float within = 1e-5f)
        {
            Assert.Less(Vector3.Distance(expected, actual), within, expected + " and " + actual);
        }

        [Test]
        public void At_rest_it_looks_along_z_with_its_back_up()
        {
            Quaternion lies = Attitudes.Of(0.0, 0.0, 0.0);

            Same(Vector3.UnitZ, Vector3.Transform(Vector3.UnitZ, lies));
            Same(Vector3.UnitY, Vector3.Transform(Vector3.UnitY, lies));
        }

        [Test]
        public void A_heading_turns_clockwise_from_above_and_a_climb_raises_the_nose()
        {
            Same(Vector3.UnitX, Vector3.Transform(Vector3.UnitZ, Attitudes.Of(Quarter, 0.0, 0.0)));
            Same(Vector3.UnitY, Vector3.Transform(Vector3.UnitZ, Attitudes.Of(0.0, Quarter, 0.0)));
        }

        [Test]
        public void A_bank_lowers_the_right_wing_and_leaves_the_nose_alone()
        {
            Quaternion lies = Attitudes.Of(0.7, 0.2, 0.5);

            Assert.Less(Vector3.Transform(Vector3.UnitX, lies).Y, -0.4f);
            Same(Vector3.Transform(Vector3.UnitZ, Attitudes.Of(0.7, 0.2, 0.0)), Vector3.Transform(Vector3.UnitZ, lies));
        }

        [TestCase(0.4, 0.3)]
        [TestCase(-2.8, -0.9)]
        [TestCase(3.0, 0.0)]
        public void The_way_it_looks_gives_back_its_heading_and_climb(double heading, double climb)
        {
            Vector3 way = 3f * Vector3.Transform(Vector3.UnitZ, Attitudes.Of(heading, climb, 1.1));

            Assert.AreEqual(heading, Attitudes.HeadingOf(way), 1e-5);
            Assert.AreEqual(climb, Attitudes.ClimbOf(way), 1e-5);
        }

        [Test]
        public void A_small_turn_is_told_about_the_axes_of_the_first_attitude()
        {
            Quaternion from = Attitudes.Of(1.9, 0.6, -0.8);
            var turn = new Vector3(0.002f, -0.001f, 0.003f);
            Quaternion to = from * Attitudes.About(Vector3.UnitX, turn.X) * Attitudes.About(Vector3.UnitY, turn.Y)
                * Attitudes.About(Vector3.UnitZ, turn.Z);

            Same(turn, Attitudes.Turned(from, to), 1e-5f);
        }

        [Test]
        public void The_same_attitude_told_with_the_other_sign_is_no_turn()
        {
            Quaternion lies = Attitudes.Of(1.0, 0.2, 0.3);

            Same(Vector3.Zero, Attitudes.Turned(lies, Quaternion.Negate(lies)));
        }
    }
}
