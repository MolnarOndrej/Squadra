using System;

namespace Squadra.Visuals
{
    /// <summary>
    /// Where a Dart's three positioning thrusters sit around its centre of mass, and how hard each fires for a
    /// lift, a roll and a pitch. Each thruster pushes only along the Dart's top and underside, so three of them
    /// set exactly three motions: how hard the Dart is pushed along its top, and how fast its roll and its pitch
    /// speed up or slow down. Three thrusters and three motions leave exactly one way to fire them.
    ///
    /// Places are in the Dart's own plane: along its nose (forward positive) and across it (to the right
    /// positive), in any one unit. A thrust is a share of a full jet, from -1 to 1: positive pushes the Dart
    /// toward its top, so its jet leaves the underside; negative pushes it toward its underside.
    ///
    /// A motion is asked for as a share of its full value too. A full lift fires the thruster that carries the
    /// most of it at full and the others as balance needs, without pitch or roll; a full roll and a full pitch
    /// do the same for their turns. Motions add up, and a thrust beyond a full jet is held at full.
    /// </summary>
    public sealed class ThrusterLayout
    {
        /// <summary>How many thrusters a layout has.</summary>
        public const int Count = 3;

        readonly double[] liftPattern = new double[Count];
        readonly double[] rollPattern = new double[Count];
        readonly double[] pitchPattern = new double[Count];

        /// <summary>
        /// A layout of three thrusters at <paramref name="along"/> and <paramref name="across"/> (three of
        /// each), around a centre of mass at <paramref name="massAlong"/> and <paramref name="massAcross"/>.
        /// The thrusters must not stand on one line, and the centre of mass must lie inside the triangle they
        /// make, or a lift would have to fire one of them the wrong way.
        /// </summary>
        public ThrusterLayout(double[] along, double[] across, double massAlong, double massAcross)
        {
            if (along == null) throw new ArgumentNullException(nameof(along));
            if (across == null) throw new ArgumentNullException(nameof(across));
            if (along.Length != Count || across.Length != Count)
                throw new ArgumentException("A layout has three thrusters, each with a place along and across.");
            Finite(massAlong, nameof(massAlong));
            Finite(massAcross, nameof(massAcross));

            // The thrusters' places from the centre of mass: across sets the roll's arm, along the pitch's.
            var x = new double[Count];
            var y = new double[Count];
            for (int i = 0; i < Count; i++)
            {
                y[i] = Finite(across[i], nameof(across)) - massAcross;
                x[i] = Finite(along[i], nameof(along)) - massAlong;
            }

            // Lift, roll and pitch from the thrusts t: sum(t), sum(t * across) and sum(t * along). Solved for
            // each motion alone by Cramer's rule.
            double det = Determinant(1, 1, 1, y[0], y[1], y[2], x[0], x[1], x[2]);
            double size = 0;
            for (int i = 0; i < Count; i++) size = Math.Max(size, Math.Max(Math.Abs(x[i]), Math.Abs(y[i])));
            if (!(Math.Abs(det) > 1e-9 * size * size))
                throw new ArgumentException("The thrusters stand on one line, so they can't set lift, roll and pitch apart.");

            Solve(det, x, y, 1, 0, 0, liftPattern);
            Solve(det, x, y, 0, 1, 0, rollPattern);
            Solve(det, x, y, 0, 0, 1, pitchPattern);

            for (int i = 0; i < Count; i++)
                if (!(liftPattern[i] > 0))
                    throw new ArgumentException("The centre of mass lies outside the thrusters, so a lift would fire one of them the wrong way.");

            Normalize(liftPattern);
            Normalize(rollPattern);
            Normalize(pitchPattern);
        }

        /// <summary>
        /// Writes into <paramref name="thrusts"/> (three) how hard each thruster fires, from -1 to 1, for a
        /// <paramref name="lift"/> (positive toward the Dart's top), a <paramref name="roll"/> (positive raises
        /// the right wing) and a <paramref name="pitch"/> (positive raises the nose), each a share of its full
        /// value. Allocates nothing, so it can run every frame.
        /// </summary>
        public void Split(double lift, double roll, double pitch, double[] thrusts)
        {
            if (thrusts == null) throw new ArgumentNullException(nameof(thrusts));
            if (thrusts.Length != Count) throw new ArgumentException("A layout has three thrusters.", nameof(thrusts));
            Finite(lift, nameof(lift));
            Finite(roll, nameof(roll));
            Finite(pitch, nameof(pitch));

            for (int i = 0; i < Count; i++)
            {
                double thrust = lift * liftPattern[i] + roll * rollPattern[i] + pitch * pitchPattern[i];
                thrusts[i] = thrust < -1 ? -1 : thrust > 1 ? 1 : thrust;
            }
        }

        static void Solve(double det, double[] x, double[] y, double lift, double roll, double pitch, double[] into)
        {
            into[0] = Determinant(lift, 1, 1, roll, y[1], y[2], pitch, x[1], x[2]) / det;
            into[1] = Determinant(1, lift, 1, y[0], roll, y[2], x[0], pitch, x[2]) / det;
            into[2] = Determinant(1, 1, lift, y[0], y[1], roll, x[0], x[1], pitch) / det;
        }

        // Scales a motion's thrusts so the hardest-working thruster fires at full.
        static void Normalize(double[] pattern)
        {
            double largest = 0;
            for (int i = 0; i < Count; i++) largest = Math.Max(largest, Math.Abs(pattern[i]));
            for (int i = 0; i < Count; i++) pattern[i] /= largest;
        }

        static double Determinant(double a, double b, double c, double d, double e, double f, double g, double h, double k)
        {
            return a * (e * k - f * h) - b * (d * k - f * g) + c * (d * h - e * g);
        }

        static double Finite(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                throw new ArgumentOutOfRangeException(name, value, "A place or a motion is a finite number.");
            return value;
        }
    }
}
