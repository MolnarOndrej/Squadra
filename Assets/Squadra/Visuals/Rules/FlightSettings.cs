using System;

namespace Squadra.Visuals
{
    /// <summary>Distances use the caller's units. Times are seconds, headings are radians.</summary>
    public sealed class FlightSettings
    {
        public readonly double Acceleration;
        public readonly double ThrusterAcceleration;
        public readonly double BurnSeconds;
        public readonly double TurnSeconds;
        public readonly double FlipSeconds;
        public readonly double CoastShare;
        public readonly double SettleSeconds;
        public readonly double SettleDistance;
        public readonly double Stagger;

        /// <summary>For how long a trip that glides in flies on level, nose first, before its end.</summary>
        public readonly double LevelSeconds;

        public double ArrivalSeconds => FlipSeconds + SettleSeconds;

        /// <summary>
        /// How long before its end a trip that glides in has braked. It has turned nose first well before the end.
        /// </summary>
        public double GlideSeconds => FlipSeconds + LevelSeconds;

        public FlightSettings(double acceleration = 12, double thrusterAcceleration = 2, double burnSeconds = 0.48,
            double turnSeconds = 1.15, double flipSeconds = 1, double coastShare = 0.7,
            double settleSeconds = 0.25, double settleDistance = 0.035, double stagger = 0.12,
            double levelSeconds = 0)
        {
            Acceleration = Positive(acceleration);
            ThrusterAcceleration = Positive(thrusterAcceleration);
            BurnSeconds = Positive(burnSeconds);
            TurnSeconds = Positive(turnSeconds);
            FlipSeconds = Positive(flipSeconds);
            SettleSeconds = Positive(settleSeconds);
            SettleDistance = Positive(settleDistance);
            if (!(coastShare >= 0 && coastShare < 1)) throw new ArgumentOutOfRangeException(nameof(coastShare));
            if (!(stagger >= 0 && stagger < 1)) throw new ArgumentOutOfRangeException(nameof(stagger));
            CoastShare = coastShare;
            Stagger = stagger;
            LevelSeconds = levelSeconds > 0 ? Positive(levelSeconds) : 0.6 * flipSeconds;
        }

        /// <summary>The same flight with longer or shorter burns.</summary>
        public FlightSettings WithBurn(double seconds) => new FlightSettings(Acceleration, ThrusterAcceleration, seconds,
            TurnSeconds, FlipSeconds, CoastShare, SettleSeconds, SettleDistance, Stagger, LevelSeconds);

        /// <summary>The same flight with more or less time to glide in level.</summary>
        public FlightSettings Gliding(double seconds) => new FlightSettings(Acceleration, ThrusterAcceleration, BurnSeconds,
            TurnSeconds, FlipSeconds, CoastShare, SettleSeconds, SettleDistance, Stagger, seconds);

        /// <summary>The same flight with quicker half-turns, at this share of their time.</summary>
        public FlightSettings Hurried(double share) => new FlightSettings(Acceleration, ThrusterAcceleration, BurnSeconds,
            TurnSeconds, share * FlipSeconds, CoastShare, share * SettleSeconds, SettleDistance, Stagger, share * LevelSeconds);

        static double Positive(double value)
        {
            if (!(value > 0 && value < double.PositiveInfinity)) throw new ArgumentOutOfRangeException(nameof(value));
            return value;
        }
    }
}
