using System.Numerics;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    public class DartBoltTests
    {
        [Test]
        public void ChargingAndCancellingDoNotSwitchGuns()
        {
            var guns = new DartGuns();
            guns.Prepare(0.06f);
            Assert.That(guns.Charge, Is.EqualTo(0.5f).Within(1e-5f));
            guns.Cancel();
            Assert.That(guns.Charge, Is.Zero);
            Assert.That(guns.Barrel, Is.Zero);
            guns.Prepare(0f);
            Assert.That(guns.Charge, Is.EqualTo(1f));
            guns.Fire();
            Assert.That(guns.Charge, Is.Zero);
            Assert.That(guns.Barrel, Is.EqualTo(1));
            guns.Fire();
            Assert.That(guns.Barrel, Is.Zero);
        }

        [Test]
        public void AShotContinuesStraightWhileFading()
        {
            var shot = new DartBolt(Vector2.One, new Vector2(3, -4), 0.6f);
            Assert.That(shot.Brightness(0.6f), Is.EqualTo(1f).Within(1e-5f));
            Assert.That(shot.Brightness(0.7f), Is.GreaterThan(shot.Brightness(0.8f)));
            Assert.That(shot.Brightness(0.8f), Is.Positive);
            Assert.That(shot.Brightness(shot.Lifetime), Is.Zero);
            Assert.That(shot.At(0.75f), Is.EqualTo(new Vector2(3.25f, -2f)));
            Assert.That(shot.At(0.875f), Is.EqualTo(new Vector2(3.625f, -2.5f)));
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void AShotThatCrossesTwoDartsMeetsTheNearNoseFirst(int sign)
        {
            Vector2 axis = sign * Vector2.UnitX;
            float heading = sign > 0 ? System.MathF.PI : 0f;
            float near = DartBolt.Contact(-2 * axis, 2 * axis, default, default, heading, 1, 0);
            float far = DartBolt.Contact(-2 * axis, 2 * axis, axis, axis, heading, 1, 0);
            Assert.That(near, Is.EqualTo(0.375f).Within(1e-5f));
            Assert.That(far, Is.GreaterThan(near));
        }

        [Test]
        public void CrossingDuringASidestepGivesTheSameContactAtHalfSteps()
        {
            Vector2 x = Vector2.UnitX, y = Vector2.UnitY;
            float whole = DartBolt.Contact(-x, x, -y, y, System.MathF.PI, 1, 0);
            float first = DartBolt.Contact(-x, default, -y, default, System.MathF.PI, 1, 0);
            Assert.That(whole, Is.InRange(0.4f, 0.5f));
            Assert.That(whole, Is.EqualTo(first * 0.5f).Within(1e-5f));
            Assert.That(DartBolt.Contact(-x, x, default, 2 * y, System.MathF.PI, 1, 0), Is.EqualTo(float.PositiveInfinity));
        }

        [Test]
        public void RollingAWingClearLeavesNoStrike()
        {
            var a = new Vector2(-1, 0.24f);
            var b = new Vector2(1, 0.24f);
            Assert.That(DartBolt.Contact(a, b, default, default, 0, 1, 0), Is.LessThan(1));
            Assert.That(DartBolt.Contact(a, b, default, default, 0, 1, 60), Is.EqualTo(float.PositiveInfinity));
        }
    }
}
