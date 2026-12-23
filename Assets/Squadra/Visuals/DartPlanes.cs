using Squadra.Visuals;
using UnityEngine;

namespace Squadra
{
    /// <summary>The live fleet layer and the edit preview use identical depth, lighting and propulsion.</summary>
    sealed class DartPlanes
    {
        // Opaque reliefs write depth. Transparent shots, shockwaves, counts and HUD must clear them.
        public const float EffectDepth = -0.65f;
        public const float LabelDepth = -0.8f;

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

        public DartPlanes(Transform parent, int order, int layer = 0)
        {
            upper = new Plane(parent, -0.45f, order, layer);
            lower = new Plane(parent, -0.30f, order, layer);
        }

        public void Reserve(DartLook look, int count)
        {
            int capacity = Mathf.Min(Mathf.NextPowerOfTwo(count), DartBatch.Limit(look.BattlefieldModel));
            upper.Reserve(look, capacity);
            lower.Reserve(look, capacity);
        }

        public void Begin(FleetStyle style)
        {
            upper.Begin(style.Look);
            lower.Begin(style.Look);
        }

        public void Add(Vector2 point, float heading, float size, Color paint, bool low, float heat = 0f)
        {
            Add(point, Quaternion.AngleAxis(heading * Mathf.Rad2Deg, Vector3.forward), size, paint, low, default, heat);
        }

        public void Add(Vector2 point, Quaternion pose, float size, Color paint, bool low, DartThrust thrust, float heat, Vector4 weapon = default)
        {
            (low ? lower : upper).Add(point, pose, size, paint, thrust, heat, weapon);
        }

        public void End()
        {
            upper.End();
            lower.End();
        }

        public void Clear()
        {
            upper.Clear();
            lower.Clear();
        }

        public void Dispose()
        {
            upper.Dispose();
            lower.Dispose();
        }
    }
}
