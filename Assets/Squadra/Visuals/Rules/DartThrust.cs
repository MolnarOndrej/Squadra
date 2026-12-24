using System;

namespace Squadra.Visuals
{
    /// <summary>The main drive pushes forward. The three through-ports provide lift, roll and pitch.</summary>
    public readonly struct DartThrust
    {
        public readonly double Main;
        public readonly double Lift;
        public readonly double Roll;
        public readonly double Pitch;

        public DartThrust(double lift, double roll, double pitch, double main = 0)
        {
            Main = Math.Max(0, Limit(main));
            Lift = Limit(lift);
            Roll = Limit(roll);
            Pitch = Limit(pitch);
        }

        static double Limit(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) throw new ArgumentOutOfRangeException(nameof(value));
            return Math.Max(-1, Math.Min(1, value));
        }
    }
}
