using System;

namespace Squadra.Visuals
{
    /// <summary>
    /// How a Dart in orbit keeps to its place among the others, which circles the world at a steady speed. Moved
    /// to another place it works its way there over a few seconds, a little faster or slower than the rest. It
    /// never flies backwards. One that has yet to join the orbit may hurry. Angles are in radians along the way
    /// the Darts circle, whichever way that is.
    /// </summary>
    public struct OrbitPace
    {
        const float Settle = 0.8f;
        const float Faster = 0.15f;
        const float HurryFaster = 0.65f;
        const float Slower = 0.6f; // as a share of the orbit's own speed
        const float Force = 0.5f;
        const float HurryForce = 0.9f;
        const float Still = 0.02f;

        /// <summary>How far ahead of its place it is; below zero it is behind.</summary>
        public float Ahead;

        /// <summary>How much faster than its place it moves, per second.</summary>
        public float Speed;

        /// <summary>True until it has reached its first place in this orbit.</summary>
        public bool Joining;

        /// <summary>From -1, slowing down as hard as it may, to 1, speeding up.</summary>
        public float Push { get; private set; }

        /// <param name="orbitSpeed">How fast its place circles the world, not below zero.</param>
        public void Step(float orbitSpeed, float deltaTime)
        {
            if (!(deltaTime > 0f)) return;
            float faster = Joining ? HurryFaster : Faster;
            // Places that stand still have to be reached either way.
            float slower = orbitSpeed > Still ? orbitSpeed * Slower : faster;
            float wanted = Math.Clamp(-Ahead / Settle, -slower, faster);
            float most = (Joining ? HurryForce : Force) * deltaTime;
            float change = Math.Clamp(wanted - Speed, -most, most);
            Speed += change;
            Push = change / most;
            Ahead += Speed * deltaTime;
            if (Joining && Math.Abs(Ahead) < 0.04f && Math.Abs(Speed) < Faster) Joining = false;
        }
    }
}
