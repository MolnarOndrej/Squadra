using System;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// One point of the home base's orbit round its world, an entry of <see cref="DodgeOrbit"/>, for a Dodge level:
    /// its name, called out with the level, how far round the star's light on the planet and the moon has turned, how
    /// much of the star is up, and the color of the planet's light on the Dart's shaded side.
    /// </summary>
    [Serializable]
    public sealed class DodgeOrbitPoint
    {
        [Tooltip("Its name, called out with the level as the base comes to it.")]
        [SerializeField] string name = "Dayside";

        [Tooltip("Degrees the star's light on the planet and the moon has turned from straight in front of them: under "
            + "90 lights most of the face seen, 90 half of it, toward 180 only a thin crescent, the star behind them. "
            + "The light always comes from the star's side.")]
        [SerializeField, Range(0f, 180f)] float lightAngle = 40f;

        [Tooltip("How much of the star is up, from 0, set and hidden, to 1, full: its glow, its flare and its light on the Dart.")]
        [SerializeField, Range(0f, 1f)] float star = 1f;

        [Tooltip("The planet's light on the Dart's shaded side: the scene's fill light takes this color here.")]
        [SerializeField] Color fill = new Color(0.88f, 0.84f, 0.8f);

        public DodgeOrbitPoint()
        {
        }

        public DodgeOrbitPoint(string name, float lightAngle, float star, Color fill)
        {
            this.name = name;
            this.lightAngle = lightAngle;
            this.star = star;
            this.fill = fill;
        }

        public string Name => name;

        public float LightAngle => lightAngle;

        public float Star => star;

        public Color Fill => fill;
    }
}
