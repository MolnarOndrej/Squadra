namespace Squadra.Viewpoint
{
    /// <summary>A point on the map, in map units, or a step between two such points.</summary>
    public readonly struct MapPoint
    {
        public MapPoint(double x, double y)
        {
            X = x;
            Y = y;
        }

        public double X { get; }
        public double Y { get; }

        public static MapPoint operator +(MapPoint a, MapPoint b) => new MapPoint(a.X + b.X, a.Y + b.Y);
        public static MapPoint operator -(MapPoint a, MapPoint b) => new MapPoint(a.X - b.X, a.Y - b.Y);
        public static MapPoint operator *(MapPoint a, double factor) => new MapPoint(a.X * factor, a.Y * factor);

        public override string ToString() => "(" + X + ", " + Y + ")";
    }
}
