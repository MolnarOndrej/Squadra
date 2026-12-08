using System;
using System.Collections.Generic;

namespace Squadra.DodgePractice
{
    /// <summary>
    /// Which manoeuvre each key starts, which spot each manoeuvre takes the Dart to, and which spots each kind of
    /// threat covers from each lane.
    /// </summary>
    public static class DodgeControls
    {
        static readonly DodgeLane[] LaneOrder = { DodgeLane.Left, DodgeLane.Right, DodgeLane.Front, DodgeLane.Below };
        static readonly DodgeKey[] KeyOrder = (DodgeKey[])Enum.GetValues(typeof(DodgeKey));
        static readonly DodgeManoeuvre[] MoveOrder =
        {
            DodgeManoeuvre.Lift, DodgeManoeuvre.Lower, DodgeManoeuvre.RollLeft, DodgeManoeuvre.RollRight,
        };

        static readonly DodgeSpot[] RowGaps = { DodgeSpot.Up, DodgeSpot.Down };
        static readonly DodgeSpot[] ColumnGaps = { DodgeSpot.Left, DodgeSpot.Right };

        /// <summary>The four lanes.</summary>
        public static IReadOnlyList<DodgeLane> Lanes => LaneOrder;

        /// <summary>Every key that starts a manoeuvre.</summary>
        public static IReadOnlyList<DodgeKey> Keys => KeyOrder;

        /// <summary>The four manoeuvres, in the order the keys W, S, A and D start them.</summary>
        public static IReadOnlyList<DodgeManoeuvre> Moves => MoveOrder;

        /// <summary>W or Up lifts, S or Down lowers, A or Left rolls left, D or Right rolls right.</summary>
        public static DodgeManoeuvre ManoeuvreOf(DodgeKey key)
        {
            switch (key)
            {
                case DodgeKey.W:
                case DodgeKey.Up:
                    return DodgeManoeuvre.Lift;
                case DodgeKey.S:
                case DodgeKey.Down:
                    return DodgeManoeuvre.Lower;
                case DodgeKey.A:
                case DodgeKey.Left:
                    return DodgeManoeuvre.RollLeft;
                case DodgeKey.D:
                case DodgeKey.Right:
                    return DodgeManoeuvre.RollRight;
                default:
                    throw new ArgumentOutOfRangeException(nameof(key));
            }
        }

        /// <summary>The spot a manoeuvre takes the Dart to; the middle for none.</summary>
        public static DodgeSpot SpotOf(DodgeManoeuvre manoeuvre)
        {
            switch (manoeuvre)
            {
                case DodgeManoeuvre.Lift: return DodgeSpot.Up;
                case DodgeManoeuvre.Lower: return DodgeSpot.Down;
                case DodgeManoeuvre.RollLeft: return DodgeSpot.Left;
                case DodgeManoeuvre.RollRight: return DodgeSpot.Right;
                default: return DodgeSpot.Center;
            }
        }

        /// <summary>
        /// The spots a salvo from <paramref name="lane"/> can leave open. A salvo from the side flies along the
        /// rows it covers, so only a row can be left open: up or down. One from below flies up the columns, so
        /// only left or right. One from ahead leaves left or right too: from the chase camera above and behind the
        /// Dart, a shot from ahead passing over or under it runs along its hull on screen, and the move up or down
        /// would not read as getting out of the way.
        /// </summary>
        public static IReadOnlyList<DodgeSpot> GapsFor(DodgeLane lane)
        {
            switch (lane)
            {
                case DodgeLane.Left:
                case DodgeLane.Right:
                    return RowGaps;
                default:
                    return ColumnGaps;
            }
        }

        /// <summary>True when <paramref name="spot"/> is one of the <see cref="GapsFor"/> <paramref name="lane"/>.</summary>
        public static bool AllowsGap(DodgeLane lane, DodgeSpot spot)
        {
            IReadOnlyList<DodgeSpot> gaps = GapsFor(lane);
            for (int i = 0; i < gaps.Count; i++)
                if (gaps[i] == spot)
                    return true;
            return false;
        }

        /// <summary>
        /// True when a <paramref name="kind"/> from <paramref name="lane"/>, leaving <paramref name="gap"/>
        /// open if it is a salvo, passes through <paramref name="spot"/>. A bolt flies through the Dart's middle:
        /// from the side it sweeps the middle row (left, middle, right), from below the middle column (down,
        /// middle, up), from ahead the middle alone. A bar covers the middle column. A salvo covers every spot but
        /// its gap. An Orb covers none: it is caught, not dodged.
        /// </summary>
        public static bool Covers(DodgeLane lane, IncomingKind kind, DodgeSpot gap, DodgeSpot spot)
        {
            switch (kind)
            {
                case IncomingKind.Salvo:
                    return spot != gap;
                case IncomingKind.Bar:
                    return spot == DodgeSpot.Center || spot == DodgeSpot.Up || spot == DodgeSpot.Down;
                case IncomingKind.Bolt:
                    switch (lane)
                    {
                        case DodgeLane.Left:
                        case DodgeLane.Right:
                            return spot == DodgeSpot.Center || spot == DodgeSpot.Left || spot == DodgeSpot.Right;
                        case DodgeLane.Below:
                            return spot == DodgeSpot.Center || spot == DodgeSpot.Up || spot == DodgeSpot.Down;
                        default:
                            return spot == DodgeSpot.Center;
                    }
                default:
                    return false;
            }
        }
    }
}
