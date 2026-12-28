using System;
using System.Numerics;
using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class SalutePassTests
    {
        const double Step = 0.02;

        static readonly SalutePlan Plan = new SalutePlan();
        static readonly SalutePass Pass = Make(Plan);

        static SalutePass Make(SalutePlan plan) => new SalutePass(
            new SquadronWay(new Vector3(1.85f, 6f, -22.2f), new Vector3(-5f, 5f, -1f), new Vector3(-46f, 4f, 30f), 18f, 7.4f, 1.9f), plan);

        // How far its right wing hangs below its left one.
        static float BankOf(SquadronDart dart) => -Vector3.Transform(Vector3.UnitX, dart.Attitude).Y;

        [Test]
        public void They_come_as_an_arrow_with_two_arms_alike()
        {
            SquadronDart leader = Pass.At(0, 1.0);
            Quaternion level = Quaternion.Conjugate(leader.Attitude);
            for (int rank = 1; rank <= Plan.Darts / 2; rank++)
            {
                Vector3 left = Vector3.Transform(Pass.At(2 * rank - 1, 1.0).Position - leader.Position, level);
                Vector3 right = Vector3.Transform(Pass.At(2 * rank, 1.0).Position - leader.Position, level);

                Assert.AreEqual(-rank * Plan.Behind, left.Z, 1e-3f);
                Assert.AreEqual(-rank * Plan.Beside, left.X, 1e-3f);
                Assert.AreEqual(left.Z, right.Z, 1e-3f);
                Assert.AreEqual(-left.X, right.X, 1e-3f);
            }
        }

        [Test]
        public void The_whole_arrow_leans_into_the_bend_as_one_wing()
        {
            float most = 0f;
            double mostAt = 0.0;
            for (double t = 0.0; t < Pass.Seconds; t += Step)
            {
                SquadronDart leader = Pass.At(0, t);
                if (!leader.Shown) break;

                float bank = BankOf(leader);
                if (Math.Abs(bank) > Math.Abs(most))
                {
                    most = bank;
                    mostAt = t;
                }

                for (int i = 1; i < Pass.Count; i++)
                {
                    SquadronDart one = Pass.At(i, t);
                    if (one.Shown) Assert.AreEqual(bank, BankOf(one), 0.17f, "Dart " + i + " at " + t);
                }
            }

            // To the left, so the left wing hangs.
            Assert.AreEqual(-Math.Sin(Plan.Bank * Math.PI / 180.0), most, 0.02);
            SquadronDart outerLeft = Pass.At(3, mostAt);
            SquadronDart outerRight = Pass.At(4, mostAt);
            Assert.Greater(outerRight.Position.Y - outerLeft.Position.Y, 1.5f, "The arms stay level while the Darts lean.");
        }

        [Test]
        public void They_burn_once_and_all_together()
        {
            int burns = 0;
            bool burning = false;
            for (double t = 0.0; t < Pass.Seconds; t += Step)
            {
                float push = Pass.At(0, t).Main;
                if (push > 0f && !burning) burns++;
                burning = push > 0f;
                // At the very moments of its beginning and end rounding decides.
                if (Math.Abs(t - Plan.BurnsAt) > 1e-3 && Math.Abs(t - Plan.BurnsAt - Plan.BurnSeconds) > 1e-3)
                    Assert.AreEqual(t > Plan.BurnsAt && t < Plan.BurnsAt + Plan.BurnSeconds, burning, "at " + t);
                for (int i = 1; i < Pass.Count; i++)
                {
                    SquadronDart one = Pass.At(i, t);
                    if (one.Shown) Assert.AreEqual(push, one.Main, 1e-6f, "Dart " + i + " at " + t);
                }
            }

            Assert.AreEqual(1, burns);
        }

        [Test]
        public void Nothing_jumps_and_only_the_burn_makes_them_faster()
        {
            for (int i = 0; i < Pass.Count; i++)
            {
                SquadronDart before = Pass.At(i, 0.0);
                for (double t = Step; t < Pass.Seconds; t += Step)
                {
                    SquadronDart now = Pass.At(i, t);
                    if (!now.Shown) break;

                    double speed = Vector3.Distance(before.Position, now.Position) / Step;
                    double fastest = t > Plan.BurnsAt ? Plan.Speed + Plan.BurnSpeed : Plan.Speed;
                    // Those outside the bend go a longer way round, and the arms swing up and down as they lean.
                    Assert.Less(speed, fastest + 1.6, "Dart " + i + " at " + t);
                    Assert.Greater(speed, Plan.Speed - 1.6, "Dart " + i + " at " + t);
                    double turned = 2.0 * Math.Acos(Math.Min(1.0, Math.Abs(Quaternion.Dot(before.Attitude, now.Attitude))));
                    Assert.Less(turned / Step, 1.8, "Dart " + i + " at " + t);
                    before = now;
                }
            }
        }

        [Test]
        public void They_stay_close_and_never_touch()
        {
            for (double t = 0.0; t < Pass.Seconds; t += 0.05)
                for (int a = 0; a < Pass.Count; a++)
                    for (int b = a + 1; b < Pass.Count; b++)
                    {
                        SquadronDart one = Pass.At(a, t);
                        SquadronDart other = Pass.At(b, t);
                        if (!one.Shown || !other.Shown) continue;

                        float apart = Vector3.Distance(one.Position, other.Position);
                        Assert.Greater(apart, 0.95f, a + " and " + b + " at " + t);
                        Assert.Less(apart, 3.2f, a + " and " + b + " at " + t);
                    }
        }

        [Test]
        public void Nobody_is_there_before_they_come_and_after_they_are_gone()
        {
            for (int i = 0; i < Pass.Count; i++)
            {
                Assert.IsFalse(Pass.At(i, -0.01).Shown);
                Assert.IsTrue(Pass.At(i, 0.0).Shown);
                Assert.IsFalse(Pass.At(i, Pass.Seconds).Shown);
                Assert.Less(Pass.At(i, Pass.Seconds - 0.05).Size, 0.05f, "Dart " + i + " would vanish at once.");
            }
        }

        [Test]
        public void An_arrow_has_a_leader_and_two_arms_alike()
        {
            Assert.Throws<ArgumentException>(() => Make(new SalutePlan { Darts = 4 }));
            Assert.Throws<ArgumentException>(() => Make(new SalutePlan { BurnSeconds = 0f }));
            Assert.Throws<ArgumentNullException>(() => Make(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pass.At(5, 1.0));
        }
    }
}
