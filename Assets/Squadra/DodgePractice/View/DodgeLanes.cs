using Squadra.DodgePractice;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// Where Dodge Practice's lanes run and which lines a threat's shots fly along, in the stage's own frame: the
    /// Dart's neutral middle at the origin, its nose along +Z and its top along +Y. The lanes come straight in, from
    /// the left along -X, from the right along +X, from ahead along +Z and from below along -Y. The rules' five spots
    /// stand where the manoeuvres take the Dart: the middle, lifted, lowered, slid left and slid right.
    /// </summary>
    public sealed class DodgeLanes
    {
        const float SameLine = 0.001f;
        static readonly DodgeSpot[] SpotOrder = { DodgeSpot.Center, DodgeSpot.Up, DodgeSpot.Down, DodgeSpot.Left, DodgeSpot.Right };

        readonly DodgeTuning tuning;

        /// <summary>The lanes of a run with <paramref name="rules"/>, which say how far the moves take the Dart.</summary>
        public DodgeLanes(DodgeTuning rules)
        {
            tuning = rules;
        }

        /// <summary>From the Dart toward where the lane comes from.</summary>
        public static Vector3 Direction(DodgeLane lane)
        {
            switch (lane)
            {
                case DodgeLane.Left: return Vector3.left;
                case DodgeLane.Right: return Vector3.right;
                case DodgeLane.Front: return Vector3.forward;
                default: return Vector3.down;
            }
        }

        /// <summary>Which way a lane's hint stands off its lane.</summary>
        public static Vector3 Outward(DodgeLane lane)
        {
            return lane == DodgeLane.Left || lane == DodgeLane.Right ? Vector3.up : Vector3.right;
        }

        /// <summary>Turned to fly down the lane, toward the Dart.</summary>
        public static Quaternion Facing(DodgeLane lane)
        {
            Vector3 along = -Direction(lane);
            return Quaternion.LookRotation(along, lane == DodgeLane.Below ? Vector3.forward : Vector3.up);
        }

        /// <summary>
        /// A point's place across a lane that runs along <paramref name="direction"/>: where on the lane's
        /// cross-section the line through it runs.
        /// </summary>
        public static Vector3 Across(Vector3 direction, Vector3 point)
        {
            return point - direction * Vector3.Dot(point, direction);
        }

        /// <summary>
        /// The lines across its lane that <paramref name="incoming"/>'s bolts fly along, written into
        /// <paramref name="lines"/> as offsets from the lane's line: one through each spot it covers, spots on the
        /// same line sharing one bolt. Returns how many there are.
        /// </summary>
        public int LinesOf(Incoming incoming, Vector3[] lines)
        {
            Vector3 direction = Direction(incoming.Lane);
            int count = 0;
            foreach (DodgeSpot spot in SpotOrder)
            {
                if (!incoming.Covers(spot)) continue;

                Vector3 line = Across(direction, SpotPoint(spot));
                bool known = false;
                for (int i = 0; i < count && !known; i++)
                    known = (lines[i] - line).sqrMagnitude < SameLine;
                if (!known && count < lines.Length) lines[count++] = line;
            }

            return count;
        }

        Vector3 SpotPoint(DodgeSpot spot)
        {
            switch (spot)
            {
                case DodgeSpot.Up: return new Vector3(0f, (float)tuning.LiftTravel, 0f);
                case DodgeSpot.Down: return new Vector3(0f, (float)-tuning.LiftTravel, 0f);
                case DodgeSpot.Left: return new Vector3((float)-tuning.SlideTravel, 0f, 0f);
                case DodgeSpot.Right: return new Vector3((float)tuning.SlideTravel, 0f, 0f);
                default: return Vector3.zero;
            }
        }
    }
}
