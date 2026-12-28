namespace Squadra.HomeBase
{
    /// <summary>What a builder drone is doing.</summary>
    public enum BuilderTask
    {
        /// <summary>Nothing for it to do right now; it waits where it is.</summary>
        Wait,
        /// <summary>It flies to the pile and takes a plate.</summary>
        Fetch,
        /// <summary>It brings the plate to its point and welds it on.</summary>
        Place,
        /// <summary>It welds a seam of a plate that is on already.</summary>
        Weld,
    }
}
