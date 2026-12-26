using System;
using System.Collections.Generic;

namespace Squadra.HomeBase
{
    /// <summary>What a list of places must keep to, however many it has.</summary>
    public static class PlaceList
    {
        /// <summary>What is wrong with the list, a sentence for each problem; empty when nothing is.</summary>
        public static IReadOnlyList<string> ProblemsOf(IReadOnlyList<PlaceListing> places)
        {
            var problems = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var docks = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < places.Count; i++)
            {
                PlaceListing place = places[i];
                if (!string.IsNullOrEmpty(place.Dock) && !docks.Add(place.Dock))
                    problems.Add("More than one place stands on the dock \"" + place.Dock + "\".");
                if (string.IsNullOrWhiteSpace(place.Id))
                {
                    problems.Add("Place " + (i + 1) + " has no id.");
                    continue;
                }

                if (!seen.Add(place.Id)) problems.Add("The id \"" + place.Id + "\" is used more than once.");
                if (place.Built && !place.LeadsSomewhere)
                    problems.Add("\"" + place.Id + "\" is built but leads nowhere, or to a scene that is not there.");
            }

            return problems;
        }

        /// <summary>
        /// True when a place stands on the dock, built or not. The traffic that uses a platform while it is free gives way then.
        /// </summary>
        public static bool IsTaken(IReadOnlyList<PlaceListing> places, string dock)
        {
            if (string.IsNullOrEmpty(dock)) return false;

            for (int i = 0; i < places.Count; i++)
                if (string.Equals(places[i].Dock, dock, StringComparison.Ordinal)) return true;
            return false;
        }
    }
}
