using UnityEngine;

namespace Squadra
{
    /// <summary>One height of opaque reliefs. Keep a combined mesh for edit previews and non-instancing hardware.</summary>
    public sealed class DartBatch
    {
        const int MostVertices = 1 << 19;
        bool warnedFull;
        readonly Mesh mesh;
        readonly MeshRenderer renderer;
        readonly DartInstances instances;
        bool instanced;
        Mesh source;
        int limit;
        Vector3[] shapeVertices;
        Vector3[] shapeNormals;
        Vector2[] shapeUvs;
        int[] shapeTriangles;

        int capacity;
        int drawn;
        Vector3[] vertices;
        Vector3[] normals;
        Vector2[] uvs;
        Color[] colors;
        Vector4[] weapons;
        int[] triangles;

        /// <summary>Draws into <paramref name="filter"/>'s mesh with <paramref name="target"/>.</summary>
        public DartBatch(MeshFilter filter, MeshRenderer target, bool allowInstancing = false)
        {
            mesh = new Mesh
            {
                name = "Darts",
                hideFlags = HideFlags.DontSave,
                indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, // a detailed mesh outgrows 16-bit indices
            };
            mesh.MarkDynamic();
            filter.sharedMesh = mesh;
            renderer = target;
            if (allowInstancing && SystemInfo.supportsInstancing) instances = new DartInstances(renderer);
        }

        internal static int Limit(Mesh shape) => MostVertices / shape.vertexCount;

        internal void Prepare(int count) => instances?.Reserve(count);

        public void Begin(Mesh shape, Material material)
        {
            drawn = 0;
            if (renderer.sharedMaterial != material) renderer.sharedMaterial = material;
            bool useInstances = instances != null && material.enableInstancing;
            if (source != shape || useInstances != instanced)
            {
                source = shape;
                limit = Limit(shape);
                capacity = 0;
                warnedFull = false;
                instanced = useInstances;
                if (instanced)
                {
                    mesh.Clear();
                    instances.Begin(shape, material);
                    return;
                }
                instances?.Clear();
                shapeVertices = shape.vertices;
                shapeNormals = shape.normals;
                shapeUvs = shape.uv;
                shapeTriangles = shape.triangles;
                // The exported model faces -X with its top along +Z.
                Quaternion level = Quaternion.AngleAxis(180f, Vector3.up);
                for (int i = 0; i < shapeVertices.Length; i++)
                {
                    shapeVertices[i] = level * shapeVertices[i];
                    shapeNormals[i] = level * shapeNormals[i];
                }
            }
            if (instanced) instances.Begin(shape, material);
        }

        public void Add(Vector2 center, float heading, float size, Color paint)
        {
            Add(center, Quaternion.AngleAxis(heading * Mathf.Rad2Deg, Vector3.forward), size, paint);
        }

        public bool Add(Vector2 center, Quaternion rotation, float size, Color paint, Vector4 weapon = default)
        {
            if (size <= 0f || paint.a <= 0f) return false;
            if (drawn >= limit)
            {
                if (!warnedFull)
                    Debug.LogWarning("Squadra: too many Darts on one plane. Lower the visible limits.", renderer);
                warnedFull = true;
                return false;
            }
            // Mirror the finished surface on the underside during a tail-first burn.
            Matrix4x4 pose = Matrix4x4.Rotate(rotation);
            if (instanced)
            {
                instances.Add(drawn++, center, rotation, size, pose.m22 < 0f, paint, weapon);
                return true;
            }
            if (drawn == capacity) Reserve(drawn + 1);
            if (pose.m22 < 0f) pose.SetColumn(2, -pose.GetColumn(2));
            int first = drawn++ * shapeVertices.Length;
            for (int i = 0; i < shapeVertices.Length; i++)
            {
                vertices[first + i] = (Vector3)center + pose.MultiplyVector(shapeVertices[i]) * size;
                normals[first + i] = pose.MultiplyVector(shapeNormals[i]);
                colors[first + i] = paint;
                // The shader sees world positions on this path. Select the charged side
                // while the sign of the model's lateral coordinate is still available.
                Vector4 light = weapon;
                if (shapeVertices[i].y < 0f)
                    light = new Vector4(-weapon.x, -weapon.y, -weapon.z, weapon.w);
                weapons[first + i] = light;
            }
            return true;
        }

        public void End()
        {
            if (instanced)
            {
                instances.End(drawn);
                return;
            }
            mesh.Clear();
            if (drawn == 0) return;
            int count = drawn * shapeVertices.Length;
            mesh.SetVertices(vertices, 0, count);
            mesh.SetNormals(normals, 0, count);
            mesh.SetUVs(0, uvs, 0, count);
            mesh.SetUVs(1, weapons, 0, count);
            mesh.SetColors(colors, 0, count);
            mesh.SetTriangles(triangles, 0, drawn * shapeTriangles.Length, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(1000f, 1000f, 10f));
        }

        public void Clear()
        {
            instances?.Clear();
            mesh.Clear();
        }

        public void Dispose()
        {
            instances?.Dispose();
            if (Application.isPlaying) Object.Destroy(mesh);
            else Object.DestroyImmediate(mesh);
        }

        // Makes the buffers hold at least this many Darts of the current shape.
        void Reserve(int bodies)
        {
            int perBody = shapeVertices.Length;
            capacity = Mathf.Min(limit, Mathf.Max(bodies, Mathf.Max(capacity * 2, 64)));
            int count = capacity * perBody;
            System.Array.Resize(ref vertices, count);
            System.Array.Resize(ref normals, count);
            uvs = new Vector2[count];
            System.Array.Resize(ref colors, count);
            System.Array.Resize(ref weapons, count);
            triangles = new int[capacity * shapeTriangles.Length];
            for (int b = 0; b < capacity; b++)
            {
                System.Array.Copy(shapeUvs, 0, uvs, b * perBody, perBody);
                int first = b * shapeTriangles.Length;
                for (int i = 0; i < shapeTriangles.Length; i++)
                    triangles[first + i] = b * perBody + shapeTriangles[i];
            }
        }
    }
}
