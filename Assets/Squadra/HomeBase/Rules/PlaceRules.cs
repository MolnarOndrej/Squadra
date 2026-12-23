namespace Squadra.HomeBase
{
    /// <summary>What state a place of the base is in, whether it can be entered and the short line that says so.</summary>
    public static class PlaceRules
    {
        /// <param name="built">False while the place is a building site.</param>
        public static PlaceState StateOf(bool built, PlaceReport report)
        {
            if (!built) return PlaceState.UnderConstruction;
            if (report.WaitSeconds > 0) return PlaceState.Closed;
            return string.IsNullOrEmpty(report.News) ? PlaceState.Open : PlaceState.New;
        }

        public static bool CanEnter(PlaceState state)
        {
            return state == PlaceState.Open || state == PlaceState.New;
        }

        /// <summary>The line under a place's name; empty when there is nothing to say.</summary>
        public static string LineFor(PlaceState state, PlaceReport report)
        {
            switch (state)
            {
                case PlaceState.UnderConstruction: return "Under construction";
                case PlaceState.Closed: return "Next Dart in " + Wait(report.WaitSeconds);
                case PlaceState.New: return report.News;
                default: return report.Standing ?? string.Empty;
            }
        }

        // Minutes and seconds, the minutes not wrapped into hours: "4:12".
        static string Wait(int seconds)
        {
            return seconds / 60 + ":" + (seconds % 60).ToString("00");
        }
    }
}
