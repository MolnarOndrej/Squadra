using System;

namespace Squadra.Visuals
{
    /// <summary>A slower demonstration of a Dodge Practice pose. Roll is in degrees, travel in hull lengths.</summary>
    public readonly struct DartManoeuvre
    {
        // A 90-degree roll peaks at 180 degrees per second, close to the arrival pitch.
        const double Travel = 0.75;
        const double Pause = 0.3;
        public const double Duration = 2 * (Pause + Travel);

        public readonly double Amount;
        public readonly DartThrust Thrust;

        public DartManoeuvre(double time, double lift, double slide, double roll)
        {
            // Mirror the same curve on the way back. Its second derivative keeps its sign
            // under time reversal, so the return starts with the same push that stopped the move.
            double t = Math.Min(time - Pause, Duration - time) / Travel;
            Thrust = default;
            if (t <= 0 || t >= 1)
            {
                Amount = t <= 0 ? 0 : 1;
                return;
            }

            Amount = t * t * (3 - 2 * t);
            double acceleration = 1 - 2 * t; // Second derivative of smoothstep, relative to its peak.

            // The through-ports can show only the component along the rolled hull's top.
            // A quarter turn and a hull length are the display units. Scale the whole move
            // together so a combined slide and roll never clips one wing's braking jet.
            double turns = roll / 90;
            double load = Math.Abs(turns) + Math.Abs(slide) + Math.Abs(lift);
            if (load == 0) return;
            double angle = roll * Amount * Math.PI / 180;
            double alongTop = lift * Math.Cos(angle) - slide * Math.Sin(angle);
            Thrust = new DartThrust(acceleration * alongTop / load, acceleration * turns / load, 0);
        }
    }
}
