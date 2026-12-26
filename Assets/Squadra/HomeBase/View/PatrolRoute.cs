using System;
using Squadra.HomeBase;
using UnityEngine;

namespace Squadra
{
    /// <summary>One of the ways the patrols fly past the base, in the scene: straight, one long bend, and straight.</summary>
    [Serializable]
    sealed class PatrolRoute
    {
        [Tooltip("Where they come out of a speck; best hidden behind something.")]
        [SerializeField] Vector3 from;
        [Tooltip("The corner the bend cuts.")]
        [SerializeField] Vector3 corner;
        [Tooltip("Where they are gone; best well outside the picture.")]
        [SerializeField] Vector3 to;
        [Tooltip("The length of the bend. They lean into it as it begins and out of it as it ends.")]
        [Min(1f)]
        [SerializeField] float bend;

        public PatrolRoute(Vector3 from, Vector3 corner, Vector3 to, float bend)
        {
            this.from = from;
            this.corner = corner;
            this.to = to;
            this.bend = bend;
        }

        /// <param name="lean">Over how much of the way they lean into the bend, and out of it.</param>
        /// <param name="burst">The part of that in which their nozzles fire.</param>
        public SquadronWay Lay(float lean, float burst) => new SquadronWay(Point(from), Point(corner), Point(to), bend, lean, burst);

        static System.Numerics.Vector3 Point(Vector3 point) => new System.Numerics.Vector3(point.x, point.y, point.z);
    }
}
