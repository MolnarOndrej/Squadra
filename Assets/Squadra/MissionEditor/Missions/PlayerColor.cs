namespace Squadra.Missions
{
    /// <summary>
    /// The colors a mission player can be drawn in. A color does not say who the player is: a blue player
    /// is not the human or any particular AI, and the game tells its players apart by their IDs. Neutral is
    /// not a color; a node without an owner has no player at all.
    /// </summary>
    public enum PlayerColor
    {
        Blue,
        Red,
        Green,
        Yellow,
        Purple,
        Orange,
    }
}
