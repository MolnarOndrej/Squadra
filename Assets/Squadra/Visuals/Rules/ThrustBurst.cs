using System;

namespace Squadra.Visuals
{
    /// <summary>
    /// How a change of speed becomes thrust that a thruster can show: paid out over a short time, a burst,
    /// instead of one frame's spike. A move that leaves at full speed at once still shows a burst that dies
    /// away, and a steady acceleration shows a steady jet. The thrust is an acceleration, in the units of the
    /// speeds given per second.
    ///
    /// Each step's change of speed is taken as spread evenly over the step, and what is still to be shown pays
    /// out exactly as the step's length gives, so the same motion (the same acceleration over time) shows the
    /// same thrust at the same moments whatever the steps are, and the thrust shown over time adds up to the
    /// changes given.
    /// </summary>
    public sealed class ThrustBurst
    {
        double pending;

        /// <summary>A burst that pays out a change over about <paramref name="length"/> seconds (more than zero).</summary>
        public ThrustBurst(double length)
        {
            if (!(length > 0) || double.IsInfinity(length))
                throw new ArgumentOutOfRangeException(nameof(length), length, "A burst's length is a finite number of seconds, more than zero.");
            Length = length;
        }

        /// <summary>How long a burst takes to fade to about a third (1/e) of where it started, in seconds.</summary>
        public double Length { get; }

        /// <summary>The change of speed given and not shown yet.</summary>
        public double Pending => pending;

        /// <summary>The thrust shown now: what is still to be shown, paid out over the burst's length.</summary>
        public double Thrust => pending / Length;

        /// <summary>
        /// Moves on by <paramref name="deltaTime"/> seconds (zero or more), in which the speed changed by
        /// <paramref name="change"/>, and gives the thrust shown at its end. A step that takes no time and no
        /// change (a paused drill) shows the same thrust as before.
        /// </summary>
        public double Advance(double deltaTime, double change)
        {
            if (!(deltaTime >= 0) || double.IsInfinity(deltaTime))
                throw new ArgumentOutOfRangeException(nameof(deltaTime), deltaTime, "A step is a finite number of seconds, zero or more.");
            if (double.IsNaN(change) || double.IsInfinity(change))
                throw new ArgumentOutOfRangeException(nameof(change), change, "A change of speed is a finite number.");

            if (deltaTime == 0)
            {
                pending += change;
                return Thrust;
            }

            // What is still to be shown, p, grows with the step's acceleration a and pays out as thrust p / length:
            // dp/dt = a - p / length, solved exactly over the step.
            double target = change / deltaTime * Length;
            pending = target + (pending - target) * Math.Exp(-deltaTime / Length);
            return Thrust;
        }

        /// <summary>Forgets every change given, as at the start.</summary>
        public void Clear()
        {
            pending = 0;
        }
    }
}
