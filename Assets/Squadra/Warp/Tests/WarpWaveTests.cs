using System.Numerics;
using NUnit.Framework;
using Squadra.Warp;

namespace Squadra.Tests
{
    public class WarpWaveTests
    {
        static readonly Vector2[] Arrow =
        {
            new Vector2(-1f, -1f), new Vector2(0f, 0f), new Vector2(1f, -1f), new Vector2(-2f, -2f), new Vector2(2f, -2f),
        };

        [Test]
        public void The_foremost_Dart_jumps_first()
        {
            var wave = new WarpWave(Arrow, 0.1, 10.0);

            Assert.That(wave.Leader, Is.EqualTo(1));
            Assert.That(wave.DelayOf(1), Is.Zero);
        }

        [Test]
        public void The_wave_runs_outward_and_both_arms_go_together()
        {
            var wave = new WarpWave(Arrow, 0.1, 10.0);

            Assert.That(wave.DelayOf(0), Is.GreaterThan(0.0).And.EqualTo(wave.DelayOf(2)).Within(1e-9));
            Assert.That(wave.DelayOf(3), Is.GreaterThan(wave.DelayOf(0)).And.EqualTo(wave.DelayOf(4)).Within(1e-9));
            Assert.That(wave.Seconds, Is.EqualTo(wave.DelayOf(3)).Within(1e-9));
        }

        [Test]
        public void A_large_fleet_takes_no_longer_than_the_longest_wave()
        {
            var places = new Vector2[300];
            for (int i = 0; i < places.Length; i++) places[i] = new Vector2(i % 20, -(i / 20) * 3f);

            var wave = new WarpWave(places, 0.1, 0.9);

            Assert.That(wave.Seconds, Is.EqualTo(0.9).Within(1e-6));
            for (int i = 0; i < places.Length; i++) Assert.That(wave.DelayOf(i), Is.InRange(0.0, 0.9 + 1e-6));
        }

        [Test]
        public void One_Dart_alone_jumps_at_once()
        {
            var wave = new WarpWave(new[] { new Vector2(3f, 4f) }, 0.1, 1.0);

            Assert.That(wave.Seconds, Is.Zero);
            Assert.That(wave.DelayOf(0), Is.Zero);
        }

        [Test]
        public void Darts_in_the_same_place_jump_together()
        {
            var wave = new WarpWave(new Vector2[4], 0.1, 0.5);

            for (int i = 0; i < wave.Count; i++) Assert.That(wave.DelayOf(i), Is.Zero);
        }

        [Test]
        public void An_empty_squadron_is_refused()
        {
            Assert.That(() => new WarpWave(new Vector2[0], 0.1, 1.0), Throws.ArgumentException);
        }
    }
}
