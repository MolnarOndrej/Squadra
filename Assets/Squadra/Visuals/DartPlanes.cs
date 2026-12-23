using Squadra.Visuals;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The live fleet layer and the edit preview use identical depth, lighting and propulsion. Darts beyond
    /// their world are drawn over its planetary rings and hidden by the globe itself, up to its very edge: a
    /// <see cref="GlobeMask"/> stands between them. A rock has no round edge to mask with, nor rings, so its own
    /// surface is drawn over them instead.
    /// </summary>
    sealed class DartPlanes
    {
        // Opaque reliefs write depth. Transparent shots, shockwaves, counts and HUD must clear them.
        public const float EffectDepth = -0.65f;
        public const float LabelDepth = -0.8f;

        // Instanced hulls always sort at order 0. Globes are drawn before the far ones, rocks after them and
        // their drives.
        public const int GlobeOrder = -1;
        public const int RockOrder = 2;
        const int MaskOrder = -2;
        const int FarOrder = 1;
        const float MaskDepth = 0.02f; // just beyond the surfaces, which it must not hide

        sealed class Plane
        {
            readonly DartBatch hulls;
            readonly MeshFilter filter;
            readonly MeshRenderer renderer;
            DartLook look;
            DartDriveBatch drives;

            public Plane(Transform parent, float depth, int order, int layer)
            {
                MeshRenderer bodies = Make(parent, "Dart Bodies", depth, order, layer);
                hulls = new DartBatch(bodies.gameObject.AddComponent<MeshFilter>(), bodies, Application.isPlaying);
                renderer = Make(bodies.transform, "Dart Drives", 0f, order, layer);
                filter = renderer.gameObject.AddComponent<MeshFilter>();
            }

            void Configure(DartLook next)
            {
                if (look != next)
                {
                    drives?.Dispose();
                    look = next;
                    drives = new DartDriveBatch(filter, look);
                }
                if (renderer.sharedMaterial != look.BattlefieldDrive) renderer.sharedMaterial = look.BattlefieldDrive;
            }

            public void Reserve(DartLook next, int count)
            {
                Configure(next);
                hulls.Prepare(count);
                drives.Reserve(count);
            }

            public void Begin(DartLook next)
            {
                Configure(next);
                hulls.Begin(look.BattlefieldModel, look.BattlefieldHull);
                drives.Begin();
            }

            public void Add(Vector2 point, Quaternion pose, float size, Color paint, DartThrust thrust, float heat, Vector4 weapon = default)
            {
                if (hulls.Add(point, pose, size, paint, weapon))
                    drives.Add(point, pose, size, paint, thrust, heat);
            }

            public void End()
            {
                hulls.End();
                drives?.End();
            }

            public void Clear()
            {
                hulls.Clear();
                drives?.Begin();
                drives?.End();
            }

            public void Dispose()
            {
                hulls.Dispose();
                drives?.Dispose();
            }
        }

        readonly Plane upper;
        readonly Plane lower;
        readonly Plane farUpper;
        readonly Plane farLower;
        readonly GlobeMask globes;

        public DartPlanes(Transform parent, int order, int layer = 0)
        {
            upper = new Plane(parent, -0.45f, order, layer);
            lower = new Plane(parent, -0.30f, order, layer);
            farUpper = new Plane(parent, 0.30f, FarOrder, layer);
            farLower = new Plane(parent, 0.45f, FarOrder, layer);
            MeshRenderer mask = Make(parent, "Globe Mask", MaskDepth, MaskOrder, layer);
            globes = new GlobeMask(mask.gameObject.AddComponent<MeshFilter>(), mask);
        }

        static MeshRenderer Make(Transform parent, string name, float depth, int order, int layer)
        {
            var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.forward * depth;
            var target = go.AddComponent<MeshRenderer>();
            target.sortingLayerID = layer;
            target.sortingOrder = order;
            target.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            target.receiveShadows = false;
            return target;
        }

        public void Reserve(DartLook look, int count)
        {
            int capacity = Mathf.Min(Mathf.NextPowerOfTwo(count), DartBatch.Limit(look.BattlefieldModel));
            upper.Reserve(look, capacity);
            lower.Reserve(look, capacity);
            // Only parked Darts go behind a world, one side of the two there is room for.
            farUpper.Reserve(look, capacity / 2);
            farLower.Reserve(look, capacity / 2);
        }

        public void Begin(FleetStyle style)
        {
            upper.Begin(style.Look);
            lower.Begin(style.Look);
            farUpper.Begin(style.Look);
            farLower.Begin(style.Look);
            globes.Begin(style.GlobeMask);
        }

        /// <summary>Hides what is drawn behind a globe in this frame.</summary>
        public void HideBehind(Vector2 center, float radius) => globes.Add(center, radius);

        /// <summary>Draws one Dart at one of the two heights, on this side of its world or <paramref name="behind"/> it.</summary>
        public void Add(Vector2 point, Quaternion pose, float size, Color paint, bool low, bool behind, DartThrust thrust,
            float heat, Vector4 weapon = default)
        {
            Plane plane = behind ? low ? farLower : farUpper : low ? lower : upper;
            plane.Add(point, pose, size, paint, thrust, heat, weapon);
        }

        public void End()
        {
            upper.End();
            lower.End();
            farUpper.End();
            farLower.End();
            globes.End();
        }

        public void Clear()
        {
            upper.Clear();
            lower.Clear();
            farUpper.Clear();
            farLower.Clear();
            globes.Clear();
        }

        public void Dispose()
        {
            upper.Dispose();
            lower.Dispose();
            farUpper.Dispose();
            farLower.Dispose();
            globes.Dispose();
        }
    }
}
