using Squadra.Simulation;
using Squadra.Visuals;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// One of the player's Darts at the base that is seen from near: the close-up model, on the clock of whoever flies it, in
    /// the same paint as those drawn from far, which is made for the base's harsher light.
    /// </summary>
    static class CloseDart
    {
        /// <param name="hull">The hull's material at the base.</param>
        public static DartCloseUp Make(GameObject prefab, Material hull, Vector3 point, Quaternion turn, string name)
        {
            GameObject dart = Object.Instantiate(prefab, point, turn);
            dart.name = name;
            var model = dart.GetComponent<DartCloseUp>();
            model.Paint = Palette.Of(Faction.Blue);
            model.ShowThrust(new DartThrust(0, 0, 0), 0f);
            model.TakeClock();
            Material own = model.Look.Hull;
            foreach (Renderer part in dart.GetComponentsInChildren<Renderer>())
            {
                Material[] materials = part.sharedMaterials;
                if (System.Array.IndexOf(materials, own) < 0) continue;

                for (int i = 0; i < materials.Length; i++)
                    if (materials[i] == own) materials[i] = hull;
                part.sharedMaterials = materials;
            }

            return model;
        }
    }
}
