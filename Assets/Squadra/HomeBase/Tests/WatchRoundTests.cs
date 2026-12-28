using System;
using System.Numerics;
using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class WatchRoundTests
    {
        static readonly Vector3 Spot = new Vector3(11.7f, 0.14f, -1.5f);

        static WatchRound Round() => new WatchRound(new WatchPlan { Spot = Spot });

        [Test]
        public void They_stand_side_by_side_on_their_spots_before_they_set_off_and_once_they_are_back()
        {
            WatchRound round = Round();
            foreach (double t in new[] { -5.0, 0.0, round.LandedAt + 0.01, round.Seconds - 0.01, round.Seconds })
            {
                for (int i = 0; i < WatchRound.Darts; i++)
                {
                    SquadronDart dart = round.At(i, t);

                    Assert.AreEqual(1f, dart.Size, "at " + t);
                    Assert.AreEqual(0.36f, Vector3.Distance(Spot, dart.Position), 1e-3f, "at " + t);
                    Assert.AreEqual(Spot.Y, dart.Position.Y, 1e-4f, "at " + t);
                    Assert.AreEqual(1f, dart.Top.Y, 1e-4f, "at " + t);
                    Assert.AreEqual(MathF.Cos(new WatchPlan().Heading * MathF.PI / 180f), dart.Nose.Z, 1e-3f, "at " + t);
                    Assert.IsTrue(dart.Main == 0f && dart.Lift == 0f && dart.Roll == 0f && dart.Pitch == 0f, "at " + t);
                }
            }
        }

        [Test]
        public void Each_lands_on_the_spot_it_left()
        {
            WatchRound round = Round();
            for (int i = 0; i < WatchRound.Darts; i++)
                Assert.Less(Vector3.Distance(round.At(i, 0.0).Position, round.At(i, round.LandedAt + 1.0).Position), 1e-3f);
        }

        [Test]
        public void Nothing_about_them_ever_jumps()
        {
            WatchRound round = Round();
            const float step = 0.01f;
            for (int i = 0; i < WatchRound.Darts; i++)
            {
                SquadronDart before = round.At(i, 0.0);
                Vector3 speed = Vector3.Zero;
                bool shown = true;
                for (double t = step; t < 2.0 * round.Seconds; t += step)
                {
                    SquadronDart now = round.At(i, t);
                    Assert.AreEqual(before.Size, now.Size, 0.02f, "Dart " + i + " at " + t);
                    if (before.Shown && now.Shown)
                    {
                        Vector3 goes = (now.Position - before.Position) / step;
                        if (shown) Assert.Less(Vector3.Distance(speed, goes), 0.09f, "Dart " + i + " at " + t);
                        Assert.Greater(Math.Abs(Quaternion.Dot(before.Attitude, now.Attitude)), 0.9995f, "Dart " + i + " at " + t);
                        speed = goes;
                    }

                    shown = before.Shown && now.Shown;
                    before = now;
                }
            }
        }

        [Test]
        public void They_are_both_there_or_both_away_and_never_touch()
        {
            WatchRound round = Round();
            int spells = 0;
            bool away = false;
            for (double t = 0.0; t < round.Seconds; t += 0.02)
            {
                SquadronDart first = round.At(0, t), second = round.At(1, t);
                if (!first.Shown && !second.Shown && !away) spells++;
                away = !first.Shown && !second.Shown;
                if (!first.Shown || !second.Shown) continue;

                // Side by side they need the width of a hull between them, whichever way they lie.
                Vector3 between = second.Position - first.Position;
                Vector3 across = between - first.Nose * Vector3.Dot(between, first.Nose);
                Assert.Greater(across.Length(), 0.64f, "at " + t);
            }

            Assert.AreEqual(1, spells);
        }

        [Test]
        public void The_engines_burn_once_to_leave_and_once_tail_first_to_stop()
        {
            WatchRound round = Round();
            const float step = 0.02f;
            int burns = 0;
            bool burning = false;
            for (double t = 0.0; t < round.Seconds; t += step)
            {
                SquadronDart leader = round.At(0, t);
                if (leader.Main > 0f && !burning)
                {
                    burns++;
                    Assert.Greater(Vector3.Distance(Spot, leader.Position), 0.8f, "it burned on its spot");
                }

                burning = leader.Main > 0f;
                if (leader.Main < 0.2f) continue;

                Vector3 before = round.At(0, t - step).Position, after = round.At(0, t + step).Position;
                Vector3 push = after - 2f * leader.Position + before;
                Assert.Greater(Vector3.Dot(Vector3.Normalize(push), leader.Nose), 0.98f, "at " + t);
            }

            Assert.AreEqual(2, burns);
        }

        [Test]
        public void The_nozzles_lift_them_off_and_set_them_down()
        {
            WatchRound round = Round();

            Assert.Greater(round.At(0, 0.2).Lift, 0.8f);
            Assert.AreEqual(0f, round.At(0, 1.2).Lift);
            // It sinks because the upper ones pushed it down, and the lower ones stop it.
            Assert.Greater(round.At(0, round.LandedAt - 0.12 - 0.2).Lift, 0.8f);
        }

        [Test]
        public void The_second_does_what_the_first_did_a_blink_before()
        {
            WatchRound round = Round();
            for (double t = 0.0; t < round.LandedAt; t += 0.05)
            {
                SquadronDart first = round.At(0, t), second = round.At(1, t + 0.12);
                Assert.Greater(Math.Abs(Quaternion.Dot(first.Attitude, second.Attitude)), first.Shown ? 0.99999f : -1f, "at " + t);
                Assert.AreEqual(first.Main, second.Main, 1e-3f, "at " + t);
            }
        }

        [Test]
        public void A_plan_that_does_not_work_out_is_refused()
        {
            Assert.Throws<ArgumentException>(() => new WatchRound(new WatchPlan { ComesAfter = 9f }));
            Assert.Throws<ArgumentException>(() => new WatchRound(new WatchPlan { ComeDistance = 5f }));
        }
    }
}
