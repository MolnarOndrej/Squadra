using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>One shot an energy shield took: where, when, how hard, and in what color it burned.</summary>
    public readonly struct ShieldImpact
    {
        public ShieldImpact(double at, Vector3 point, Vector3 heat, float strength)
        {
            At = at;
            Point = point;
            Heat = heat;
            Strength = strength;
        }

        /// <summary>When it struck, on the clock of whoever owns the shield.</summary>
        public double At { get; }

        /// <summary>Where on the shield's surface it struck, from its middle, in its own space.</summary>
        public Vector3 Point { get; }

        /// <summary>The shot's color as red, green and blue, which the shield takes on where it struck and cools from.</summary>
        public Vector3 Heat { get; }

        /// <summary>How hard it struck, 1 for an ordinary shot.</summary>
        public float Strength { get; }
    }
}
