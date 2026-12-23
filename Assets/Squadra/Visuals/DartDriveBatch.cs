using System.Collections.Generic;
using Squadra.Visuals;
using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>One transparent mesh for the drive, hot bell and positioning jets of a flight plane.
    /// Use the same origin, pose and linear paint as the bodies. The camera looks along +Z.</summary>
    public sealed class DartDriveBatch
    {
        // Identifies the profile in DartDrive.shader without a separate material or draw.
        enum Profile { Burn, Heat, Jet }

        readonly Mesh mesh;
        readonly DartLook look;
        readonly ThrusterLayout layout;
        readonly Vector3[] ports = new Vector3[ThrusterLayout.Count];
        readonly double[] forces = new double[ThrusterLayout.Count];
        readonly List<Vector3> vertices = new List<Vector3>(1024);
        readonly List<Vector4> coordinates = new List<Vector4>(1024);
        readonly List<Color> colors = new List<Color>(1024);
        readonly List<int> indices = new List<int>(1536);

        public DartDriveBatch(MeshFilter filter, DartLook look)
        {
            this.look = look;
            layout = look.CloseUpModel.GetComponent<DartCloseUp>().MakeLayout(ports);
            mesh = new Mesh { name = "Dart drives", hideFlags = HideFlags.DontSave, indexFormat = IndexFormat.UInt32 };
            mesh.MarkDynamic();
            filter.sharedMesh = mesh;
        }

        // A cold fleet can light every port at once. Grow while planning, before
        // the first frame of a braking burn or a reversal of the positioning jets.
        internal void Reserve(int bodies)
        {
            int quads = bodies * (2 + ThrusterLayout.Count);
            if (vertices.Capacity >= quads * 4) return;
            vertices.Capacity = quads * 4;
            coordinates.Capacity = quads * 4;
            colors.Capacity = quads * 4;
            indices.Capacity = quads * 6;
        }

        public void Begin()
        {
            vertices.Clear();
            coordinates.Clear();
            colors.Clear();
        }

        public void Add(Vector2 center, Quaternion rotation, float size, Color paint, DartThrust thrust, float heat)
        {
            if (size <= 0f || paint.a <= 0f) return;
            Vector3 top = rotation * Vector3.back;
            Vector3 aft = rotation * Vector3.left;
            if (heat > 0f || thrust.Main > 0)
            {
                DartEngineLook burn = look.Engine(EngineState.Pushing);
                // The relief's engine band spans x = -.473 to -.460 at height .020.
                Vector3 bell = (Vector3)center + size * (.466f * aft + .022f * (top.z > 0f ? -top : top));
                if (heat > 0f)
                    Glow(bell, aft, 0f, .082f * size, paint, heat * burn.NozzleGlow, Profile.Heat);
                if (thrust.Main > 0)
                {
                    float power = Mathf.Sqrt((float)thrust.Main);
                    Glow(bell, aft, size * look.BurnReach * power, .098f * size * burn.PlumeWidth, paint,
                        power * burn.PlumeBrightness, Profile.Burn);
                }
            }

            if (layout == null || (thrust.Lift == 0 && thrust.Roll == 0 && thrust.Pitch == 0)) return;
            layout.Split(thrust.Lift, thrust.Roll, thrust.Pitch, forces);
            for (int i = 0; i < ports.Length; i++)
            {
                float force = (float)forces[i];
                float power = Mathf.Abs(force);
                if (power < .001f) continue;
                // Positive lift exhausts underneath. Start outside the thin relief on the firing
                // side, so depth testing hides the far jet until it clears the hull.
                Vector3 jet = force > 0f ? -top : top;
                Vector3 port = ports[i];
                port.z = 0f;
                Vector3 root = (Vector3)center + size * (rotation * port + .025f * jet);
                float scale = size * look.BattlefieldPuffScale;
                Glow(root, jet, scale * look.ManeuverReach * Mathf.Sqrt(power), .035f * scale, paint,
                    power * look.ManeuverBrightness * .55f, Profile.Jet);
            }
        }

        // Screen-facing strip, with a round cap when seen down the jet. Keep the end's
        // actual depth so a lower ship's plume cannot shine through an upper hull.
        void Glow(Vector3 root, Vector3 axis, float reach, float radius, Color paint, float intensity, Profile profile)
        {
            if (radius <= 0f || intensity <= 0f || (profile != Profile.Heat && reach <= 0f)) return;
            Vector2 projection = axis;
            float length = projection.magnitude;
            Vector3 along = length > .0001f ? (Vector3)(projection / length) : Vector3.right;
            Vector3 across = new Vector3(-along.y, along.x, 0f) * radius;
            Vector3 start = root - along * radius;
            Vector3 end = root + axis * reach + along * radius;
            float span = length * reach / radius;
            paint.a *= Mathf.Min(intensity, 4f);
            int first = vertices.Count;
            if (indices.Count <= first / 4 * 6)
            {
                indices.Add(first);
                indices.Add(first + 1);
                indices.Add(first + 2);
                indices.Add(first);
                indices.Add(first + 2);
                indices.Add(first + 3);
            }

            vertices.Add(start - across);
            vertices.Add(start + across);
            vertices.Add(end + across);
            vertices.Add(end - across);
            coordinates.Add(new Vector4(-1, -1, span, (float)profile));
            coordinates.Add(new Vector4(-1, 1, span, (float)profile));
            coordinates.Add(new Vector4(span + 1, 1, span, (float)profile));
            coordinates.Add(new Vector4(span + 1, -1, span, (float)profile));
            for (int i = 0; i < 4; i++) colors.Add(paint);
        }

        public void End()
        {
            mesh.Clear();
            if (vertices.Count == 0) return;
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, coordinates);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0, vertices.Count / 4 * 6, 0, false);
        }

        public void Dispose()
        {
            if (Application.isPlaying) Object.Destroy(mesh);
            else Object.DestroyImmediate(mesh);
        }
    }
}
