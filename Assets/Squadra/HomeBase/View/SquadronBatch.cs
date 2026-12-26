using Squadra.HomeBase;
using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// The Darts seen from far away at the base, drawn together from one mesh whose nose points along +Z and whose top
    /// points up. Add each one in every frame, then draw.
    /// </summary>
    sealed class SquadronBatch
    {
        readonly Mesh mesh;
        readonly RenderParams how;
        readonly Matrix4x4[] places;
        int count;

        /// <param name="material">It has to allow GPU instancing.</param>
        /// <param name="most">How many there can be at once.</param>
        /// <param name="shadows">Off for those that pass where nothing could catch their shadows.</param>
        public SquadronBatch(Mesh mesh, Material material, MaterialPropertyBlock paint, int most, Bounds within, bool shadows)
        {
            this.mesh = mesh;
            places = new Matrix4x4[most];
            how = new RenderParams(material)
            {
                matProps = paint,
                worldBounds = within,
                shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off,
                receiveShadows = shadows,
            };
        }

        public void Add(in SquadronDart dart)
        {
            if (dart.Shown && count < places.Length) places[count++] = PlaceOf(dart);
        }

        public void Draw()
        {
            if (count > 0) Graphics.RenderMeshInstanced(how, mesh, 0, places, count);
            count = 0;
        }

        /// <summary>Where a Dart is and how it lies, from its own space, nose along +Z and top along +Y, to the scene.</summary>
        public static Matrix4x4 PlaceOf(in SquadronDart dart)
        {
            var point = new Vector3(dart.Position.X, dart.Position.Y, dart.Position.Z);
            var turn = new Quaternion(dart.Attitude.X, dart.Attitude.Y, dart.Attitude.Z, dart.Attitude.W);
            return Matrix4x4.TRS(point, turn, Vector3.one * dart.Size);
        }
    }
}
