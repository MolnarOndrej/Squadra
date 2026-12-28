using System;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The light that runs through a place and shows what it is for: a ripple over the Shield Lab's dome, a level rising in
    /// the Fuel Depot's tanks, power climbing Command to its projector. It runs through a building site's hologram while
    /// the place is highlighted, and through the lamps of a finished place all the time. Left as it is, it spreads evenly
    /// from one of a site's points of work after another, and a finished place has none. <c>PlacePulse.hlsl</c> shapes it.
    /// </summary>
    [Serializable]
    public sealed class PlacePulse
    {
        [Tooltip("The points it starts from, one after another, measured from the dock. None: the points the builder drones work at, and no light in a finished place.")]
        [SerializeField] Vector3[] from = Array.Empty<Vector3>();
        [Tooltip("How much each direction counts for how far it has got. 1, 1, 1: a ball growing from the point. 0, 1, 0: a level "
            + "rising. 1, 0, 0: a sheet of light passing to both sides.")]
        [SerializeField] Vector3 axes = Vector3.one;
        [Tooltip("Units a second.")]
        [Min(0.05f)]
        [SerializeField] float speed = 1.1f;
        [Tooltip("How far it gets, in units.")]
        [Min(0.05f)]
        [SerializeField] float reach = 1.9f;
        [Min(0f)]
        [SerializeField] float everySeconds = 2.4f;
        [Tooltip("How many follow each other at once, like the shots of a burst.")]
        [Range(1, 8)]
        [SerializeField] int burst = 1;
        [Tooltip("How far the light reaches back behind its front, in units: a thin line, or everything it has passed.")]
        [Min(0.01f)]
        [SerializeField] float trail = 0.12f;
        [Tooltip("Waves in the light behind the front, for every unit.")]
        [Min(0f)]
        [SerializeField] float waves;
        [Range(0f, 2f)]
        [SerializeField] float strength = 1f;

        public Vector3[] From => from;
        public Vector3 Axes => axes;
        public float Speed => speed;
        public float Reach => reach;
        public float EverySeconds => everySeconds;
        public int Burst => burst;
        public float Trail => trail;
        public float Waves => waves;
        public float Strength => strength;
    }
}
