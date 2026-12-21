using System;

namespace Squadra
{
    /// <summary>
    /// A number as the panel shows it, for a value read every frame: the text is made again only when the number
    /// changes, so showing one that stands still allocates nothing.
    /// </summary>
    public sealed class NumberText
    {
        readonly Func<double, string> format;
        double shown;
        string text;

        /// <summary>Shows numbers as <paramref name="format"/> writes them.</summary>
        public NumberText(Func<double, string> format)
        {
            this.format = format;
        }

        /// <summary>The text for <paramref name="value"/>.</summary>
        public string Of(double value)
        {
            if (text != null && value.Equals(shown)) return text;

            shown = value;
            text = format(value);
            return text;
        }
    }
}
