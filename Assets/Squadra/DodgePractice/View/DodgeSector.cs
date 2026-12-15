using System;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// One stretch of space Dodge Practice flies through, an entry of <see cref="DodgeSectors"/>: its name, called out
    /// as the Dart jumps in, the planet and the moon that stand in it, both among the game's own world looks, the
    /// colors of its nebula over the shared space backdrop, and the color of the planet's light on the Dart's shaded side.
    /// </summary>
    [Serializable]
    public sealed class DodgeSector
    {
        [Tooltip("Its name, called out with the level as the Dart jumps in.")]
        [SerializeField] string name = "Sector";

        [Tooltip("A world's surface material: the planet in the top-right corner.")]
        [SerializeField] Material planet;

        [Tooltip("A moon's surface material: the small moon far off on the left.")]
        [SerializeField] Material moon;

        [Tooltip("The nebula's three colors, over the space backdrop's own map, and the void between them. Keep them "
            + "dark and clear of red, orange and gold, the threats' and the Orbs' colors.")]
        [SerializeField] Color nebulaA = new Color(0.137f, 0.165f, 0.42f);
        [SerializeField] Color nebulaB = new Color(0.29f, 0.137f, 0.439f);
        [SerializeField] Color nebulaC = new Color(0.071f, 0.349f, 0.42f);
        [SerializeField] Color voidColor = new Color(0.02f, 0.024f, 0.059f);

        [Tooltip("The planet's light on the Dart's shaded side: the scene's fill light takes this color in the sector.")]
        [SerializeField] Color shine = new Color(0.75f, 0.82f, 1f);

        public DodgeSector()
        {
        }

        public DodgeSector(string name, Material planet, Material moon, Color nebulaA, Color nebulaB, Color nebulaC, Color voidColor, Color shine)
        {
            this.shine = shine;
            this.name = name;
            this.planet = planet;
            this.moon = moon;
            this.nebulaA = nebulaA;
            this.nebulaB = nebulaB;
            this.nebulaC = nebulaC;
            this.voidColor = voidColor;
        }

        public string Name => name;

        public Material Planet => planet;

        public Material Moon => moon;

        public Color NebulaA => nebulaA;

        public Color NebulaB => nebulaB;

        public Color NebulaC => nebulaC;

        public Color VoidColor => voidColor;

        public Color Shine => shine;
    }
}
