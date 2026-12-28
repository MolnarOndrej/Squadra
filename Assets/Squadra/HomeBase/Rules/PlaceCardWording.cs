namespace Squadra.HomeBase
{
    /// <summary>
    /// What the card about a place says in each state, beyond what its title says. A building site's locked button tells
    /// when the place opens, in the mission map's words, so that nobody looks for a way to build it.
    /// </summary>
    public static class PlaceCardWording
    {
        /// <summary>The line over the place's name: what it is for, and that it isn't ready while it is a building site.</summary>
        public static string Purpose(string purpose, PlaceState state)
        {
            return state == PlaceState.UnderConstruction ? purpose + " · under construction" : purpose;
        }

        /// <summary>The caption of the button that enters the place.</summary>
        public static string Button(PlaceState state)
        {
            return state == PlaceState.UnderConstruction ? "Coming soon" : "Enter";
        }

        /// <summary>The line beside the button; empty when the rest of the card has said it.</summary>
        public static string Line(PlaceState state, PlaceReport report)
        {
            return state == PlaceState.UnderConstruction ? string.Empty : PlaceRules.LineFor(state, report);
        }
    }
}
