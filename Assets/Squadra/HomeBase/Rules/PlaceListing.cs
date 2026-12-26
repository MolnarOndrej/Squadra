namespace Squadra.HomeBase
{
    /// <summary>A place as the check of the list sees it (<see cref="PlaceList"/>).</summary>
    public readonly struct PlaceListing
    {
        /// <summary>Stable id. Once shipped it is never changed or reused.</summary>
        public readonly string Id;

        /// <summary>The dock of the wheel it stands on.</summary>
        public readonly string Dock;

        /// <summary>False while the place is a building site.</summary>
        public readonly bool Built;

        /// <summary>True when entering the place opens something that is there to be opened.</summary>
        public readonly bool LeadsSomewhere;

        public PlaceListing(string id, string dock, bool built, bool leadsSomewhere)
        {
            Id = id;
            Dock = dock;
            Built = built;
            LeadsSomewhere = leadsSomewhere;
        }
    }
}
