namespace Squadra
{
    /// <summary>
    /// A model whose effects move on their own, such as a Dart's engine easing, flickering and puffing and its body
    /// easing into a bank: on real time, unless its owner takes their clock, as a drill that pauses, slows and stops
    /// for a moment does, so the model pauses, slows and stops with it.
    /// </summary>
    public interface IClockControl
    {
        /// <summary>From now on the model's effects move only by what <see cref="Advance"/> gives them.</summary>
        void TakeClock();

        /// <summary>Moves the model's effects on by <paramref name="deltaTime"/> seconds of the owner's clock.</summary>
        void Advance(float deltaTime);
    }
}
