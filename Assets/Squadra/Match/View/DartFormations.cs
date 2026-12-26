using Squadra.Visuals;
using UnityEngine;
using Point = System.Numerics.Vector2;

namespace Squadra
{
    /// <summary>
    /// Where the Darts of a fleet belong around a world: how many are drawn for it, each one's place on
    /// its orbit and in a battle formation, and which way it faces there. Places are an angle and a
    /// distance from the world, spaced as the shared <see cref="FleetStyle"/> says, and lie in the plane of
    /// the world's <see cref="WorldOrbit"/>, which says where they are seen. Pure geometry; it keeps nothing
    /// and draws nothing.
    /// </summary>
    static class DartFormations
    {
        const float Circle = 2f * Mathf.PI;
        const float OrbitPitch = 0.32f;
        const float MaxArc = 2.66f;

        /// <summary>How many Darts are drawn for the fleet stationed at a world, or for either side of a battle there.</summary>
        public static int StationedDots(int darts, DartDisplay display)
        {
            return DotCount(darts, display.OneDotPerDartUpTo, display.MostStationedDots);
        }

        /// <summary>How many Darts are drawn for a fleet in transit.</summary>
        public static int TravellingDots(int darts, DartDisplay display)
        {
            return DotCount(darts, display.OneDotPerDartUpTo, display.MostTravellingDots);
        }

        // Darts cross in front of their world from right to left, as its surface and rings turn: clockwise in
        // the plane of the orbit, for a speed above zero.
        const float Way = -1f;

        /// <summary>The most lanes any fleet parks in.</summary>
        public const int MostLanes = 4;

        /// <summary>
        /// How many lanes a fleet parks in. The small formation fills three. A large one passes at two heights in
        /// each of two bands. Unequal populations keep the passes from synchronizing.
        /// </summary>
        public static int Lanes(int count) => count > 32 ? MostLanes : 3;

        /// <summary>One lane of a parked fleet, with its places turned as far as the orbits have come.</summary>
        public static OrbitLane Lane(WorldView world, int lane, int count, float time, float rotation, float orbitSpeed,
            FleetStyle style)
        {
            if (count > 32)
            {
                int inner = Mathf.RoundToInt(count * 0.44f);
                int ring = lane / 2;
                bool low = lane % 2 != 0;
                int total = ring == 0 ? inner : count - inner;
                int upper = total / 2 + 1;
                float share = low ? 0.5f : 1f;
                float band = Mathf.Max(world.OrbitRadius - 0.14f + ring * style.LaneSpacing, upper * OrbitPitch / Circle);
                return new OrbitLane(low ? total - upper : upper, band + (low ? -0.039f : 0.039f),
                    Way * orbitSpeed * share, Way * rotation * share, 0f, low);
            }

            float gap = style.LaneSpacing * (0.285f / 0.33f);
            float first = world.OrbitRadius - 0.15f;
            int columns = (count + 2 - lane) / 3;
            float radius = Mathf.Max(first, ((count + 2) / 3) * OrbitPitch / Circle) + lane * gap;
            float spread = columns > 0 ? 0.32f * Mathf.Max(0f, Circle / columns - OrbitPitch / radius) : 0f;
            return new OrbitLane(columns, radius, Way * (orbitSpeed - lane * 0.075f),
                Way * (rotation - time * lane * 0.075f), spread, false);
        }

        /// <summary>The lane the Darts of a fleet start out in, one after another, and the place in it.</summary>
        public static void StartingPlace(int index, int count, out int lane, out int place)
        {
            if (count <= 32)
            {
                lane = index % 3;
                place = index / 3;
                return;
            }

            int inner = Mathf.RoundToInt(count * 0.44f);
            int ring = index < inner ? 0 : 1;
            int total = ring == 0 ? inner : count - inner;
            int upper = total / 2 + 1;
            place = ring == 0 ? index : index - inner;
            bool low = place >= upper;
            if (low) place -= upper;
            lane = 2 * ring + (low ? 1 : 0);
        }

        /// <summary>
        /// The angle of a starting place before its lane has turned, and how far a Dart there keeps from its even
        /// spacing, along the lane and across it, from -1 to 1.
        /// </summary>
        public static float StartingAngle(in OrbitLane lane, int number, int place, int count, out float along, out float across)
        {
            along = Mathf.Sin(place * 2.4f + number * 3);
            across = Mathf.Sin(place * 1.7f + number);
            float step = Circle / lane.Count;
            if (count <= 32) return step * (place + number * 0.35f + 0.11f) + 0.29f;
            return (place + 0.4f * (number / 2)) * step + 0.21f - (lane.Low ? 0.074f / lane.Radius : 0f);
        }

        /// <summary>How far from the world a Dart flies in its lane.</summary>
        public static float LaneRadius(in OrbitLane lane, int number, int count, float angle, float across)
        {
            return lane.Radius + 0.012f * (count > 32 ? Mathf.Sin(3f * angle + number / 2) : across);
        }

