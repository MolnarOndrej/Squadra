namespace Squadra.HomeBase
{
    /// <summary>The room something takes on the screen, in units of the panel, whose Y runs down.</summary>
    public readonly struct TitleBox
    {
        public readonly float Left;
        public readonly float Top;
        public readonly float Right;
        public readonly float Bottom;

        public TitleBox(float left, float top, float right, float bottom)
        {
            Left = left;
            Top = top;
            Right = right;
            Bottom = bottom;
        }
    }
}
