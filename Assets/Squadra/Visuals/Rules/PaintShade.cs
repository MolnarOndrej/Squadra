using System;

namespace Squadra.Visuals
{
    /// <summary>
    /// The shade a Dart's hull is painted in for an owner's color that its look has no shade chosen for, such as
    /// one picked freely. The palette's colors are bright, made to glow as dots and rings on the battlefield; on
    /// a lit hull the same colors read pale, so the paint is a deeper shade of the same hue: more saturated and a
    /// little darker. A gray stays as it is, and a color fades from one to the other as its saturation grows, so
    /// a grayish tint never turns into a strong color.
    ///
    /// Colors are red, green and blue from 0 to 1, as the palette and the color pickers give them (sRGB); a
    /// channel outside that range is taken at the nearest end.
    /// </summary>
    public static class PaintShade
    {
        /// <summary>The saturation at and below which a color is a gray and stays as it is.</summary>
        public const double GraySaturation = 0.15;

        /// <summary>The saturation from which a color is deepened in full.</summary>
        public const double FullSaturation = 0.5;

        /// <summary>
        /// How far a color's saturation moves toward full, at most: 0.55 takes the palette's blue (0x3FA9FF)
        /// from 0.75 to about the 0.89 of the concept's royal blue (0x185EE4).
        /// </summary>
        public const double SaturationGain = 0.55;

        /// <summary>
        /// How much darker a color's value becomes, at most: 0.11 takes the palette's blue from 1 to about
        /// the concept's 0.89.
        /// </summary>
        public const double ValueLoss = 0.11;

        /// <summary>
        /// The hull's paint for <paramref name="red"/>, <paramref name="green"/> and <paramref name="blue"/>,
        /// each from 0 to 1: the same hue, its saturation and value deepened by how saturated it already is.
        /// </summary>
        public static (double Red, double Green, double Blue) Deepen(double red, double green, double blue)
        {
            red = Channel(red, nameof(red));
            green = Channel(green, nameof(green));
            blue = Channel(blue, nameof(blue));

            double value = Math.Max(red, Math.Max(green, blue));
            double lowest = Math.Min(red, Math.Min(green, blue));
            if (value <= 0.0) return (red, green, blue);

            double saturation = (value - lowest) / value;
            double depth = SmoothStep(GraySaturation, FullSaturation, saturation);
            if (depth <= 0.0) return (red, green, blue);

            double newSaturation = saturation + (1.0 - saturation) * SaturationGain * depth;
            double newValue = value * (1.0 - ValueLoss * depth);
            double newLowest = newValue * (1.0 - newSaturation);

            // Each channel keeps its place between the lowest and the highest, which keeps the hue.
            double spread = value - lowest;
            return (Remap(red), Remap(green), Remap(blue));

            double Remap(double channel)
            {
                return newLowest + (channel - lowest) / spread * (newValue - newLowest);
            }
        }

        static double Channel(double value, string name)
        {
            if (double.IsNaN(value)) throw new ArgumentOutOfRangeException(name, value, "A color channel is a number.");
            return value < 0.0 ? 0.0 : value > 1.0 ? 1.0 : value;
        }

        static double SmoothStep(double from, double to, double value)
        {
            double t = (value - from) / (to - from);
            t = t < 0.0 ? 0.0 : t > 1.0 ? 1.0 : t;
            return t * t * (3.0 - 2.0 * t);
        }
    }
}
