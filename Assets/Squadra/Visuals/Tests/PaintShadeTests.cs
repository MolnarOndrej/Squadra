using System;
using NUnit.Framework;
using Squadra.Visuals;

namespace Squadra.Tests
{
    /// <summary>
    /// Exercises the shade a Dart's hull is painted in for a color its look has no shade chosen for: a deeper
    /// shade of a saturated color, of the same hue, and grays left as they are.
    /// </summary>
    public class PaintShadeTests
    {
        const double Tolerance = 1e-9;

        // The palette's colors (Palette.cs): blue, red, green, yellow, purple and orange.
        [TestCase(0x3FA9FF)]
        [TestCase(0xFF4D5E)]
        [TestCase(0x4FD675)]
        [TestCase(0xF2E24A)]
        [TestCase(0xB47CFF)]
        [TestCase(0xFF9340)]
        public void A_palette_color_comes_out_more_saturated_and_darker(int rgb)
        {
            (double r, double g, double b) = Hex(rgb);
            (double red, double green, double blue) = PaintShade.Deepen(r, g, b);

            Assert.That(Saturation(red, green, blue), Is.GreaterThan(Saturation(r, g, b)));
            Assert.That(Value(red, green, blue), Is.LessThan(Value(r, g, b)));
        }

        // The palette's colors (Palette.cs): blue, red, green, yellow, purple and orange.
        [TestCase(0x3FA9FF)]
        [TestCase(0xFF4D5E)]
        [TestCase(0x4FD675)]
        [TestCase(0xF2E24A)]
        [TestCase(0xB47CFF)]
        [TestCase(0xFF9340)]
        public void A_palette_color_keeps_its_hue(int rgb)
        {
            (double r, double g, double b) = Hex(rgb);
            (double red, double green, double blue) = PaintShade.Deepen(r, g, b);

            Assert.AreEqual(Hue(r, g, b), Hue(red, green, blue), 1e-6);
        }

        [Test]
        public void The_palette_blue_comes_out_as_deep_as_the_concepts_royal_blue()
        {
            // The concept's paint, 0x185EE4: saturation 0.89, value 0.89.
            (double r, double g, double b) = Hex(0x3FA9FF);
            (double red, double green, double blue) = PaintShade.Deepen(r, g, b);

            Assert.AreEqual(0.89, Saturation(red, green, blue), 0.01);
            Assert.AreEqual(0.89, Value(red, green, blue), 0.01);
        }

        [TestCase(0x9AA3B5)] // the palette's neutral
        [TestCase(0x808080)]
        [TestCase(0x000000)]
        [TestCase(0xFFFFFF)]
        public void A_gray_stays_as_it_is(int rgb)
        {
            (double r, double g, double b) = Hex(rgb);
            (double red, double green, double blue) = PaintShade.Deepen(r, g, b);

            Assert.AreEqual(r, red, Tolerance);
            Assert.AreEqual(g, green, Tolerance);
            Assert.AreEqual(b, blue, Tolerance);
        }

        [Test]
        public void A_grayish_tint_deepens_only_a_little()
        {
            // Saturation 0.2, just past a gray: a little deeper, far from a strong color.
            (double red, double green, double blue) = PaintShade.Deepen(0.8, 0.8, 1.0);

            Assert.That(Saturation(red, green, blue), Is.GreaterThan(0.2).And.LessThan(0.23));
            Assert.That(Value(red, green, blue), Is.GreaterThan(0.99));
        }

        [Test]
        public void The_more_saturated_a_color_the_deeper_it_goes()
        {
            (double r1, double g1, double b1) = PaintShade.Deepen(0.7, 0.7, 1.0);
            (double r2, double g2, double b2) = PaintShade.Deepen(0.4, 0.4, 1.0);

            Assert.That(1.0 - Value(r1, g1, b1), Is.LessThan(1.0 - Value(r2, g2, b2)));
        }

        [Test]
        public void A_full_color_stays_full_and_loses_value()
        {
            (double red, double green, double blue) = PaintShade.Deepen(1.0, 0.0, 0.0);

            Assert.AreEqual(1.0 - PaintShade.ValueLoss, red, Tolerance);
            Assert.AreEqual(0.0, green, Tolerance);
            Assert.AreEqual(0.0, blue, Tolerance);
        }

        [Test]
        public void Channels_outside_the_range_are_taken_at_the_nearest_end()
        {
            Assert.AreEqual(PaintShade.Deepen(1.0, 0.0, 0.0), PaintShade.Deepen(1.5, -0.2, 0.0));
        }

        [Test]
        public void A_channel_that_is_no_number_is_refused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => PaintShade.Deepen(0.5, double.NaN, 0.5));
        }

        static (double, double, double) Hex(int rgb)
        {
            return (((rgb >> 16) & 0xFF) / 255.0, ((rgb >> 8) & 0xFF) / 255.0, (rgb & 0xFF) / 255.0);
        }

        static double Value(double r, double g, double b)
        {
            return Math.Max(r, Math.Max(g, b));
        }

        static double Saturation(double r, double g, double b)
        {
            double value = Value(r, g, b);
            return value <= 0.0 ? 0.0 : (value - Math.Min(r, Math.Min(g, b))) / value;
        }

        // In degrees, from 0 to 360.
        static double Hue(double r, double g, double b)
        {
            double value = Value(r, g, b);
            double spread = value - Math.Min(r, Math.Min(g, b));
            double hue = value == r ? (g - b) / spread : value == g ? 2.0 + (b - r) / spread : 4.0 + (r - g) / spread;
            hue *= 60.0;
            return hue < 0.0 ? hue + 360.0 : hue;
        }
    }
}
