namespace Squadra.HomeBase
{
    /// <summary>A place as the check of the list sees it (<see cref="PlaceList"/>).</summary>
    public readonly struct PlaceListing
    {
        /// <summary>Stable id. Once shipped it is never changed or reused.</summary>
        public readonly string Id;

        /// <summary>False while the place is a building site.</summary>
        public readonly bool Built;

        /// <summary>True when entering the place opens something.</summary>
        public readonly bool LeadsSomewhere;

        public PlaceListing(string id, bool built, bool leadsSomewhere)
        {
            Id = id;
            Built = built;
            LeadsSomewhere = leadsSomewhere;
        }
    }
}
