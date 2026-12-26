using System;
using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class TurntableRoundTests
    {
        const float Degrees = 70f;
        const float Turn = 14f;
        const float Rest = 12f;

        static TurntableRound Round(float rested = 0f) => new TurntableRound(Degrees, Turn, Rest, rested);

        [Test]
        public void It_rests_turns_rests_and_turns_back()
        {
            TurntableRound round = Round();
            round.Advance(Rest);
            Assert.That(round.Angle, Is.EqualTo(0f).Within(1e-4f));
            round.Advance(Turn * 0.5);
            Assert.That(round.Angle, Is.EqualTo(Degrees * 0.5f).Within(1e-3f));
            round.Advance(Turn * 0.5);
            Assert.That(round.Angle, Is.EqualTo(Degrees).Within(1e-3f));
            round.Advance(Rest);
            Assert.That(round.Angle, Is.EqualTo(Degrees).Within(1e-3f));
            round.Advance(Turn * 0.5);
            Assert.That(round.Angle, Is.EqualTo(Degrees * 0.5f).Within(1e-3f));
            round.Advance(Turn * 0.5);
            Assert.That(round.Angle, Is.EqualTo(0f).Within(1e-3f));
        }

        [Test]
        public void It_sets_off_and_stops_gently()
        {
            TurntableRound round = Round(Rest);
            const double Step = 0.1;
            float before = round.Angle;
            float speed = 0f;
            for (double t = 0.0; t < Turn + Rest; t += Step)
            {
                round.Advance(Step);
                float now = (round.Angle - before) / (float)Step;
                Assert.That(Math.Abs(now - speed), Is.LessThan(0.3f), "a jolt after " + t + " seconds");
                Assert.That(now, Is.InRange(-0.01f, 7.6f));
                before = round.Angle;
                speed = now;
            }
        }

        [Test]
        public void Asked_to_set_off_it_cuts_its_rest_short_and_never_jumps()
        {
            TurntableRound round = Round();
            for (int end = 0; end < 2; end++)
            {
                round.Advance(3.0);
                float before = round.Angle;
                round.SetOff();
                Assert.That(round.Angle, Is.EqualTo(before).Within(1e-3f));
                round.Advance(1.0);
                Assert.That(Math.Abs(round.Angle - before), Is.GreaterThan(0.5f));
                round.Advance(Turn - 1.0);
            }

            Assert.That(round.Angle, Is.EqualTo(0f).Within(1e-3f));
        }

        [Test]
        public void Asked_while_it_turns_it_just_goes_on([Values(0.1, 5.0, 13.9, 26.1, 30.0, 39.9)] double turned)
        {
            TurntableRound asked = Round(Rest);
            TurntableRound left = Round(Rest);
            asked.Advance(turned);
            left.Advance(turned);
            asked.SetOff();
            asked.Advance(2.0);
            left.Advance(2.0);
            Assert.That(asked.Angle, Is.EqualTo(left.Angle).Within(1e-3f));
        }

        [Test]
        public void One_long_step_equals_many_short_ones()
        {
            TurntableRound one = Round();
            TurntableRound many = Round();
            one.Advance(70.0);
            for (int i = 0; i < 700; i++) many.Advance(0.1);
            Assert.That(many.Angle, Is.EqualTo(one.Angle).Within(1e-2f));
        }

        [Test]
        public void What_no_turntable_could_do_is_refused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TurntableRound(Degrees, 0f, Rest));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TurntableRound(Degrees, Turn, -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TurntableRound(Degrees, Turn, Rest, Rest + 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => Round().Advance(-1.0));
        }
    }
}
