using NUnit.Framework;
using Squadra.HomeBase;

namespace Squadra.Tests
{
    public class WeldRunTests
    {
        [Test]
        public void The_plate_is_tacked_before_the_torch_moves()
        {
            Assert.AreEqual(0f, WeldRun.Arc(0.3f, out float along));
            Assert.AreEqual(0f, along);
            Assert.AreEqual(1f, WeldRun.Arc(WeldRun.Held - 0.1f, out along), 1e-4f);
            Assert.AreEqual(0f, along);
        }

        [Test]
        public void The_torch_goes_the_whole_seam_and_only_while_it_burns()
        {
            float before = 0f;
            for (float t = 0f; t < WeldRun.Seconds; t += 0.01f)
            {
                float arc = WeldRun.Arc(t, out float along);
                Assert.GreaterOrEqual(along, before);
                Assert.GreaterOrEqual(arc, 0f);
                Assert.LessOrEqual(arc, 1f);
                if (along > before + 1e-5f) Assert.Greater(arc, 0f);
                before = along;
            }

            Assert.AreEqual(1f, before, 1e-3f);
        }

        [Test]
        public void The_arc_is_out_as_the_drone_leaves()
        {
            Assert.AreEqual(0f, WeldRun.Arc(WeldRun.Seconds, out _));
        }
    }
}
