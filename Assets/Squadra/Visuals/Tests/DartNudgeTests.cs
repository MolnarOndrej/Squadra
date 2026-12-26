using System;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>Exercises the push and catch behind a sidestep in battle and a correction in orbit.</summary>
    public class DartNudgeTests
    {
        const float Frequency = 0.14f;
        const float Share = 0.2f;

        static DartNudge At(float time) => new DartNudge(time, Frequency, 0f, Share);

        [Test]
        public void It_goes_out_and_comes_back_and_then_rests()
        {
            float moving = Share / Frequency;
            Assert.That(At(0f).Amount, Is.Zero);
            Assert.That(At(0.5f * moving).Amount, Is.EqualTo(1f).Within(1e-4f));
            for (float time = moving + 0.01f; time < 1f / Frequency - 0.01f; time += 0.1f)
            {
                Assert.That(At(time).Amount, Is.EqualTo(0f).Within(1e-5f));
                Assert.That(At(time).Lift, Is.Zero);
                Assert.That(At(time).Torque(20f, 100f), Is.Zero);
            }
            Assert.That(At(1.5f * moving + 1f / Frequency).Amount, Is.EqualTo(At(1.5f * moving).Amount).Within(1e-3f));
        }

        [Test]
        public void The_thrusters_push_the_way_it_speeds_up()
        {
            const float Step = 0.01f;
            for (float time = 0.1f; time < Share / Frequency - 0.1f; time += 0.05f)
            {
                float faster = At(time + Step).Amount - 2f * At(time).Amount + At(time - Step).Amount;
                if (MathF.Abs(faster) < 1e-5f) continue;
                Assert.That(MathF.Sign(At(time).Lift), Is.EqualTo(MathF.Sign(faster)), "at " + time);
                Assert.That(MathF.Abs(At(time).Lift), Is.LessThanOrEqualTo(1f));
            }
        }

        [Test]
        public void The_torque_is_what_turns_the_hull()
        {
            const float Step = 0.02f;
            const float Roll = 20f;
            const float AtFull = 400f;
            float time = 0.3f;
            float faster = Roll * (At(time + Step).Amount - 2f * At(time).Amount + At(time - Step).Amount) / (Step * Step);
            Assert.That(At(time).Torque(Roll, AtFull) * AtFull, Is.EqualTo(faster).Within(MathF.Abs(faster) * 0.02f));
        }
    }
}
