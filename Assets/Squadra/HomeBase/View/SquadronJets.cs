using Squadra.HomeBase;
using Squadra.Visuals;
using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// The short jets out of the nozzles of the Darts at the base. Which of the three fires how hard follows from the push,
    /// by the same layout of nozzles as in the close-up model and the battles. Only those that fire are drawn.
    /// </summary>
    sealed class SquadronJets
    {
        const float LeastPush = 0.04f;

        static readonly int EdgeColorId = Shader.PropertyToID("_EdgeColor");
        static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        static readonly int SeedId = Shader.PropertyToID("_Seed");
        // The jet's box points its gas along +X.
        static readonly Quaternion Upward = Quaternion.Euler(0f, 0f, 90f);
        static readonly Quaternion Downward = Quaternion.Euler(0f, 0f, -90f);

        readonly ThrusterLayout layout;
        readonly Vector3[] ports = new Vector3[ThrusterLayout.Count];
        readonly double[] thrusts = new double[ThrusterLayout.Count];
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Mesh box;
        readonly RenderParams how;
        readonly float reach;
        readonly float width;
        readonly float brightness;

        /// <param name="turn">From the close-up model's space to the one with the nose along +Z and the top along +Y.</param>
        /// <param name="reach">How long a jet is at full push; longer than close up, as it is seen from far away.</param>
        public SquadronJets(DartCloseUp model, Quaternion turn, Color owner, float reach, float width, float brightness, Bounds within)
        {
            layout = model.MakeLayout(ports);
            for (int i = 0; i < ports.Length; i++) ports[i] = turn * ports[i];
            this.reach = reach;
            this.width = width;
            this.brightness = brightness;
            box = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            block.SetVector(EdgeColorId, owner.linear);
            how = new RenderParams(model.Look.PositioningJet)
            {
                matProps = block,
                worldBounds = within,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
            };
        }

        /// <param name="seed">A number of its own for each Dart, so that no two flicker alike.</param>
        public void Draw(in SquadronDart dart, int seed)
        {
            if (layout == null || !dart.Shown || (dart.Lift == 0f && dart.Roll == 0f && dart.Pitch == 0f)) return;

            layout.Split(dart.Lift, dart.Roll, dart.Pitch, thrusts);
            Matrix4x4 place = SquadronBatch.PlaceOf(dart);
            for (int i = 0; i < thrusts.Length; i++)
            {
                float firing = Mathf.Abs((float)thrusts[i]);
                if (firing < LeastPush) continue;

                // A push toward the top streams out underneath.
                var size = new Vector3(reach * Mathf.Sqrt(firing), width, width);
                Matrix4x4 jet = place * Matrix4x4.TRS(ports[i], thrusts[i] > 0.0 ? Downward : Upward, size);
                block.SetFloat(IntensityId, brightness * firing);
                block.SetFloat(SeedId, seed * 1.37f + i * 0.71f);
                Graphics.RenderMesh(how, box, 0, jet);
            }
        }
    }
}
