namespace Squadra.DodgePractice
{
    /// <summary>
    /// Where a pulse has taken the Dart at one moment, seen from the camera behind it: how far it is lifted (up is
    /// positive), slid (right is positive) and rolled (positive raises the right wing, a roll to the left). When a
    /// new pulse has cut the return of the one before short, the lift, slide and roll include what is left of that
    /// return, its <see cref="Trailing"/> amount, while the manoeuvre and its amount are the new pulse's alone.
    /// </summary>
    public readonly struct DartPose
    {
        /// <summary>Centered and level.</summary>
        public static readonly DartPose Neutral = new DartPose(DodgeManoeuvre.None, 0d, 0d, 0d, 0d);

        public DartPose(DodgeManoeuvre manoeuvre, double amount, double lift, double slide, double roll, double trailing = 0d)
        {
            Manoeuvre = manoeuvre;
            Amount = amount;
            Lift = lift;
            Slide = slide;
            Roll = roll;
            Trailing = trailing;
        }

        /// <summary>The pulse under way, or <see cref="DodgeManoeuvre.None"/>.</summary>
        public DodgeManoeuvre Manoeuvre { get; }

        /// <summary>How far into the manoeuvre the Dart is: 0 centered and level, 1 fully moved.</summary>
        public double Amount { get; }

        /// <summary>How far the Dart is lifted, in the units of the tuning; negative when lowered.</summary>
        public double Lift { get; }

        /// <summary>How far the Dart has slid to the right, in the units of the tuning; negative to the left.</summary>
        public double Slide { get; }

        /// <summary>How far the Dart is rolled, in degrees; positive raises the right wing.</summary>
        public double Roll { get; }

        /// <summary>
        /// How much is left of a return the pulse under way cut short, from 0 to 1 like <see cref="Amount"/>: drawn,
        /// and keeping the Dart from counting as centered for an Orb, but never deciding its spot.
        /// </summary>
        public double Trailing { get; }

        /// <summary>True when the Dart is centered and level.</summary>
        public bool IsNeutral => Amount <= 0d && Trailing <= 0d;
    }
}
