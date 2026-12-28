using System;
using System.Collections.Generic;

namespace Squadra.HomeBase
{
    /// <summary>
    /// The timetable of the trams on the ring: from stop to stop round a circle, however far apart they are, setting off
    /// and coming to a halt gently and going evenly in between. Every tram follows the same timetable, a share of the whole
    /// round behind the one before it, so none runs into another.
    /// </summary>
    public sealed class RingLine
    {
        const double FullTurn = 2.0 * Math.PI;

        readonly double[] stops;
        readonly double[] legs;
        readonly double[] arrives;
        readonly double wait;
        readonly double speed;
        readonly double setOff;

        /// <param name="stopAngles">Where the stops are, in radians, in any order.</param>
        /// <param name="radius">Of the circle.</param>
        /// <param name="speed">Between the stops, in units a second.</param>
        /// <param name="setOffSeconds">To get up to that, and as long to slow down.</param>
        /// <param name="waitSeconds">At every stop.</param>
        public RingLine(IReadOnlyList<float> stopAngles, float radius, float speed, float setOffSeconds, float waitSeconds)
        {
            if (stopAngles == null || stopAngles.Count < 2) throw new ArgumentException("A line needs two stops.", nameof(stopAngles));
            if (radius <= 0f) throw new ArgumentOutOfRangeException(nameof(radius));
            if (speed <= 0f) throw new ArgumentOutOfRangeException(nameof(speed));
            if (setOffSeconds <= 0f) throw new ArgumentOutOfRangeException(nameof(setOffSeconds));
            if (waitSeconds < 0f) throw new ArgumentOutOfRangeException(nameof(waitSeconds));

            this.speed = speed / radius;
            setOff = setOffSeconds;
            wait = waitSeconds;
            stops = new double[stopAngles.Count];
            for (int i = 0; i < stops.Length; i++) stops[i] = ((stopAngles[i] % FullTurn) + FullTurn) % FullTurn;
            Array.Sort(stops);
            legs = new double[stops.Length];
            arrives = new double[stops.Length];
            double at = 0.0;
            for (int i = 0; i < stops.Length; i++)
            {
                legs[i] = (i + 1 < stops.Length ? stops[i + 1] : stops[0] + FullTurn) - stops[i];
                at += wait + RideSeconds(legs[i]);
                arrives[i] = at;
            }
        }

        /// <summary>Once round, with all the stops.</summary>
        public double RoundSeconds => arrives[arrives.Length - 1];

        /// <summary>Where the head of a tram is, in radians from 0 to a full turn. At 0 it has just come to the first stop.</summary>
        public float At(double seconds)
        {
            int leg = Leg(seconds, out double gone);
            return (float)((stops[leg] + (gone > 0.0 ? Gone(legs[leg], gone) : 0.0)) % FullTurn);
        }

        /// <summary>The stop a tram is at, coming to or just leaving, in radians from 0 to a full turn.</summary>
        /// <param name="there">1 while it stands there, rising from 0 as it slows down and falling again as it sets off; 0
        /// on the open line.</param>
        public float StopNear(double seconds, out float there)
        {
            int leg = Leg(seconds, out double gone);
            double left = RideSeconds(legs[leg]) - gone;
            bool ahead = left < gone;
            double share = gone <= 0.0 ? 1.0 : Math.Max(1.0 - Math.Min(gone, left) / setOff, 0.0);
            there = (float)(share * share * (3.0 - 2.0 * share));
            return (float)(ahead ? stops[(leg + 1) % stops.Length] : stops[leg]);
        }

        // The way from one stop to the next a tram is on, and for how long it has been going there: below 0 it still waits.
        int Leg(double seconds, out double gone)
        {
            double at = seconds % RoundSeconds;
            if (at < 0.0) at += RoundSeconds;

            int leg = 0;
            while (at >= arrives[leg] && leg < arrives.Length - 1) leg++;
            gone = at - (leg > 0 ? arrives[leg - 1] : 0.0) - wait;
            return leg;
        }

        // A leg too short to get up to speed in is ridden more slowly, setting off and stopping as gently.
        double Cruise(double way) => Math.Min(speed, way / setOff);

        double RideSeconds(double way) => way / Cruise(way) + setOff;

        double Gone(double way, double seconds)
        {
            double cruise = Cruise(way);
            double left = RideSeconds(way) - seconds;
            if (seconds < setOff) return cruise * Pulling(seconds);
            if (left < setOff) return way - cruise * Pulling(Math.Max(left, 0.0));

            return cruise * (seconds - 0.5 * setOff);
        }

        // How long it would have taken at full speed to where it has got while still getting up to it.
        double Pulling(double seconds)
        {
            double share = seconds / setOff;
            return setOff * share * share * share * (1.0 - 0.5 * share);
        }
    }
}
