using System;
using System.Numerics;
using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class PatrolTimesTests
    {
        static readonly PatrolPass Left = Straight(20f);
        static readonly PatrolPass Right = Straight(30f);

        static PatrolPass Straight(float length) => new PatrolPass(
            new SquadronWay(Vector3.Zero, Vector3.UnitZ * 5f, Vector3.UnitZ * length, 4f, 1f, 0.4f), 1, 1f, 0f, 0f, 0f, 0f, 0f);

        [Test]
        public void Each_comes_in_its_turn_after_its_own_time()
        {
            var times = new PatrolTimes(new[] { Left, Right, Left }, new[] { 70f, 100f, 85f });

            Assert.AreEqual(255.0, times.Length, 1e-6);
            AssertPassing(times, 3.0, Left, 3.0);
            AssertPassing(times, 25.0, null, 25.0);
            AssertPassing(times, 95.0, Right, 25.0);
            AssertPassing(times, 171.0, Left, 1.0);
            AssertPassing(times, 254.0, null, 84.0);
            AssertPassing(times, 256.0, Left, 1.0);
            AssertPassing(times, -254.0, Left, 1.0);
        }

        static void AssertPassing(PatrolTimes times, double time, PatrolPass expected, double since)
        {
            Assert.AreSame(expected, times.At(time, out double seconds), "at " + time);
            Assert.AreEqual(since, seconds, 1e-6, "at " + time);
        }

        [Test]
        public void Without_any_none_comes()
        {
            Assert.IsNull(new PatrolTimes(Array.Empty<PatrolPass>(), Array.Empty<float>()).At(5.0, out _));
        }

        [Test]
        public void Two_never_pass_at_once()
        {
            Assert.Throws<ArgumentException>(() => new PatrolTimes(new[] { Right, Left }, new[] { 29f, 60f }));
            Assert.Throws<ArgumentException>(() => new PatrolTimes(new[] { Right, Left }, new[] { 60f }));
        }
    }
}
