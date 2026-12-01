using System;

namespace Squadra.Visuals
{
    /// <summary>
    /// How a Dart's motion becomes what its look shows: its engine state from its speed and its acceleration
    /// along its nose, and its bank from how fast it turns. One rule for every Dart shown moving (the
    /// Showcase's flight, and later the battlefield, per-Dart battles and training mini-games), so none of
    /// them guesses on its own. How the look eases from one state to the next and toward a bank is the
    /// look's own.
    ///
    /// Speeds are in Dart lengths per second and accelerations in Dart lengths per second squared, so the
    /// thresholds hold at any scale the Dart is drawn at. Turn rates are in radians per second,
    /// counterclockwise seen from above as the battlefield measures angles: a left turn is positive.
    /// </summary>
    public sealed class DartMotion
    {
        /// <summary>The speed at or below which a Dart holds still, in Dart lengths per second.</summary>
        public const double DefaultStillSpeed = 0.05;

        /// <summary>
        /// The change of speed, either way, from which a Dart is pushing or braking rather than cruising, in
        /// Dart lengths per second squared.
        /// </summary>
        public const double DefaultSpeedChange = 0.1;

        /// <summary>The turn rate at which a Dart banks as far as its look lets it, in radians per second.</summary>
        public const double DefaultFullBankTurnRate = 2.5;

        /// <summary>The rule with its default thresholds.</summary>
        public DartMotion()
            : this(DefaultStillSpeed, DefaultSpeedChange, DefaultFullBankTurnRate)
        {
        }

        /// <summary>The rule with thresholds of its own, each greater than zero.</summary>
        public DartMotion(double stillSpeed, double speedChange, double fullBankTurnRate)
        {
            StillSpeed = Positive(stillSpeed, nameof(stillSpeed));
            SpeedChange = Positive(speedChange, nameof(speedChange));
            FullBankTurnRate = Positive(fullBankTurnRate, nameof(fullBankTurnRate));
        }

        /// <summary>The speed at or below which a Dart holds still.</summary>
        public double StillSpeed { get; }

        /// <summary>The change of speed, either way, from which a Dart is pushing or braking.</summary>
        public double SpeedChange { get; }

        /// <summary>The turn rate at which a Dart banks as far as its look lets it.</summary>
        public double FullBankTurnRate { get; }

        /// <summary>
        /// The engine state of a Dart flying at <paramref name="speed"/> (zero or more) and speeding up by
        /// <paramref name="acceleration"/> along its nose, negative while it slows down: pushing while it
        /// speeds up by at least the speed change, from a hold too; holding still at or below the still
        /// speed; braking while it slows down by at least the speed change; cruising otherwise.
        /// </summary>
        public EngineState Engine(double speed, double acceleration)
        {
            if (!(speed >= 0.0) || double.IsInfinity(speed))
                throw new ArgumentOutOfRangeException(nameof(speed), speed, "A speed is a finite number, zero or more.");
            if (double.IsNaN(acceleration) || double.IsInfinity(acceleration))
                throw new ArgumentOutOfRangeException(nameof(acceleration), acceleration, "An acceleration is a finite number.");

            if (acceleration >= SpeedChange) return EngineState.Pushing;
            if (speed <= StillSpeed) return EngineState.HoldingStill;
            if (acceleration <= -SpeedChange) return EngineState.Braking;
            return EngineState.Cruising;
        }

        /// <summary>
        /// The bank of a Dart turning at <paramref name="turnRate"/>, as a share of the look's largest bank:
        /// from -1, as far to the left as it goes, through 0, level, to 1, as far to the right. It leans
        /// toward the inside of the turn, in proportion to the turn rate, and reaches the largest bank at the
        /// full bank turn rate.
        /// </summary>
        public double Bank(double turnRate)
        {
            if (double.IsNaN(turnRate))
                throw new ArgumentOutOfRangeException(nameof(turnRate), turnRate, "A turn rate is a number.");

            // A left turn is counterclockwise, positive, and leans to the left, negative.
            double share = -turnRate / FullBankTurnRate;
            return share < -1.0 ? -1.0 : share > 1.0 ? 1.0 : share;
        }

        static double Positive(double value, string name)
        {
            if (!(value > 0.0) || double.IsInfinity(value))
                throw new ArgumentOutOfRangeException(name, value, "A threshold is a finite number greater than zero.");
            return value;
        }
    }
}
