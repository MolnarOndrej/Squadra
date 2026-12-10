using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// A model that fires positioning thrusters to move as it is shown moving, such as a Dart: its owner tells it how
    /// the model's motion changes, as the world sees it, and the model works out which of its thrusters push it so,
    /// how hard and for how long (<see cref="Visuals.ThrusterLayout"/>, <see cref="Visuals.ThrustBurst"/>). The owner
    /// needs to know nothing about where the thrusters are. A model nobody tells holds its thrusters at rest.
    /// </summary>
    public interface IThrusterControl
    {
        /// <summary>
        /// The model's motion has changed since the last call: its velocity by <paramref name="speedChange"/>, in
        /// world units per second, and how fast it turns by <paramref name="turnChange"/>, in degrees per second
        /// around that vector's direction as <see cref="Quaternion.AngleAxis"/> turns, both in world space. The
        /// thrusters show the change from the model's next step on, paid out as a burst. Only what pushes the model
        /// along its top or underside, rolls it or pitches it shows; its thrusters can't push it any other way.
        /// </summary>
        void ChangeMotion(Vector3 speedChange, Vector3 turnChange);
    }
}
