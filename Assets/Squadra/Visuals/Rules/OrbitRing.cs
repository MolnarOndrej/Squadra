using System;

namespace Squadra.Visuals
{
    /// <summary>
    /// Shares one lane of an orbit out evenly. The Darts already in it keep their order around the world, and the
    /// lane is turned to where they have the least way to go, so one more Dart moves its neighbours by half a place
    /// and the far side hardly at all. New places open in the widest gaps. Angles are in radians in a frame that
    /// turns with the lane. Reused between lanes; it allocates only when it is made.
    /// </summary>
    public sealed class OrbitRing
    {
        /// <summary>The Dart of a place that has just been opened.</summary>
        public const int Nobody = -1;

        const float Circle = 2f * MathF.PI;

        // By how much a Dart is to fall back to its place at the most, in radians or places. It would all but stand still for
        // that, so the others rather go on further.
        const float FallsBack = 0.3f;
        const float PlacesBack = 0.75f;

        readonly int[] darts;
        readonly float[] angles;
        readonly float[] homes;

        public OrbitRing(int most)
        {
            darts = new int[most];
            angles = new float[most];
            homes = new float[most];
        }

        public int Count { get; private set; }

        public void Clear() => Count = 0;

        /// <summary>Takes in a Dart that is in this lane at an angle.</summary>
        public void Keep(int dart, float angle) => Insert(dart, angle);

        /// <summary>Opens a place in the middle of the widest gap, rather in one around the given angle.</summary>
        public void Open(float rather)
        {
            if (Count == 0)
            {
                Insert(Nobody, rather);
                return;
            }

            float best = float.NegativeInfinity;
            float middle = 0f;
            for (int i = 0; i < Count; i++)
            {
                float next = i + 1 < Count ? angles[i + 1] : angles[0] + Circle;
                float width = next - angles[i];
                float centre = angles[i] + 0.5f * width;
                float score = MathF.Cos(centre - rather) > 0.5f ? 1.5f * width : width;
                if (score <= best) continue;
                best = score;
                middle = centre;
            }
            Insert(Nobody, middle);
        }

        /// <summary>Gives every place its home, evenly spaced.</summary>
        /// <param name="way">The way they circle: 1 counter-clockwise, -1 clockwise, 0 if they don't.</param>
        public void Space(float way = 0f)
        {
            if (Count == 0) return;
            float step = Circle / Count;
            float sum = 0f;
            int kept = 0;
            for (int i = 0; i < Count; i++)
            {
                if (darts[i] == Nobody) continue;
                sum += angles[i] - i * step;
                kept++;
            }
            float first = kept > 0 ? sum / kept : angles[0];
            float back = 0f;
            for (int i = 0; i < Count; i++)
                if (darts[i] != Nobody) back = MathF.Max(back, way * (angles[i] - first - i * step));
            first += way * MathF.Max(0f, back - MathF.Max(FallsBack, PlacesBack * step));
            for (int i = 0; i < Count; i++) homes[i] = first + i * step;
        }

        public int Dart(int place) => darts[place];

        /// <summary>Gives an opened place to a Dart.</summary>
        public void Give(int place, int dart) => darts[place] = dart;

        /// <summary>Where the Dart was, or the middle of the gap a place was opened in.</summary>
        public float Angle(int place) => angles[place];

        public float Home(int place) => homes[place];

        void Insert(int dart, float angle)
        {
            angle -= Circle * MathF.Floor(angle / Circle);
            int i = Count++;
            for (; i > 0 && angles[i - 1] > angle; i--)
            {
                angles[i] = angles[i - 1];
                darts[i] = darts[i - 1];
            }
            angles[i] = angle;
            darts[i] = dart;
        }
    }
}
