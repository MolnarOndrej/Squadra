using NUnit.Framework;
using Squadra.Menus;

namespace Squadra.Tests
{
    public class SliderKeyRepeatTests
    {
        [TestCase(-1)]
        [TestCase(1)]
        public void A_held_direction_repeats_on_elapsed_real_time(int direction)
        {
            var repeat = new SliderKeyRepeat();
            Assert.IsTrue(repeat.Begin(direction, 10d));
            Assert.IsFalse(repeat.ShouldRepeat(direction, 10.1d));
            Assert.IsFalse(repeat.Begin(direction, 10.2d), "a native repeat must not restart the delay");
            Assert.IsTrue(repeat.ShouldRepeat(direction, 10.51d));
            Assert.IsFalse(repeat.ShouldRepeat(direction, 10.52d));
            Assert.IsTrue(repeat.ShouldRepeat(direction, 10.63d));
        }

        [Test]
        public void Releasing_the_key_requires_a_fresh_press_and_delay()
        {
            var repeat = new SliderKeyRepeat();
            repeat.Begin(1, 0d);
            Assert.IsFalse(repeat.ShouldRepeat(0, 0.6d));
            Assert.IsFalse(repeat.ShouldRepeat(1, 0.7d));
            Assert.IsTrue(repeat.Begin(1, 0.7d));
            Assert.IsFalse(repeat.ShouldRepeat(1, 0.9d));
        }

        [Test]
        public void Reversing_direction_uses_the_initial_delay_again()
        {
            var repeat = new SliderKeyRepeat();
            repeat.Begin(1, 0d);
            Assert.IsTrue(repeat.ShouldRepeat(1, 1d));
            Assert.IsTrue(repeat.Begin(-1, 1.1d));
            Assert.IsFalse(repeat.ShouldRepeat(-1, 1.5d));
            Assert.IsTrue(repeat.ShouldRepeat(-1, 1.61d));
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void A_long_hold_repeats_faster_in_either_direction(int direction)
        {
            var repeat = new SliderKeyRepeat();
            repeat.Begin(direction, 0d);
            Assert.IsTrue(repeat.ShouldRepeat(direction, 0.51d));
            Assert.IsFalse(repeat.ShouldRepeat(direction, 0.57d));
            Assert.IsTrue(repeat.ShouldRepeat(direction, 2.1d));
            Assert.IsFalse(repeat.ShouldRepeat(direction, 2.11d), "the repeat rate is capped");
            Assert.IsTrue(repeat.ShouldRepeat(direction, 2.14d), "a long hold takes the next step sooner");
        }
    }
}
