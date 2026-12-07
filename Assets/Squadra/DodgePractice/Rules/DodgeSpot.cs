namespace Squadra.DodgePractice
{
    /// <summary>
    /// Where the Dart can be when something reaches it: in the middle, or moved up, down, left or right by a
    /// manoeuvre. Every threat covers some of these spots, seen from behind the Dart.
    /// </summary>
    public enum DodgeSpot
    {
        Center,
        Up,
        Down,
        Left,
        Right,
    }
}
