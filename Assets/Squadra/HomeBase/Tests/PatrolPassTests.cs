using System;
using System.Numerics;
using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class PatrolPassTests
    {
        const int Count = 5;
        const float Speed = 2f;
        const float Cascade = 0.12f;

        static PatrolPass Pass(int count = Count) => new PatrolPass(
            new SquadronWay(new Vector3(-2f, 1f, 20f), new Vector3(9f, 3f, 18f), new Vector3(20f, 7f, 1f), 16f, 2.5f, 0.8f),
            count, Speed, 1.25f, 0.7f, 0.4f, Cascade, 40f);

        // How far its right wing hangs below its left one.
        static float BankOf(SquadronDart dart) => -Vector3.Transform(Vector3.UnitX, dart.Attitude).Y;

        [Test]
        public void Every_one_repeats_the_leaders_lean_and_bursts_a_moment_later()
        {
            PatrolPass pass = Pass();
            bool leaned = false;
            for (double t = 4.0; t < pass.Seconds - 5.0; t += 0.05)
            {
                SquadronDart leader = pass.At(0, t);
                for (int i = 1; i < Count; i++)
                {
                    SquadronDart one = pass.At(i, t + i * Cascade);
                    if (!one.Shown) continue;

                    Assert.AreEqual(leader.Roll, one.Roll, 1e-4f, "Dart " + i + " at " + t);
                    Assert.AreEqual(leader.Lift, one.Lift, 1e-4f, "Dart " + i + " at " + t);
                    Assert.AreEqual(BankOf(leader), BankOf(one), 0.05f, "Dart " + i + " at " + t);
                }

                leaned |= BankOf(leader) > 0.6f;
            }

            Assert.IsTrue(leaned, "they never leaned into the bend");
        }

        [Test]
        public void Their_engines_stay_dark_and_the_nozzles_fire_only_where_the_bend_begins_and_ends()
        {
            PatrolPass pass = Pass();
            int bursts = 0;
            bool firing = false;
            for (double t = 0.0; t < pass.Seconds; t += 0.02)
            {
                SquadronDart leader = pass.At(0, t);
                bool fires = leader.Roll != 0f || leader.Lift != 0f;
                if (fires && !firing) bursts++;
                firing = fires;

                Assert.AreEqual(0f, leader.Main);
            }

            // One sets them leaning and one stops that, at either end of the bend.
            Assert.AreEqual(4, bursts);
        }

        [Test]
        public void They_never_jump_and_keep_their_distance()
        {
            PatrolPass pass = Pass();
            const float step = 0.02f;
            for (int i = 0; i < Count; i++)
            {
                SquadronDart before = pass.At(i, 0.0);
                for (double t = step; t < pass.Seconds; t += step)
                {
                    SquadronDart now = pass.At(i, t);
                    if (before.Shown && now.Shown)
                    {
                        Assert.Less(Vector3.Distance(before.Position, now.Position), 1.4f * Speed * step, "Dart " + i + " at " + t);
                        Assert.Greater(Math.Abs(Quaternion.Dot(before.Attitude, now.Attitude)), 0.9998f, "Dart " + i + " at " + t);
                    }

                    // It comes out of a speck and goes into one.
                    Assert.AreEqual(before.Size, now.Size, 0.03f, "Dart " + i + " at " + t);
                    // On the outside of the bend they draw a little apart.
                    if (i > 0 && now.Shown && pass.At(i - 1, t).Shown)
                        Assert.AreEqual(1.49f, Vector3.Distance(now.Position, pass.At(i - 1, t).Position), 0.2f, "Dart " + i + " at " + t);
                    before = now;
                }

                Assert.Less(before.Size, 0.03f);
            }
        }

        [Test]
        public void It_is_as_long_as_the_last_one_needs()
        {
            PatrolPass pass = Pass();

            Assert.IsFalse(pass.At(0, 0.0).Shown);
            Assert.IsTrue(pass.At(0, 0.5).Shown);
            Assert.IsTrue(pass.At(Count - 1, pass.Seconds - 0.2f).Shown);
            Assert.IsFalse(pass.At(Count - 1, pass.Seconds + 0.01f).Shown);
            Assert.AreEqual(Pass(1).Seconds + 4 * 1.25f / Speed, pass.Seconds, 1e-4f);
        }
    }
}
