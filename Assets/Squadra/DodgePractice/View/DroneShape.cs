using System.Collections.Generic;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The placeholder shape of Dodge Practice's training drones, until a model is made for them: a gun platform
    /// with five barrels in a plus, one for each spot the Dart can be in, so every line a threat's shots fly along
    /// has a barrel. A faceted core (<see cref="Make"/>) carries the middle barrel, and four arms
    /// (<see cref="MakeArm"/>) hinged to it carry pods with the others: one above and one below the middle by the
    /// Dart's lift, one either side by its slide. Each arm folds back along the core on its hinge
    /// (<see cref="Hinge"/>), its barrel then pointing out to the side. Along the upright arms' faces runs the rail a
    /// bar leaves (<see cref="MakeRail"/>). Cooling fins ring each barrel behind its collar, and a band of trim rings
    /// each pod and the core: the core's and the arms' meshes draw their trim as a second submesh, for a second
    /// material. The barrels point along +Z with their mouths at Z = 0, everything else behind them, its top along
    /// +Y; flat shaded, every face its own, so the facets catch the light. Measured in the stage's units, the Dart
    /// being 1 long. Made when a run starts, never per frame.
    /// </summary>
    public static class DroneShape
    {
        /// <summary>How many barrels a drone has: the middle, above, below, right and left.</summary>
        public const int Barrels = 5;

        /// <summary>The radius of the lens in each barrel's mouth.</summary>
        public const float LensRadius = 0.034f;

        /// <summary>How far behind its barrel's mouth a lens's middle sits, so it bulges out of the mouth.</summary>
        public const float LensDepth = 0.01f;

        const int Sides = 8;
        const float BarrelRadius = 0.042f;
        const float CollarRadius = 0.056f;
        const float CollarLength = 0.06f;
        const float PodRadius = 0.085f;
        const float CoreRadius = 0.18f;
        const float ArmFrom = CoreRadius * 0.8f;
        const float HingeZ = -0.42f;
        const float FinRadius = 0.06f;
        const float FinThickness = 0.012f;
        const float TrimWidth = 0.035f;

        /// <summary>Where the running light on the core sits: on top of its front, where it tapers to the barrel.</summary>
        public static readonly Vector3 CoreLight = new Vector3(0f, 0.13f, -0.265f);

        /// <summary>
        /// The mouth of barrel <paramref name="index"/>, from the middle one: 0 the middle, 1 above, 2 below,
        /// 3 right and 4 left, the outer ones <paramref name="lift"/> up or down and <paramref name="slide"/> aside.
        /// </summary>
        public static Vector3 Barrel(int index, float lift, float slide)
        {
            switch (index)
            {
                case 1: return new Vector3(0f, lift, 0f);
                case 2: return new Vector3(0f, -lift, 0f);
                case 3: return new Vector3(slide, 0f, 0f);
                case 4: return new Vector3(-slide, 0f, 0f);
                default: return Vector3.zero;
            }
        }

        /// <summary>
        /// Where outer barrel <paramref name="index"/>'s arm is hinged to the core, and its turn there, open: the arm
        /// running out along its own +Y. Turned a further quarter back about its own X, it lies folded along the core.
        /// </summary>
        public static Pose Hinge(int index, float lift, float slide)
        {
            Vector3 mouth = Barrel(index, lift, slide);
            Vector3 way = new Vector3(mouth.x, mouth.y, 0f).normalized;
            return new Pose(way * ArmFrom + new Vector3(0f, 0f, HingeZ), Quaternion.LookRotation(Vector3.forward, way));
        }

        /// <summary>The mouth of an arm's barrel <paramref name="reach"/> out from the middle, in the arm's own space.</summary>
        public static Vector3 MouthOnArm(float reach)
        {
            return new Vector3(0f, reach - ArmFrom, -HingeZ);
        }

        /// <summary>
        /// Where the running light on an arm's pod sits, in the arm's own space: on the outer edge of its front, where
        /// it faces the Dart's way and so the camera, whichever lane the drone holds.
        /// </summary>
        public static Vector3 LightOnArm(float reach)
        {
            return new Vector3(0f, reach - ArmFrom + PodRadius * 0.72f, -0.245f - HingeZ);
        }

        /// <summary>The core, with the middle barrel and the fins round its tail, its trim the second submesh.</summary>
        public static Mesh Make()
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var trim = new List<int>();

            // The core, an octagon round tapering at both ends, the middle barrel out of its front.
            Prism(vertices, triangles, Vector2.zero, new[]
            {
                new Vector2(-0.9f, 0.1f), new Vector2(-0.8f, CoreRadius), new Vector2(-0.3f, CoreRadius),
                new Vector2(-0.22f, 0.1f),
            });
            Gun(vertices, triangles, Vector2.zero, -0.26f);
            Band(vertices, trim, Vector2.zero, -0.72f, CoreRadius);
            Band(vertices, trim, Vector2.zero, -0.4f, CoreRadius);

            // Four short fins round the core's tail, between the arms.
            for (int f = 0; f < 4; f++)
            {
                float angle = (45f + 90f * f) * Mathf.Deg2Rad;
                var out2 = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                Vector3 side = Vector3.Cross(out2, Vector3.forward);
                Slab(vertices, triangles, out2 * 0.15f + Vector3.forward * -0.55f, out2 * 0.32f + Vector3.forward * -0.86f,
                    out2 * 0.09f + Vector3.forward * -0.9f, side, 0.025f);
            }

            return Finish("Training Drone", vertices, triangles, trim, Vector3.zero);
        }

        /// <summary>
        /// An arm out from its hinge to a pod carrying a barrel <paramref name="reach"/> out from the middle, in the
        /// arm's own space.
        /// </summary>
        public static Mesh MakeArm(float reach)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var trim = new List<int>();
            float to = Mathf.Max(ArmFrom + 0.02f, reach - PodRadius * 0.8f);
            Box(vertices, triangles, new Vector3(0f, (ArmFrom + to) * 0.5f, HingeZ), new Vector3(0.065f, to - ArmFrom, 0.2f));

            var across = new Vector2(0f, reach);
            Prism(vertices, triangles, across, new[]
            {
                new Vector2(-0.6f, 0.05f), new Vector2(-0.52f, PodRadius), new Vector2(-0.27f, PodRadius),
                new Vector2(-0.21f, 0.06f),
            });
            Gun(vertices, triangles, across, -0.25f);
            Band(vertices, trim, across, -0.34f, PodRadius);
            return Finish("Training Drone Arm", vertices, triangles, trim, new Vector3(0f, ArmFrom, HingeZ));
        }

        /// <summary>
        /// The rail a bar leaves along an upright arm's face, from the hinge to the pod <paramref name="reach"/> out,
        /// in the arm's own space.
        /// </summary>
        public static Mesh MakeRail(float reach)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            float to = Mathf.Max(ArmFrom + 0.02f, reach - PodRadius);
            Box(vertices, triangles, new Vector3(0f, (ArmFrom + to) * 0.5f, -0.31f), new Vector3(0.035f, to - ArmFrom, 0.03f));
            return Finish("Training Drone Rail", vertices, triangles, null, new Vector3(0f, ArmFrom, HingeZ));
        }

        // A mesh of the vertices less <paramref name="origin"/>, so it turns about that point; its trim, if any, the
        // second submesh.
        static Mesh Finish(string name, List<Vector3> vertices, List<int> triangles, List<int> trim, Vector3 origin)
        {
            for (int i = 0; i < vertices.Count; i++)
                vertices[i] -= origin;

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.subMeshCount = trim != null ? 2 : 1;
            mesh.SetTriangles(triangles, 0);
            if (trim != null) mesh.SetTriangles(trim, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // A barrel from <paramref name="back"/> to its mouth at Z = 0, thickening into a collar at the mouth, with
        // three cooling fins round it behind the collar.
        static void Gun(List<Vector3> vertices, List<int> triangles, Vector2 across, float back)
        {
            Prism(vertices, triangles, across, new[]
            {
                new Vector2(back, BarrelRadius), new Vector2(-CollarLength, BarrelRadius),
                new Vector2(-CollarLength, CollarRadius), new Vector2(0f, CollarRadius),
            });

            for (int f = 0; f < 3; f++)
            {
                float z = -CollarLength - 0.03f - f * 0.035f;
                Prism(vertices, triangles, across, new[] { new Vector2(z - FinThickness, FinRadius), new Vector2(z, FinRadius) });
            }
        }

        // A band of trim a little proud of a round of the given radius, from <paramref name="back"/> forward.
        static void Band(List<Vector3> vertices, List<int> triangles, Vector2 across, float back, float radius)
        {
            float proud = radius * 1.04f;
            Prism(vertices, triangles, across, new[] { new Vector2(back, proud), new Vector2(back + TrimWidth, proud) });
        }

        // An octagon round along Z at <paramref name="across"/>, through rings of (Z, radius), capped at both ends.
        static void Prism(List<Vector3> vertices, List<int> triangles, Vector2 across, Vector2[] rings)
        {
            var inside = new Vector3(across.x, across.y, (rings[0].x + rings[rings.Length - 1].x) * 0.5f);
            for (int r = 0; r + 1 < rings.Length; r++)
            {
                // A step out at one Z faces back or forward; its inside lies on that side.
                Vector3 here = inside;
                if (Mathf.Approximately(rings[r].x, rings[r + 1].x))
                    here = new Vector3(across.x, across.y, rings[r].x + (rings[r + 1].y > rings[r].y ? 1f : -1f));
                for (int k = 0; k < Sides; k++)
                    Quad(vertices, triangles, Corner(across, rings[r], k), Corner(across, rings[r], k + 1),
                        Corner(across, rings[r + 1], k + 1), Corner(across, rings[r + 1], k), here);
            }

            Fan(vertices, triangles, across, rings[0], inside);
            Fan(vertices, triangles, across, rings[rings.Length - 1], inside);
        }

        // The k-th corner of an octagon ring, turned so its flats face up, down and aside.
        static Vector3 Corner(Vector2 across, Vector2 ring, int k)
        {
            float angle = (22.5f + 45f * (k % Sides)) * Mathf.Deg2Rad;
            return new Vector3(across.x + Mathf.Cos(angle) * ring.y, across.y + Mathf.Sin(angle) * ring.y, ring.x);
        }

        static void Fan(List<Vector3> vertices, List<int> triangles, Vector2 across, Vector2 ring, Vector3 inside)
        {
            var middle = new Vector3(across.x, across.y, ring.x);
            for (int k = 0; k < Sides; k++)
                Triangle(vertices, triangles, Corner(across, ring, k), Corner(across, ring, k + 1), middle, inside);
        }

        // A thin flat slab over the triangle root, tip, back, <paramref name="thickness"/> through along <paramref name="normal"/>.
        static void Slab(List<Vector3> vertices, List<int> triangles, Vector3 root, Vector3 tip, Vector3 back,
            Vector3 normal, float thickness)
        {
            Vector3 up = normal.normalized * (thickness * 0.5f);
            Vector3 inside = (root + tip + back) / 3f;
            Triangle(vertices, triangles, root + up, tip + up, back + up, inside);
            Triangle(vertices, triangles, root - up, tip - up, back - up, inside);
            Vector3[] corners = { root, tip, back };
            for (int e = 0; e < 3; e++)
            {
                Vector3 a = corners[e];
                Vector3 b = corners[(e + 1) % 3];
                Quad(vertices, triangles, a + up, b + up, b - up, a - up, inside);
            }
        }

        static void Box(List<Vector3> vertices, List<int> triangles, Vector3 middle, Vector3 size)
        {
            Vector3 h = size * 0.5f;
            for (int axis = 0; axis < 3; axis++)
            {
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    // The face across this axis on this side, its four corners going round it.
                    var corners = new Vector3[4];
                    for (int c = 0; c < 4; c++)
                    {
                        float u = c == 0 || c == 3 ? -1f : 1f;
                        float v = c < 2 ? -1f : 1f;
                        var p = new Vector3();
                        p[axis] = sign;
                        p[(axis + 1) % 3] = u;
                        p[(axis + 2) % 3] = v;
                        corners[c] = middle + Vector3.Scale(p, h);
                    }

                    Quad(vertices, triangles, corners[0], corners[1], corners[2], corners[3], middle);
                }
            }
        }

        static void Quad(List<Vector3> vertices, List<int> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside)
        {
            Triangle(vertices, triangles, a, b, c, inside);
            Triangle(vertices, triangles, a, c, d, inside);
        }

        // A triangle of its own three corners, wound to face away from <paramref name="inside"/>.
        static void Triangle(List<Vector3> vertices, List<int> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(normal, (a + b + c) / 3f - inside) < 0f)
            {
                Vector3 swap = b;
                b = c;
                c = swap;
            }

            int start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
        }
    }
}
