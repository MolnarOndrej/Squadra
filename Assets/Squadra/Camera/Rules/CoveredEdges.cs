using System;

namespace Squadra.Viewpoint
{
    /// <summary>
    /// The parts of the screen a scene's UI covers along each edge, as shares of the screen's height (top
    /// and bottom) or width (left and right): the battlefield is fitted into the rest. A mission's HUD
    /// covers bands at the top and bottom; the Sandbox's panel also covers a share on the right.
    /// </summary>
    public readonly struct CoveredEdges
    {
        /// <summary>Nothing covered: the whole screen shows the battlefield.</summary>
        public static readonly CoveredEdges None = new CoveredEdges(0, 0, 0, 0);

        public CoveredEdges(double top, double bottom, double left, double right)
        {
            if (top < 0 || bottom < 0 || left < 0 || right < 0)
                throw new ArgumentOutOfRangeException(nameof(top), "A covered share cannot be negative.");
            if (top + bottom >= 1 || left + right >= 1)
                throw new ArgumentOutOfRangeException(nameof(top), "The UI must leave part of the screen uncovered.");

            Top = top;
            Bottom = bottom;
            Left = left;
            Right = right;
        }

        public double Top { get; }
        public double Bottom { get; }
        public double Left { get; }
        public double Right { get; }

        /// <summary>The same edges with <paramref name="share"/> of the width covered on the right.</summary>
        public CoveredEdges WithRight(double share) => new CoveredEdges(Top, Bottom, Left, share);
    }
}
