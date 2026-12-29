using System;

namespace Squadra.Visuals
{
    /// <summary>
    /// How strongly the main drive marks the way a Dart flies: the exhaust it leaves behind for a moment. Only a drive
    /// that pushes the Dart on, nose first, leaves any. One that brakes tail first flies into its own exhaust, and one
    /// that coasts or is parked has none.
    ///
    /// The drive leaves each piece of the wake at the strength it has just then, and no piece shows more than those
    /// nearer to the nozzle (<see cref="Shown"/>). So the wake grows out of the nozzle as the drive comes up, dims
    /// everywhere at once as it is cut, and never hangs in space apart from its Dart.
    /// </summary>
    public struct WakeStrength
    {
        /// <summary>For how long a piece of the wake is seen, in seconds.</summary>
        public const float Lasts = 0.26f;

        /// <summary>A drive that pushes no harder than this, as a parked Dart's does now and then, leaves no wake.</summary>
        public const float LeastDrive = 0.05f;

        // The drive at which the wake is at its strongest. In battle the drives run at 0.3 to 0.75.
        const float FullDrive = 0.6f;

        // The cosine of the angle between the nose and the way it flies: from here on there is a wake, and a whole one.
        const float LeastAlong = 0.55f;
        const float FullAlong = 0.9f;

        // Slower than this, in units a second, the pieces would lie on top of each other.
        const float LeastSpeed = 0.15f;
        const float FullSpeed = 0.6f;

        // About how long it takes to come up and to die down.
        const float RiseSeconds = 0.07f;
        const float FadeSeconds = 0.16f;

        /// <summary>The strength at the nozzle, from 0 to 1.</summary>
        public float Now { get; private set; }

        /// <summary>The strength the wake is on its way to.</summary>
        /// <param name="drive">How hard the main drive pushes, from 0 to 1.</param>
        /// <param name="along">How far it flies the way its nose points: 1 straight ahead, 0 sideways, -1 tail first.</param>
        /// <param name="speed">How fast it flies, in units a second.</param>
        public static float Wanted(float drive, float along, float speed)
        {
            return Rise(LeastDrive, FullDrive, drive) * Rise(LeastAlong, FullAlong, along) * Rise(LeastSpeed, FullSpeed, speed);
        }

        /// <summary>Moves on by some seconds, zero or more. One long step equals many short ones.</summary>
        public void Advance(float wanted, float seconds)
        {
            Now = wanted + (Now - wanted) * (float)Math.Exp(-seconds / (wanted > Now ? RiseSeconds : FadeSeconds));
        }

        /// <summary>
        /// What is seen of a piece that left the nozzle at a strength, seeing how much is seen of the next one toward the
        /// nozzle. For the first piece that is <see cref="Now"/>.
        /// </summary>
        public static float Shown(float nearer, float left) => Math.Min(nearer, left);

        /// <summary>Eases from 0 at one value to 1 at another.</summary>
        public static float Rise(float from, float to, float value)
        {
            // Not Math.Clamp: this also runs in compiled jobs.
            float t = Math.Max(0f, Math.Min(1f, (value - from) / (to - from)));
            return t * t * (3f - 2f * t);
        }
    }
}
