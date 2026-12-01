using System;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The fixed loop a model flies in the Showcase's flight mode, the same on every run so reviews can be
    /// compared. From a hold in the middle, nose along +X, it pushes away along a straight run, cruises into
    /// a three-quarter turn to the left that brings it back down through the middle, then a three-quarter
    /// turn to the right, and brakes along the last run to a hold where it started, facing +X again. It
    /// holds for a moment and starts over.
    ///
    /// Sizes are in the model's lengths and the loop lies around the middle of the scene, no further out
    /// than twice the turn radius, so that a small radius keeps the model on screen at its closest view.
    /// Speeds are in model lengths per second; the push and the brake each take one straight run at an
    /// even rate. Turn rates are counterclockwise seen from above, as the battlefield measures angles.
    /// </summary>
    [Serializable]
    public sealed class ShowcaseFlight
    {
        // A turn of three quarters of a circle, in radians.
        const float TurnAngle = 1.5f * Mathf.PI;

        [Tooltip("The radius of both turns, and the length of the straight runs, in the model's lengths. The loop "
            + "reaches twice this far from the middle.")]
        [Min(0.01f)]
        [SerializeField] float turnRadius = 0.22f;

        [Tooltip("The speed it cruises at, in model lengths per second.")]
        [Min(0.01f)]
        [SerializeField] float cruiseSpeed = 0.45f;

        [Tooltip("How long it holds in the middle before it starts over, in seconds.")]
        [Min(0f)]
        [SerializeField] float holdSeconds = 1.5f;

        float RunSeconds => 2f * turnRadius / cruiseSpeed;     // a straight run at speed, or a push or brake
        float TurnSeconds => TurnAngle * turnRadius / cruiseSpeed;

        /// <summary>How far from the middle the loop reaches, in the model's lengths.</summary>
        public float Reach => 2f * turnRadius;

        /// <summary>How long one loop takes, the hold included, in seconds.</summary>
        public float Period => 3f * RunSeconds + 2f * TurnSeconds + holdSeconds;

        /// <summary>
        /// Where the model is <paramref name="time"/> seconds into the flight, and how it moves there: its
        /// place around the middle and its heading (radians, 0 along +X), its speed, its acceleration along
        /// its nose and its turn rate.
        /// </summary>
        public void Sample(float time, out Vector2 position, out float heading, out float speed,
            out float acceleration, out float turnRate)
        {
            float r = turnRadius;
            float v = cruiseSpeed;
            float run = RunSeconds;
            float turn = TurnSeconds;
            float rate = v / r;
            float push = v * v / (2f * r);

            float t = Mathf.Repeat(time, Period);
            acceleration = 0f;
            turnRate = 0f;
            speed = v;

            // Pushing away along +X from the middle, from a hold to the cruising speed.
            if (t < run)
            {
                speed = push * t;
                acceleration = push;
                position = new Vector2(0.5f * push * t * t, 0f);
                heading = 0f;
                return;
            }

            t -= run;

            // A three-quarter turn to the left around (r, r), from (r, 0) round to (0, r), heading down.
            if (t < turn)
            {
                heading = rate * t;
                turnRate = rate;
                position = new Vector2(r + r * Mathf.Sin(heading), r - r * Mathf.Cos(heading));
                return;
            }

            t -= turn;

            // Down through the middle, from (0, r) to (0, -r).
            if (t < run)
            {
                heading = -0.5f * Mathf.PI;
                position = new Vector2(0f, r - v * t);
                return;
            }

            t -= run;

            // A three-quarter turn to the right around (-r, -r), from (0, -r) round to (-r, 0), heading +X.
            if (t < turn)
            {
                heading = -0.5f * Mathf.PI - rate * t;
                turnRate = -rate;
                position = new Vector2(-r - r * Mathf.Sin(heading), -r + r * Mathf.Cos(heading));
                return;
            }

            t -= turn;

            // Braking along +X from (-r, 0) to a hold in the middle.
            heading = 0f;
            if (t < run)
            {
                speed = v - push * t;
                acceleration = -push;
                position = new Vector2(-r + v * t - 0.5f * push * t * t, 0f);
                return;
            }

            // Holding in the middle.
            speed = 0f;
            position = Vector2.zero;
        }
    }
}
