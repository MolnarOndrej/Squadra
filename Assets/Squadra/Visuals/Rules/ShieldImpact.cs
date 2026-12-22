using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// One thing that struck an energy shield, a shot, a rock or a grain of dust: where, when, how hard, and in what
    /// color it burned. How hard decides how large, how long and how bright it shows (<see cref="ShieldStrength"/>).
    /// </summary>
    public readonly struct ShieldImpact
    {
        public ShieldImpact(double at, Vector3 point, Vector3 heat, float strength)
        {
            At = at;
            Point = point;
            Heat = heat;
            Strength = strength;
            Size = ShieldStrength.Size(strength);
            Lasting = ShieldStrength.Lasting(strength);
            Brightness = ShieldStrength.Brightness(strength);
        }

        /// <summary>When it struck, on the clock of whoever owns the shield.</summary>
        public double At { get; }

        /// <summary>Where on the shield's surface it struck, from its middle, in its own space.</summary>
        public Vector3 Point { get; }

        /// <summary>The shot's color as red, green and blue, which the shield takes on where it struck and cools from.</summary>
        public Vector3 Heat { get; }

        /// <summary>How hard it struck, 1 for an ordinary bolt (<see cref="ShieldStrength"/>).</summary>
        public float Strength { get; }

        /// <summary>How large it shows beside a bolt's impact.</summary>
        public float Size { get; }

        /// <summary>How long it shows beside a bolt's impact.</summary>
        public float Lasting { get; }

        /// <summary>How bright it shows beside a bolt's impact.</summary>
        public float Brightness { get; }

        /// <summary>
        /// Its age at <paramref name="now"/> in a bolt's seconds: a stronger impact goes through the same beats more
        /// slowly, a weaker one faster.
        /// </summary>
        public double AgeAt(double now)
        {
            return (now - At) / Lasting;
        }
    }
}
