using System.Numerics;

namespace Squadra.HomeBase
{
    /// <summary>
    /// The four edges of an armor plate that a builder drone welds, one each time: where its torch is, and where the drone
    /// itself hovers as it follows. Both are seen from the plate's middle, X across it and Y up along it.
    /// </summary>
    public static class PlateSeam
    {
        public const int Edges = 4;

        // Half the plate's size: Art/HomeBase/places.py.
        const float HalfWidth = 0.17f;
        const float HalfHeight = 0.11f;

        // It stays a little below its torch, so the arc is in sight.
        const float Below = 0.03f;
        const float Across = 0.7f;

        /// <param name="seam">Counts on from one seam to the next: the top first, then the sides and the bottom.</param>
        /// <param name="along">How far along the edge, from 0 to 1.</param>
        public static Vector2 Torch(int seam, float along)
        {
            float across = 2f * along - 1f;
            switch (seam % Edges)
            {
                case 0: return new Vector2(across * HalfWidth, HalfHeight);
                case 1: return new Vector2(HalfWidth, -across * HalfHeight);
                case 2: return new Vector2(-HalfWidth, across * HalfHeight);
                default: return new Vector2(-across * HalfWidth, -HalfHeight);
            }
        }

        /// <summary>How far the drone has moved from where it held the plate, once it follows its torch.</summary>
        public static Vector2 Follow(int seam, float along)
        {
            Vector2 torch = Torch(seam, along);
            return new Vector2(torch.X * Across, torch.Y - HalfHeight - Below);
        }
    }
}
