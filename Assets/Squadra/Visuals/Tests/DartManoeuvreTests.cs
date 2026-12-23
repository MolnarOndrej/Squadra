using System;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    public class DartManoeuvreTests
    {
        readonly ThrusterLayout layout = new ThrusterLayout(new[] { -0.29, -0.29, 0.04 },
            new[] { -0.14, 0.14, 0.0 }, -0.13, 0);
        readonly double[] ports = new double[3];

        [TestCase(0.5, 0, 0)]
        [TestCase(-0.5, 0, 0)]
        [TestCase(0, -0.55, 90)]
        [TestCase(0, 0.55, -90)]
        public void Jets_follow_acceleration_on_both_legs_and_go_dark_at_rest(double lift, double slide, double roll)
        {
            DartManoeuvre At(double t) => new DartManoeuvre(t, lift, slide, roll);
            const double step = 0.0001;
            for (int i = 0; i < 210; i++)
            {
                double now = (i + 0.5) / 100;
                DartManoeuvre move = At(now);
                DartThrust push = move.Thrust;
                layout.Split(push.Lift, push.Roll, push.Pitch, ports);
                double acceleration = (At(now + step).Amount - 2 * move.Amount + At(now - step).Amount) / (step * step);
                if (Math.Abs(acceleration) < 1e-6)
                {
                    Assert.That(ports, Has.All.EqualTo(0).Within(1e-9));
                    continue;
                }

                if (roll == 0)
                {
                    foreach (double port in ports) Assert.Greater(port * lift * acceleration, 0);
                    Assert.AreEqual(0, push.Roll);
                }
                else
                {
                    Assert.Less(ports[0] * roll * acceleration, 0);
                    Assert.Greater(ports[1] * roll * acceleration, 0);
                    Assert.Greater(ports[2] * acceleration, 0);
                    Assert.LessOrEqual(Math.Abs(push.Roll) + Math.Abs(push.Lift), 1);
                }
                Assert.AreEqual(0, push.Main);
                Assert.AreEqual(0, push.Pitch);
            }
        }

        [Test]
        public void Lift_switches_faces_at_peak_speed_and_releases_at_both_stops()
        {
            DartManoeuvre Lift(double time) => new DartManoeuvre(time, 0.5, 0, 0);
            Assert.AreEqual(0, Lift(0.1).Amount);
            Assert.Greater(Lift(0.31).Thrust.Lift, 0.9);
            Assert.AreEqual(0.5, Lift(0.675).Amount, 1e-9);
            Assert.AreEqual(0, Lift(0.675).Thrust.Lift, 1e-9);
            Assert.Less(Lift(1.04).Thrust.Lift, -0.9);
            Assert.AreEqual(1, Lift(1.2).Amount);
            Assert.AreEqual(0, Lift(1.2).Thrust.Lift);
            Assert.Less(Lift(1.36).Thrust.Lift, -0.9);
            Assert.Greater(Lift(2.09).Thrust.Lift, 0.9);
            Assert.AreEqual(0, Lift(DartManoeuvre.Duration).Thrust.Lift);
        }
    }
}
