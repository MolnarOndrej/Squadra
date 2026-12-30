using System.Runtime.InteropServices;
using Squadra.Warp;
using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// Draws the warps of any number of Darts together, each part of the look in one call for all of them. Whoever flies the
    /// Darts adds every one that warps in every frame and then draws; nothing is remembered from one frame to the next, so a
    /// warp can be shown at any moment. It draws the light only: whether the real hull is there is for its owner to follow
    /// (<see cref="WarpMoment.Hull"/>).
    /// </summary>
    public sealed class WarpEffects
    {
        // As WarpRecord in Warp.hlsl.
        [StructLayout(LayoutKind.Sequential)]
        struct Record
        {
            public Vector4 Place;
            public Vector4 Ahead;
            public Vector4 Top;
            public Vector4 Owner;
            public Vector4 State;
            public Vector4 Shares;
            public Vector4 Scale;
        }

        // Farther than any line of light reaches.
        static readonly Bounds Everywhere = new Bounds(Vector3.zero, Vector3.one * 4000f);

        static readonly int WarpsId = Shader.PropertyToID("_Warps");
        static readonly int FirstId = Shader.PropertyToID("_First");
        static readonly int CountsId = Shader.PropertyToID("_Counts");

        readonly WarpLook look;
        readonly int most;
        readonly Record[] records;
        readonly GraphicsBuffer buffer;
        readonly Mesh ribbons;
        readonly Mesh sparks;
        readonly Mesh quad;
        readonly Mesh shell;
        readonly MaterialPropertyBlock left = new MaterialPropertyBlock();
        readonly MaterialPropertyBlock hulls = new MaterialPropertyBlock();
        readonly WarpDetail detail;
        readonly int layer;
        int count;
        bool shared;

        /// <param name="most">How many Darts can warp at once.</param>
        /// <param name="layer">The layer it is drawn on.</param>
        public WarpEffects(WarpLook look, int most, WarpDetail detail, int layer)
        {
            this.look = look;
            this.most = most;
            this.detail = detail;
            this.layer = layer;
            // First what stays where each Dart jumped, then the one they share, then the hulls, which fly on.
            records = new Record[2 * most + 1];
            buffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, records.Length, Marshal.SizeOf<Record>());
            ribbons = WarpMeshes.Ribbons(detail.threads + detail.filaments + detail.rings + detail.cracks + 1, detail.segments);
            sparks = WarpMeshes.Quads(detail.grains + 1);
            quad = WarpMeshes.Quads(1);
            shell = WarpMeshes.Shell(72, 40);
            left.SetBuffer(WarpsId, buffer);
            left.SetVector(CountsId, new Vector4(detail.threads, detail.filaments, detail.rings, detail.cracks));
            hulls.SetBuffer(WarpsId, buffer);
        }

        /// <summary>Whether it can draw so many Darts of that look, so that it need not be made anew.</summary>
        public bool Fits(WarpLook asked, int darts, in WarpDetail finely, int on) =>
            asked == look && darts <= most && finely.Equals(detail) && on == layer;

        /// <summary>Adds a Dart's warp for this frame.</summary>
        /// <param name="jump">Where it is, or was, as it jumps: there the light stays.</param>
        /// <param name="hull">Where it is now.</param>
        /// <param name="owner">Its owner's color.</param>
        /// <param name="seed">A number of its own, so that no two warps look alike.</param>
        /// <param name="own">What it has of its own, less where the squadron shares a warp.</param>
        public void Add(in WarpPlace jump, in WarpPlace hull, in WarpMoment moment, Color owner, int seed, in WarpShare own)
        {
            if (count >= most || !moment.Shown || jump.Length <= 0f) return;

            records[count] = Of(jump, moment, owner, seed, 1f, own, 1f);
            records[most + 1 + count] = Of(hull, moment, owner, seed, 1f, own, 1f);
            count++;
        }

        /// <summary>
        /// What a squadron shares, for this frame: the threads that gather, the bow wave, the bent space, the first flash and
        /// its ripple. <paramref name="place"/> is the middle of the formation and as long as all of it.
        /// </summary>
        /// <param name="dart">The length of one of its Darts.</param>
        public void Share(in WarpPlace place, float dart, in WarpMoment moment, Color owner, int seed, float strength)
        {
            shared = moment.Shown && place.Length > 0f && strength > 0f;
            if (shared) records[most] = Of(place, moment, owner, seed, strength, WarpShare.Squadron, dart / place.Length);
        }

        /// <summary>Draws what was added and forgets it.</summary>
        public void Draw()
        {
            if (count > 0 || shared)
            {
                // The shared one follows right after the last of the others.
                if (shared) records[count] = records[most];
                int waves = shared ? count + 1 : count;
                buffer.SetData(records, 0, 0, waves);
                buffer.SetData(records, most + 1, most + 1, count);
                left.SetInteger(FirstId, 0);
                hulls.SetInteger(FirstId, most + 1);
                Draw(look.Lens, left, quad, waves);
                Draw(look.Hull, hulls, look.HullMesh, count);
                Draw(look.Echo, left, look.HullMesh, count);
                Draw(look.Rift, left, quad, count);
                Draw(look.Bow, left, shell, waves);
                Draw(look.Threads, left, ribbons, waves);
                Draw(look.Sparks, left, sparks, waves);
            }

            count = 0;
            shared = false;
        }

        void Draw(Material material, MaterialPropertyBlock block, Mesh mesh, int instances)
        {
            if (instances == 0) return;

            var how = new RenderParams(material)
            {
                matProps = block,
                worldBounds = Everywhere,
                layer = layer,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
            };
            Graphics.RenderMeshPrimitives(how, mesh, 0, instances);
        }

        static Record Of(in WarpPlace place, in WarpMoment moment, Color owner, int seed, float strength,
            in WarpShare share, float dart)
        {
            Vector3 ahead = place.Lies * Vector3.forward;
            Vector3 top = place.Lies * Vector3.up;
            Color light = owner.linear;
            return new Record
            {
                Place = new Vector4(place.Middle.x, place.Middle.y, place.Middle.z, place.Length),
                Ahead = new Vector4(ahead.x, ahead.y, ahead.z, (float)moment.Since),
                // The golden ratio spreads the numbers evenly however many there are.
                Top = new Vector4(top.x, top.y, top.z, Mathf.Repeat(seed * 0.618034f + 0.137f, 1f)),
                Owner = new Vector4(light.r, light.g, light.b, moment.Way == WarpWay.Arriving ? 1f : 0f),
                State = new Vector4(moment.Gather, moment.Hush, moment.Light, strength),
                Shares = new Vector4(share.Bow, share.Threads, share.Trail, share.Flash),
                Scale = new Vector4(dart, 0f, 0f, 0f),
            };
        }

        /// <summary>Frees the meshes and the buffer, which would outlive the scene.</summary>
        public void Destroy()
        {
            buffer.Dispose();
            Free(ribbons);
            Free(sparks);
            Free(quad);
            Free(shell);
        }

        static void Free(Mesh mesh)
        {
            if (Application.isPlaying) Object.Destroy(mesh);
            else Object.DestroyImmediate(mesh);
        }
    }
}
