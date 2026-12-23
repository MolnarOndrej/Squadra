namespace Squadra
{
    /// <summary>
    /// Dodge Practice can pose its traffic at a bank up to the largest angle the look allows.
    /// </summary>
    public interface IBankControl
    {
        /// <summary>The largest bank the look allows to either side, in degrees.</summary>
        float LargestBank { get; }

        /// <summary>
        /// The bank the model shows, or eases toward, in degrees: negative to the left, positive to the
        /// right, held to the largest bank either way.
        /// </summary>
        float Bank { get; set; }
    }
}
