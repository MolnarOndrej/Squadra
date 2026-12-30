namespace Squadra.Warp
{
    /// <summary>What one Dart's warp looks like at one moment. Everything but the time runs from 0 to 1.</summary>
    public readonly struct WarpMoment
    {
        internal WarpMoment(WarpWay way, double since, float gather, float hush, float flame, float light, bool hull, bool shown)
        {
            Way = way;
            Since = since;
            Gather = gather;
            Hush = hush;
            Flame = flame;
            Light = light;
            Hull = hull;
            Shown = shown;
        }

        public WarpWay Way { get; }

        /// <summary>Seconds since the jump, negative before it.</summary>
        public double Since { get; }

        /// <summary>How far space is bent toward the point the Dart pierces.</summary>
        public float Gather { get; }

        /// <summary>How tight everything is drawn, in the blink before the jump.</summary>
        public float Hush { get; }

        /// <summary>How hard the engine burns.</summary>
        public float Flame { get; }

        /// <summary>How far the hull has turned to light.</summary>
        public float Light { get; }

        /// <summary>Whether the real hull is there. While it is drawn out, only its light is.</summary>
        public bool Hull { get; }

        /// <summary>Whether there is anything of the warp to see.</summary>
        public bool Shown { get; }
    }
}
