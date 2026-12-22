using UnityEngine;

namespace Squadra
{
    /// <summary>Reports a model's changes in motion to its positioning thrusters.</summary>
    public sealed class ThrusterMotion
    {
        bool flying;
        Vector3 flownAt;
        Quaternion flownTurn = Quaternion.identity;
        Vector3 flownVelocity;
        Vector3 flownSpin;

        // Tells the model how the motion the Dart flies itself changed since the last frame, as the world sees it,
        // so its thrusters fire for it. A still drill changes nothing.
        public void Fly(IThrusterControl thrusters, Transform frame, Vector3 at, Quaternion turn, float deltaTime)
        {
            if (thrusters == null || deltaTime <= 0f) return;

            Vector3 velocity = (at - flownAt) / deltaTime;
            (turn * Quaternion.Inverse(flownTurn)).ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > 180f) angle -= 360f;
            Vector3 spin = Mathf.Abs(angle) > 1e-4f ? axis * (angle / deltaTime) : Vector3.zero;
            if (flying)
                thrusters.ChangeMotion(frame.TransformVector(velocity - flownVelocity),
                    frame.TransformDirection(spin - flownSpin));

            flying = true;
            flownAt = at;
            flownTurn = turn;
            flownVelocity = velocity;
            flownSpin = spin;
        }
    }
}
