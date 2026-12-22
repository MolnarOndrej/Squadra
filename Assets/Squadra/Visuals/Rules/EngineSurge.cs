using System;

namespace Squadra.Visuals
{
    /// <summary>
    /// What a Dart's engine does as its thrust changes, beyond easing to its new look: it kicks as it is opened up,
    /// harder the more it opens, with a wave running down its flame from that moment, and its bell heats up quickly
    /// and cools slowly, so it still glows after the flame is cut. One large step equals many small ones.
    /// </summary>
    public sealed class EngineSurge
    {
        readonly double kickSeconds;
        readonly double heatSeconds;
        readonly double coolSeconds;
        double thrust;
        bool started;

        /// <summary>
        /// A surge whose kick fades to about a third in <paramref name="kickSeconds"/>, and whose bell goes about
        /// two thirds of the way to a hotter glow in <paramref name="heatSeconds"/> and to a cooler one in
        /// <paramref name="coolSeconds"/>, each greater than zero.
        /// </summary>
        public EngineSurge(double kickSeconds, double heatSeconds, double coolSeconds)
        {
            this.kickSeconds = Positive(kickSeconds, nameof(kickSeconds));
            this.heatSeconds = Positive(heatSeconds, nameof(heatSeconds));
            this.coolSeconds = Positive(coolSeconds, nameof(coolSeconds));
        }

        /// <summary>How hard the engine kicks now, from 0, steady, to 1, just opened from nothing to full.</summary>
        public double Kick { get; private set; }

        /// <summary>The seconds since the last kick began.</summary>
        public double SinceKick { get; private set; } = double.PositiveInfinity;

        /// <summary>How hot the bell is, on the scale of the heat it is given.</summary>
        public double Heat { get; private set; }

        /// <summary>
        /// Asks for a thrust from 0, off, to 1, full. The first one asked for is what the engine starts at, without a
        /// kick; returns whether this one kicks it.
        /// </summary>
        public bool Open(double wanted)
        {
            if (!(wanted >= 0.0) || double.IsInfinity(wanted))
                throw new ArgumentOutOfRangeException(nameof(wanted), wanted, "A thrust is a finite number, zero or more.");

            double rise = started ? wanted - thrust : 0.0;
            started = true;
            thrust = wanted;
            if (rise <= 0.0) return false;

            Kick = Math.Min(1.0, Kick + rise);
            SinceKick = 0.0;
            return true;
        }

        /// <summary>Moves on by <paramref name="seconds"/>, the bell on its way to <paramref name="heat"/>.</summary>
        public void Advance(double seconds, double heat)
        {
            if (!(seconds >= 0.0) || double.IsInfinity(seconds))
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "A step is a finite number of seconds, zero or more.");

            Kick *= Math.Exp(-seconds / kickSeconds);
            SinceKick += seconds;
            Heat = heat + (Heat - heat) * Math.Exp(-seconds / (heat > Heat ? heatSeconds : coolSeconds));
        }

        /// <summary>Settles at once: no kick, and the bell at <paramref name="heat"/>.</summary>
        public void Settle(double heat)
        {
            Kick = 0.0;
            SinceKick = double.PositiveInfinity;
            Heat = heat;
        }

        static double Positive(double value, string name)
        {
            if (!(value > 0.0) || double.IsInfinity(value))
                throw new ArgumentOutOfRangeException(name, value, "A time is a finite number greater than zero.");
            return value;
        }
    }
}