        /// <summary>The way a Dart faces in the plane of its orbit, circling at a speed, or formed up for a battle.</summary>
        public static float Heading(float angle, bool stationed, float formed, float speed)
        {
            if (!stationed) return angle + Mathf.PI;
            return angle + (speed < 0f ? -1f : 1f) * (1f - formed) * (Mathf.PI * 0.5f);
        }

        static int Lower(int count) => count > 32 ? Mathf.RoundToInt(count * 0.47f) : 0;

        static int Rows(int upper, float first, FleetStyle style)
        {
            int rows = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(upper / 6f)));
            while (rows * (first + (rows - 1) * style.RowSpacing * 0.5f) * MaxArc < upper * style.FrontSpacing)
                rows++;
            return rows;
        }

        static float FirstRow(WorldView world, int defenders, FleetStyle style, out int rows)
        {
            float first = world.BodyRadius + (defenders > 32 ? 0.28f : 0.20f);
            rows = Rows(defenders - Lower(defenders), first, style);
            return Mathf.Max(first, world.OrbitRadius - (rows - 1) * style.RowSpacing);
        }

        /// <summary>How far from the world the foremost defenders gather.</summary>
        public static float FrontRadius(WorldView world, int defenders, FleetStyle style)
        {
            return FirstRow(world, defenders, style, out int rows) + (rows - 1) * style.RowSpacing;
        }

        // Both ranks measure from the same defending front. Longer arcs take more ships.
        public static void FormationPlace(WorldView world, int index, int count, int defenders, float axis,
            bool stationed, FleetStyle style, out float angle, out float radius, out bool low)
        {
            float step = style.RowSpacing;
            float first = FirstRow(world, defenders, style, out int rows);
            int lower = Lower(count);
            int upper = count - lower;
            if (!stationed)
            {
                first += (rows - 1) * step + style.FrontGap;
                rows = Rows(upper, first, style);
            }

            low = index >= upper;
            int column = low ? ((index - upper + 1) * upper - 1) / lower : index;
            int left = upper;
            for (int row = 0; ; row++)
            {
                radius = first + step * row;
                int remaining = rows - row;
                int n = remaining == 1 ? left : Mathf.RoundToInt(left * radius /
                    (remaining * (radius + 0.5f * (remaining - 1) * step)));
                if (column < n)
                {
                    angle = axis + (column - (n - 1) * 0.5f) * style.FrontSpacing / radius;
                    if (low)
                    {
                        float offset = 0.088f + 0.022f * Mathf.Cos(column * 1.52f + row);
                        radius += stationed ? -offset : offset;
                        float slip = 0.089f + 0.021f * Mathf.Sin(column * 1.5f + row);
                        angle += (row % 2 == 0 ? slip : -slip) / radius;
                    }
                    return;
                }
                left -= n;
                column -= n;
            }
        }

        /// <summary>Room for the count below a Dart: clear of its whole orbit, or of its place in a formation.</summary>
        public static float Clearance(in WorldOrbit orbit, Vector2 place, float laid, bool orbiting)
        {
            if (orbiting) return orbit.LowestReach(place.magnitude, laid) + 0.48f;
            return Mathf.Abs(place.x) < 0.95f ? -place.y + 0.48f : 0f;
        }

        /// <summary>Where a place is seen, as an offset from its world, <paramref name="laid"/> into its orbit.</summary>
        public static Vector2 Seen(in WorldOrbit orbit, Vector2 place, float laid)
        {
            Point seen = orbit.Seen(new Point(place.x, place.y), laid);
            return new Vector2(seen.X, seen.Y);
        }

        /// <summary>True for a Dart beyond its world, which hides it wherever the two overlap.</summary>
        public static bool Behind(in WorldOrbit orbit, Vector2 place, float laid)
        {
            return orbit.Behind(new Point(place.x, place.y), laid);
        }

        /// <summary>The place seen at an offset from the world, the other way round.</summary>
        public static Vector2 PlaceAt(in WorldOrbit orbit, Vector2 seen, float laid)
        {
            Point place = orbit.PlaceAt(new Point(seen.x, seen.y), laid);
            return new Vector2(place.X, place.Y);
        }

        public static Quaternion Pose(in WorldOrbit orbit, float heading, float laid)
        {
            System.Numerics.Quaternion pose = orbit.Pose(heading, laid);
            return new Quaternion(pose.X, pose.Y, pose.Z, pose.W);
        }

        public static Vector2 Polar(float angle, float radius)
        {
            return new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);
        }

        // One per Dart at first, then growing slowly, and never more than the limit, even when that is
        // below the one-per-Dart threshold.
        static int DotCount(int darts, int oneEach, int most)
        {
            if (darts <= 0) return 0;
            int dots = darts <= oneEach
                ? darts
                : oneEach + Mathf.RoundToInt(Mathf.Sqrt(darts - oneEach) * 2.5f);
            return Mathf.Min(most, dots);
        }
    }
}
