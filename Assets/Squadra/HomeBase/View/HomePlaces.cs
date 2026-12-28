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
        public IReadOnlyList<string> Problems() => PlaceList.ProblemsOf(Listings());

        /// <summary>True when a place stands on the dock, so that its platform is no longer free for the traffic.</summary>
        /// <param name="dock">As in <see cref="HomePlace.Dock"/>.</param>
        public bool Takes(string dock) => PlaceList.IsTaken(Listings(), dock);

        List<PlaceListing> Listings()
        {
            var listings = new List<PlaceListing>(places.Count);
            foreach (HomePlace place in places)
                listings.Add(new PlaceListing(place.Id, place.Dock, place.Built, place.LeadsSomewhere));
            return listings;
        }
    }
}
