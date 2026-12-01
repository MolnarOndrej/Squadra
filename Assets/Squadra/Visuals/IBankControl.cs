namespace Squadra
{
    /// <summary>
    /// A model that rolls around its length into a turn, such as a Dart, at any angle up to its look's
    /// largest. <see cref="Visuals.DartMotion"/> gives the bank from the model's motion, as a share of the
    /// largest.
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
