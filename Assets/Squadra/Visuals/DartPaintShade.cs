using System;
using Squadra.Simulation;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The shade a <see cref="DartLook"/> paints its hull in for one player's color from the palette, chosen by
    /// eye against the concept: the palette's colors are made to glow on the battlefield and read pale on a lit
    /// hull. The player's color is read from the palette when it is asked for, so a palette change carries over.
    /// </summary>
    [Serializable]
    public sealed class DartPaintShade
    {
        [Tooltip("The player whose palette color this shade paints.")]
        [SerializeField] Faction owner;

        [Tooltip("The hull's paint for that color.")]
        [ColorUsage(false)]
        [SerializeField] Color paint = Color.white;

        public DartPaintShade()
        {
        }

        public DartPaintShade(Faction owner, Color paint)
        {
            this.owner = owner;
            this.paint = paint;
        }

        public Faction Owner => owner;

        public Color Paint => paint;
    }
}
