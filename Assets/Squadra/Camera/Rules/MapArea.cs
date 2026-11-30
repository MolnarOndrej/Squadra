namespace Squadra.Viewpoint
{
    /// <summary>An upright rectangle on the map, in map units, such as the worlds' area or the view shown.</summary>
    public readonly struct MapArea
    {
        public MapArea(double xMin, double yMin, double width, double height)
        {
            XMin = xMin;
            YMin = yMin;
            Width = width;
            Height = height;
        }

        public double XMin { get; }
        public double YMin { get; }
        public double Width { get; }
        public double Height { get; }

        public double XMax => XMin + Width;
        public double YMax => YMin + Height;
        public MapPoint Center => new MapPoint(XMin + Width / 2.0, YMin + Height / 2.0);

        /// <summary>The area of the given size centred on <paramref name="center"/>.</summary>
        public static MapArea Around(MapPoint center, double width, double height)
        {
            return new MapArea(center.X - width / 2.0, center.Y - height / 2.0, width, height);
        }

        /// <summary>How far <paramref name="point"/> is from the area: 0 inside it or on its edge.</summary>
        public double DistanceTo(MapPoint point)
        {
            // Along each axis, how far the point lies beyond the nearer edge: 0 between the two edges.
            double x = System.Math.Max(0, System.Math.Max(XMin - point.X, point.X - XMax));
            double y = System.Math.Max(0, System.Math.Max(YMin - point.Y, point.Y - YMax));
            return System.Math.Sqrt(x * x + y * y);
        }

        public override string ToString() => "(x " + XMin + ", y " + YMin + ", " + Width + " x " + Height + ")";
    }
}
