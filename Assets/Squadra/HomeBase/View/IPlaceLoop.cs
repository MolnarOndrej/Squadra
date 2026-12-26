namespace Squadra
{
    /// <summary>
    /// Something about a place that comes to life while the place is highlighted, such as Command's galaxy. A place's
    /// model carries its loops as components, and the place's site tells them how far the highlight has come up.
    /// </summary>
    public interface IPlaceLoop
    {
        /// <param name="level">0 at rest, 1 fully highlighted.</param>
        void SetHighlight(float level);
    }
}
