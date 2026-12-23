using System.Collections.Generic;
using Squadra.HomeBase;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The places of the base of operations (<c>HomeBase/Places.asset</c>). The scene, the titles, the card, the
    /// keyboard and the camera all work from this list, so a place is added, moved or changed here and nowhere else.
    /// The first is the one highlighted when the player arrives.
    /// </summary>
    public sealed class HomePlaces : ScriptableObject
    {
        [SerializeField] List<HomePlace> places = new List<HomePlace>();

        public IReadOnlyList<HomePlace> Places => places;

        /// <summary>What is wrong with the list, a sentence for each problem.</summary>
        public IReadOnlyList<string> Problems()
        {
            var listings = new List<PlaceListing>(places.Count);
            foreach (HomePlace place in places)
                listings.Add(new PlaceListing(place.Id, place.Built, place.LeadsSomewhere));
            return PlaceList.ProblemsOf(listings);
        }
    }
}
