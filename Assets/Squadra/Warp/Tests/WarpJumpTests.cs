using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using NUnit.Framework;
using Squadra.Warp;

namespace Squadra.Tests
{
    public class WarpJumpTests
    {
        static readonly WarpTiming Timing = new WarpTiming(gather: 2.4, herald: 1.2, hush: 0.2, wake: 2.8, cool: 1.1);
        static readonly WarpJump Leaving = new WarpJump(Timing, WarpWay.Leaving);
        static readonly WarpJump Arriving = new WarpJump(Timing, WarpWay.Arriving);

        [Test]
        public void Nothing_shows_before_the_gathering_and_after_the_wake()
        {
            Assert.That(Leaving.At(-2.5).Shown, Is.False);
            Assert.That(Leaving.At(-2.3).Shown, Is.True);
            Assert.That(Leaving.At(2.7).Shown, Is.True);
            Assert.That(Leaving.At(2.9).Shown, Is.False);
            Assert.That(Arriving.At(-1.3).Shown, Is.False);
            Assert.That(Arriving.At(-1.1).Shown, Is.True);
        }

        [Test]
        public void A_Dart_that_leaves_is_there_until_it_is_drawn_out_and_never_again()
        {
            Assert.That(Leaving.At(-5.0).Hull, Is.True);
            Assert.That(Leaving.At(-0.05).Hull, Is.True);
            Assert.That(Leaving.At(0.0).Hull, Is.False);
            Assert.That(Leaving.At(10.0).Hull, Is.False);
        }

        [Test]
        public void A_Dart_that_arrives_is_there_from_then_on()
        {
            Assert.That(Arriving.At(-5.0).Hull, Is.False);
            Assert.That(Arriving.At(0.0).Hull, Is.False);
            Assert.That(Arriving.At(0.2).Hull, Is.True);
            Assert.That(Arriving.At(10.0).Hull, Is.True);
        }

        [Test]
        public void The_hull_only_changes_places_with_its_light_while_it_is_all_light()
        {
            foreach (WarpJump jump in new[] { Leaving, Arriving })
            {
                bool before = jump.At(-3.0).Hull;
                for (double t = -3.0; t < 3.0; t += 0.001)
                {
                    WarpMoment moment = jump.At(t);
                    if (moment.Hull != before) Assert.That(moment.Light, Is.GreaterThan(0.99f), "at " + t);
                    before = moment.Hull;
                }
            }
        }

        [Test]
        public void Space_gathers_without_a_step_back_until_the_jump()
        {
            foreach (WarpJump jump in new[] { Leaving, Arriving })
            {
                float last = 0f;
                for (double t = -3.0; t < 0.0; t += 0.01)
                {
                    float gather = jump.At(t).Gather;
                    Assert.That(gather, Is.GreaterThanOrEqualTo(last), "at " + t);
                    last = gather;
                }

                Assert.That(last, Is.EqualTo(1f).Within(1e-3));
                Assert.That(jump.At(0.01).Gather, Is.Zero);
            }
        }

        [Test]
        public void The_engine_burns_while_space_gathers_and_is_cut_for_the_hush()
        {
            Assert.That(Leaving.At(-2.4).Flame, Is.Zero);
            Assert.That(Leaving.At(-0.8).Flame, Is.EqualTo(1f).Within(1e-3));
            Assert.That(Leaving.At(-0.01).Flame, Is.LessThan(0.05f));
            Assert.That(Leaving.At(0.1).Flame, Is.Zero);
            Assert.That(Leaving.At(-0.01).Hush, Is.GreaterThan(0.95f));
            Assert.That(Leaving.At(-0.25).Hush, Is.Zero);
        }

        [Test]
        public void The_hush_has_fallen_and_holds_before_the_nose_is_drawn_out()
        {
            foreach (WarpJump jump in new[] { Leaving, Arriving })
                for (double t = -WarpTiming.DrawsAhead - 0.04; t < 0.0; t += 0.005)
                    Assert.That(jump.At(t).Hush, Is.EqualTo(1f), "at " + t);
        }

        [Test]
        public void The_engine_of_a_Dart_that_arrived_burns_once_it_has_cooled_and_goes_out_again()
        {
            Assert.That(Arriving.At(0.5).Flame, Is.Zero);
            Assert.That(Arriving.At(1.1).Flame, Is.GreaterThan(0.3f));
            Assert.That(Arriving.At(2.799).Flame, Is.LessThan(0.01f));
        }

        [Test]
        public void A_Dart_under_way_burns_from_the_first_light_and_on_after_it_has_arrived()
        {
            var leaving = new WarpJump(Timing, WarpWay.Leaving, cruise: 0.4);
            var arriving = new WarpJump(Timing, WarpWay.Arriving, cruise: 0.4);

            Assert.That(leaving.At(-2.39).Flame, Is.EqualTo(0.4f).Within(1e-3));
            Assert.That(leaving.At(-0.8).Flame, Is.EqualTo(1f).Within(1e-3));
            Assert.That(leaving.At(-0.01).Flame, Is.LessThan(0.05f));
            Assert.That(arriving.At(0.5).Flame, Is.Zero);
            Assert.That(arriving.At(2.799).Flame, Is.EqualTo(0.4f).Within(1e-2));
        }

        [Test]
        public void The_shaders_draw_a_Dart_out_by_the_same_seconds()
        {
            string shared = File.ReadAllText(Path.Combine(Path.GetDirectoryName(ThisFile()), "..", "Shaders", "Warp.hlsl"));

            Assert.That(shared, Does.Contain(Constant("DrawsAhead", WarpTiming.DrawsAhead)));
            Assert.That(shared, Does.Contain(Constant("DrawSeconds", WarpTiming.DrawSeconds)));
        }

        static string Constant(string name, double value) =>
            string.Format(CultureInfo.InvariantCulture, "static const float {0} = {1:0.0###};", name, value);

        static string ThisFile([CallerFilePath] string path = "") => path;

        [Test]
        public void Every_moment_is_a_number_even_where_the_wake_is_short()
        {
            var jump = new WarpJump(new WarpTiming(2.4, 1.2, 0.2, 1.05, 0.5), WarpWay.Arriving);
            foreach (double t in new[] { -2.4, -0.2, 0.0, 0.75, 1.05, 2.0 })
                Assert.That(jump.At(t).Flame, Is.InRange(0f, 1f), "at " + t);
        }

        [Test]
        public void The_glow_of_a_Dart_that_arrived_cools_away()
        {
            Assert.That(Arriving.At(WarpTiming.DrawsAhead).Light, Is.EqualTo(1f));
            Assert.That(Arriving.At(0.7).Light, Is.InRange(0.1f, 0.9f));
            Assert.That(Arriving.At(1.5).Light, Is.Zero);
        }

        [Test]
        public void Times_that_make_no_sense_are_refused()
        {
            Assert.That(() => new WarpTiming(0.0, 1.0, 0.2, 1.0, 1.0), Throws.InstanceOf<System.ArgumentOutOfRangeException>());
            Assert.That(() => new WarpTiming(2.0, 0.2, 0.2, 1.0, 1.0), Throws.InstanceOf<System.ArgumentOutOfRangeException>());
            Assert.That(() => new WarpTiming(2.0, 1.0, 0.9 * WarpTiming.DrawsAhead, 1.0, 1.0), Throws.InstanceOf<System.ArgumentOutOfRangeException>());
        }
    }
}
