using Squadra.HomeBase;
using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// The position lights of the Darts that fly near the base: one at the nose and one at each wing's tip, steady, so that
    /// from far away one sees how they lie and that they are three points of one Dart. <c>SquadronLights.shader</c> puts them
    /// there and turns them to the camera. Add each Dart in every frame, then draw.
    /// </summary>
    sealed class SquadronLights
    {
        const int Lamps = 3;

        readonly Mesh quads;
        readonly RenderParams how;
        readonly Matrix4x4[] places;
        int count;

        /// <param name="material">It has to allow GPU instancing.</param>
        /// <param name="most">How many Darts there can be at once.</param>
        public SquadronLights(Material material, int most, Bounds within)
        {
            quads = NumberedQuads.Make("Squadron Lights", Lamps, within);
            places = new Matrix4x4[most];
            how = new RenderParams(material)
            {
                worldBounds = within,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
            };
        }

        public void Add(in SquadronDart dart)
        {
            if (dart.Shown && count < places.Length) places[count++] = SquadronBatch.PlaceOf(dart);
        }

        /// <summary>A Dart at <paramref name="point"/> that <paramref name="lies"/> with its nose along +Z and its top along +Y.</summary>
        public void Add(Vector3 point, Quaternion lies, float size)
        {
            if (size > 0f && count < places.Length) places[count++] = Matrix4x4.TRS(point, lies, Vector3.one * size);
        }

        public void Draw()
        {
            if (count > 0) Graphics.RenderMeshInstanced(how, quads, 0, places, count);
            count = 0;
        }

        /// <summary>Destroys the mesh, which would outlive the scene.</summary>
        public void Destroy() => Object.Destroy(quads);
    }
}
