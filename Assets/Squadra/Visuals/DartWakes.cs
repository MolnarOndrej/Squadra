using System.Collections.Generic;
using System.Runtime.InteropServices;
using Squadra.Visuals;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// The exhaust that hangs for a moment where a burning main drive has been: one soft ribbon a Dart, from its nozzle
    /// back along the very way the nozzle flew. <see cref="WakeStrength"/> says how much of it there is.
    ///
    /// A Dart holds its wake by a number, 0 while it has none. Whoever takes the Dart over takes the number along, so the
    /// wake goes on; once the Dart is gone, the wake is released and fades where it is. All wakes are drawn at once, with
    /// the drives' own material, beyond the hulls: a wake never lies over a ship.
    /// </summary>
    sealed class DartWakes
    {
        // The nozzle's place is kept this often. Between two of these a Dart in its tightest turn strays from the
        // straight line by less than a pixel in the closest view.
        const float KeepEvery = 0.04f;

        // As many places as a wake lasts for, one more beyond its end to cut it off in between, and one to spare.
        const int Kept = 8;
        const int Points = Kept + 1;
        const int Corners = 2 * Points;
        const int Indices = 6 * (Points - 1);

        // Half the width at the nozzle, in Dart lengths. The bell itself is 0.08 wide to either side. The gas spreads
        // a little at first; toward its end the ribbon narrows, but it is gone before it would look like a line.
        const float HalfWidth = 0.1f;
        const float Spreads = 0.25f;
        const float Narrows = 0.5f;

        // Below the bloom's threshold: only the flame itself glows, the wake stays soft.
        const float Brightness = 0.55f;

        // The profile in DartDrive.shader, after those of DartDriveBatch.
        const float Profile = 3f;

        // Just beyond both heights of hulls on this side of a world and on the far side. A banked wing reaches 0.06
        // beyond the height it flies at.
        const float NearDepth = -0.22f;
        const float FarDepth = 0.52f;

        // Whoever moves further in one step was put somewhere else, as by an edit in the Sandbox.
        const float Leap = 0.25f;
        const float FastestFlight = 4f;

        // Points closer than this give a ribbon no direction.
        const float Closest = 0.004f;

        const float Unseen = 0.004f;

        const MeshUpdateFlags Quietly = MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds
            | MeshUpdateFlags.DontResetBoneBounds | MeshUpdateFlags.DontNotifyMeshUsers;

        static readonly Bounds everywhere = new Bounds(Vector3.zero, new Vector3(1000f, 1000f, 10f));

        /// <summary>What a Dart does in this frame.</summary>
        struct Drive
        {
            public Vector2 Center;
            public Quaternion Pose;
            public float Size;
            public float Main;
            public Color Paint;
            public bool Behind;
            public bool Seen;
        }

        struct Wake
        {
            public Vector2 Nozzle;
            public float HalfWidth;
            public Color32 Paint;
            public WakeStrength Strength;
            public int Newest;
            public int Count;
            public bool Behind;
            public bool Held; // by a Dart, whose nozzle it hangs on
        }

        /// <summary>Where the nozzle was some time ago, and how strong the wake was as it left there.</summary>
        struct Piece
        {
            public Vector2 Place;
            public float Age;
            public float Strength;
            public bool Behind;
        }

        // In the order of the mesh's vertex attributes.
        [StructLayout(LayoutKind.Sequential)]
        struct Corner
        {
            public Vector3 Place;
            public Color32 Paint;
            public Vector4 Jet;
        }

        struct Fading
        {
            public int Wake;
            public float Left;
        }

        /// <summary>The wakes on one side of the worlds, in one mesh.</summary>
        sealed class Ribbons
        {
            static readonly VertexAttributeDescriptor[] layout =
            {
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4),
            };

            readonly Mesh mesh;
            readonly MeshRenderer renderer;
            public NativeArray<Corner> Vertices;

            public Ribbons(Transform parent, string name, int order, int layer)
            {
                var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(parent, false);
                mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
                mesh.MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                renderer = go.AddComponent<MeshRenderer>();
                renderer.sortingLayerID = layer;
                renderer.sortingOrder = order;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.enabled = false;
            }

            // Every wake has the same number of corners, a short one its last ones in the same place, so that the
            // indices stay as they are.
            public void Reserve(int wakes)
            {
                if (Vertices.IsCreated) Vertices.Dispose();
                Vertices = new NativeArray<Corner>(wakes * Corners, Allocator.Persistent);
                var indices = new NativeArray<int>(wakes * Indices, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
                for (int w = 0, i = 0; w < wakes; w++)
                {
                    for (int p = 0; p < Points - 1; p++)
                    {
                        int first = w * Corners + 2 * p;
                        indices[i++] = first;
                        indices[i++] = first + 1;
                        indices[i++] = first + 3;
                        indices[i++] = first;
                        indices[i++] = first + 3;
                        indices[i++] = first + 2;
                    }
                }
                mesh.SetVertexBufferParams(Vertices.Length, layout);
                mesh.SetIndexBufferParams(indices.Length, IndexFormat.UInt32);
                mesh.SetIndexBufferData(indices, 0, 0, indices.Length, Quietly);
                mesh.subMeshCount = 1;
                mesh.bounds = everywhere;
                indices.Dispose();
                Hide();
            }

            public void Dress(Material material)
            {
                if (renderer.sharedMaterial != material) renderer.sharedMaterial = material;
            }

            public void Show(int wakes)
            {
                if (wakes == 0)
                {
                    Hide();
                    return;
                }
                mesh.SetVertexBufferData(Vertices, 0, 0, wakes * Corners, 0, Quietly);
                mesh.SetSubMesh(0, new SubMeshDescriptor(0, wakes * Indices)
                {
                    bounds = everywhere,
                    firstVertex = 0,
                    vertexCount = wakes * Corners
                }, Quietly);
                if (!renderer.enabled) renderer.enabled = true;
            }

            public void Hide()
            {
                if (renderer.enabled) renderer.enabled = false;
            }

            public void Dispose()
            {
                if (Vertices.IsCreated) Vertices.Dispose();
                if (Application.isPlaying) Object.Destroy(mesh);
                else Object.DestroyImmediate(mesh);
            }
        }

        readonly Ribbons near;
        readonly Ribbons far;
        readonly List<Fading> fading = new List<Fading>(256);
        NativeArray<Drive> drives;
        NativeArray<Wake> wakes;
        NativeArray<Piece> pieces;
        NativeArray<int> drawn;
        int[] free = System.Array.Empty<int>(); // the numbers given back, and how many of them there are
        int unused;
        int used; // the highest number given out so far
        float seconds;

        public DartWakes(Transform parent, int order, int layer = 0)
        {
            near = new Ribbons(parent, "Dart Wakes", order, layer);
            // Drawn before the rocks, which cover what is behind them. A globe's mask hides it by depth.
            far = new Ribbons(parent, "Far Dart Wakes", DartPlanes.RockOrder - 1, layer);
            drawn = new NativeArray<int>(2, Allocator.Persistent);
            Grow(256);
        }

        /// <summary>Makes room for the wakes of so many Darts ahead of time, instead of in the middle of a fight.</summary>
        public void Reserve(int darts)
        {
            if (darts >= wakes.Length) Grow(Mathf.NextPowerOfTwo(darts + 1));
        }

        void Grow(int size)
        {
            Grow(ref drives, size);
            Grow(ref wakes, size);
            Grow(ref pieces, size * Kept);
            System.Array.Resize(ref free, size);
            fading.Capacity = Mathf.Max(fading.Capacity, size);
            near.Reserve(size);
            far.Reserve(size);
        }

        static void Grow<T>(ref NativeArray<T> array, int size) where T : struct
        {
            var larger = new NativeArray<T>(size, Allocator.Persistent);
            if (array.IsCreated)
            {
                NativeArray<T>.Copy(array, larger, array.Length);
                array.Dispose();
            }
            array = larger;
        }

        /// <summary>With no time passing, as under the pause menu, the same wakes are drawn again.</summary>
        public void Begin(DartLook look, float deltaTime)
        {
            near.Dress(look.BattlefieldDrive);
            far.Dress(look.BattlefieldDrive);
            seconds = deltaTime;
            for (int i = fading.Count - 1; i >= 0; i--)
            {
                Fading wake = fading[i];
                wake.Left -= deltaTime;
                fading[i] = wake;
                if (wake.Left > 0f) continue;
                wakes[wake.Wake] = default;
                free[unused++] = wake.Wake;
                fading[i] = fading[fading.Count - 1];
                fading.RemoveAt(fading.Count - 1);
            }
        }

        /// <summary>
        /// Goes on with the wake of a Dart as it is drawn in this frame. It gets one, and its number, the first time its
        /// main drive pushes. Call it in every frame from then on, also while the drive is off.
        /// </summary>
        /// <param name="paint">Its owner's color, linear.</param>
        public void Trail(ref int wake, Vector2 center, Quaternion pose, float size, Color paint, double main, bool behind)
        {
            if (wake == 0)
            {
                if (main <= WakeStrength.LeastDrive) return;
                wake = Rent();
            }
            // Every Dart comes by here in every frame: written in place, and what can wait is left to the compiled job.
            ref Drive drive = ref drives.AsSpan()[wake];
            drive.Center = center;
            drive.Pose = pose;
            drive.Size = size;
            drive.Main = (float)main;
            drive.Paint = paint;
            drive.Behind = behind;
            drive.Seen = true;
        }

        /// <summary>Leaves the wake of a Dart that is gone to fade where it is.</summary>
        public void Release(ref int wake)
        {
            if (wake == 0) return;
            fading.Add(new Fading { Wake = wake, Left = WakeStrength.Lasts });
            wake = 0;
        }

        int Rent()
        {
            int wake = unused > 0 ? free[--unused] : ++used;
            if (used >= wakes.Length) Grow(2 * wakes.Length);
            wakes[wake] = default;
            return wake;
        }

        public void End()
        {
            if (used == 0) return;
            new Weaving
            {
                Drives = drives,
                Wakes = wakes,
                Pieces = pieces,
                Near = near.Vertices,
                Far = far.Vertices,
                Drawn = drawn,
                Used = used,
                Seconds = seconds
            }.Run();
            near.Show(drawn[0]);
            far.Show(drawn[1]);
        }

        /// <summary>Forgets every wake at once. No Dart may hold one any more.</summary>
        public void Clear()
        {
            for (int i = 0; i <= used; i++)
            {
                wakes[i] = default;
                drives[i] = default;
            }
            unused = 0;
            fading.Clear();
            used = 0;
            near.Hide();
            far.Hide();
        }

        public void Dispose()
        {
            drives.Dispose();
            wakes.Dispose();
            pieces.Dispose();
            drawn.Dispose();
            near.Dispose();
            far.Dispose();
        }

        /// <summary>Ages every wake, has it follow its nozzle, and lays out its ribbon.</summary>
        [BurstCompile]
        struct Weaving : IJob
        {
            struct Point
            {
                public Vector2 Place;
                public float Spent; // the share of its time that is over
                public float Strength;
                public bool Behind;
            }

            const int None = -1;

            public NativeArray<Drive> Drives;
            public NativeArray<Wake> Wakes;
            public NativeArray<Piece> Pieces;
            public NativeArray<Corner> Near;
            public NativeArray<Corner> Far;
            public NativeArray<int> Drawn;
            public int Used;
            public float Seconds;

            public void Execute()
            {
                int near = 0, far = 0;
                for (int i = 1; i <= Used; i++)
                {
                    Wake wake = Wakes[i];
                    Drive drive = Drives[i];
                    if (!drive.Seen && wake.Count == 0) continue;
                    Age(i, ref wake, out bool onNear, out bool onFar);
                    if (drive.Seen)
                    {
                        Follow(i, ref wake, drive);
                        drive.Seen = false;
                        Drives[i] = drive;
                    }
                    else
                    {
                        // Its Dart is gone. What had left the nozzle by then stays, but not for long: it belongs to nobody.
                        if (wake.Held) Keep(i, ref wake, Seconds);
                        wake.Held = false;
                        wake.Strength.Advance(0f, 4f * Seconds);
                    }
                    Wakes[i] = wake;
                    if (wake.Strength.Now < Unseen) continue;
                    // Few wakes reach from one side of a world to the other, so most are laid out on one side only.
                    onNear |= !wake.Behind;
                    onFar |= wake.Behind;
                    Lay(i, wake, onNear ? near * Corners : None, onFar ? far * Corners : None, out bool here, out bool beyond);
                    if (here) near++;
                    if (beyond) far++;
                }
                Drawn[0] = near;
                Drawn[1] = far;
            }

            static int At(int i, in Wake wake, int back) => i * Kept + (wake.Newest - back + Kept) % Kept;

            void Age(int i, ref Wake wake, out bool onNear, out bool onFar)
            {
                onNear = onFar = false;
                for (int k = 0; k < wake.Count; k++)
                {
                    int at = At(i, wake, k);
                    Piece piece = Pieces[at];
                    piece.Age += Seconds;
                    Pieces[at] = piece;
                    onNear |= !piece.Behind;
                    onFar |= piece.Behind;
                }
                // The first one past its time still says which way the last bit of the ribbon goes.
                while (wake.Count > 1 && Pieces[At(i, wake, wake.Count - 2)].Age >= WakeStrength.Lasts) wake.Count--;
            }

            void Follow(int i, ref Wake wake, in Drive drive)
            {
                // Where DartDriveBatch lights the bell.
                Vector3 aft = drive.Pose * Vector3.left;
                Vector3 top = drive.Pose * Vector3.back;
                Vector3 bell = drive.Size * (0.466f * aft + 0.022f * (top.z > 0f ? -top : top));
                Vector2 nozzle = drive.Center + new Vector2(bell.x, bell.y);
                Vector2 moved = nozzle - wake.Nozzle;
                float far = moved.magnitude;
                if (wake.Count == 0 || far > Leap + FastestFlight * Seconds)
                {
                    wake.Count = 0;
                    wake.Strength = default;
                }
                else if (Seconds > 0f)
                {
                    float along = far > 1e-6f ? -(moved.x * aft.x + moved.y * aft.y) / far : 0f;
                    wake.Strength.Advance(WakeStrength.Wanted(drive.Main, along, far / Seconds), Seconds);
                }
                wake.Nozzle = nozzle;
                wake.HalfWidth = HalfWidth * drive.Size;
                wake.Paint = drive.Paint;
                wake.Behind = drive.Behind;
                wake.Held = true;
                if (wake.Count == 0 || Pieces[At(i, wake, 0)].Age >= KeepEvery) Keep(i, ref wake, 0f);
            }

            void Keep(int i, ref Wake wake, float age)
            {
                wake.Newest = (wake.Newest + 1) % Kept;
                wake.Count = Mathf.Min(wake.Count + 1, Kept);
                Pieces[At(i, wake, 0)] = new Piece
                {
                    Place = wake.Nozzle,
                    Age = age,
                    Strength = wake.Strength.Now,
                    Behind = wake.Behind
                };
            }

            // Lays the ribbon through the nozzle and the places it was at, into both meshes: into each, only what lies on
            // its side of the world shows. None if there is nothing of it on a side.
            void Lay(int i, in Wake wake, int near, int far, out bool here, out bool beyond)
            {
                here = beyond = false;
                Point before = default, at = default;
                int found = 0;
                float shown = wake.Strength.Now;
                for (int k = wake.Held ? -1 : 0; k < wake.Count; k++)
                {
                    Point next;
                    if (k < 0) next = new Point { Place = wake.Nozzle, Strength = shown, Behind = wake.Behind };
                    else
                    {
                        Piece piece = Pieces[At(i, wake, k)];
                        shown = WakeStrength.Shown(shown, piece.Strength);
                        next = new Point
                        {
                            Place = piece.Place,
                            Spent = piece.Age / WakeStrength.Lasts,
                            Strength = shown,
                            Behind = piece.Behind
                        };
                    }
                    if (next.Spent > 1f)
                    {
                        // Ends exactly where its time is over, so that the end glides instead of jumping from place to place.
                        if (found == 0) return;
                        next.Place = Vector2.Lerp(at.Place, next.Place, (1f - at.Spent) / (next.Spent - at.Spent));
                        next.Spent = 1f;
                    }
                    if (found > 0)
                    {
                        Vector2 step = next.Place - at.Place;
                        if (step.sqrMagnitude < Closest * Closest) continue;
                        Put(found - 1, wake, at, found > 1 ? next.Place - before.Place : step, near, far);
                        here |= !at.Behind;
                        beyond |= at.Behind;
                        before = at;
                    }
                    at = next;
                    found++;
                    if (at.Spent >= 1f) break;
                }
                if (found < 2)
                {
                    here = beyond = false;
                    return;
                }
                for (int p = found - 1; p < Points; p++) Put(p, wake, at, at.Place - before.Place, near, far);
                here |= !at.Behind;
                beyond |= at.Behind;
            }

            void Put(int p, in Wake wake, in Point point, Vector2 way, int near, int far)
            {
                float width = wake.HalfWidth * (1f + Spreads * WakeStrength.Rise(0f, 0.2f, point.Spent)) * (1f - Narrows * point.Spent);
                float length = way.magnitude;
                Vector2 side = length > 1e-6f ? new Vector2(-way.y, way.x) * (width / length) : default;
                Color32 paint = wake.Paint;
                Color32 none = wake.Paint;
                paint.a = (byte)(255f * point.Strength + 0.5f);
                none.a = 0;
                if (near != None) Put(Near, near + 2 * p, point, side, NearDepth, point.Behind ? none : paint);
                if (far != None) Put(Far, far + 2 * p, point, side, FarDepth, point.Behind ? paint : none);
            }

            static void Put(NativeArray<Corner> into, int at, in Point point, Vector2 side, float depth, Color32 paint)
            {
                Vector2 left = point.Place - side, right = point.Place + side;
                into[at] = new Corner
                {
                    Place = new Vector3(left.x, left.y, depth),
                    Paint = paint,
                    Jet = new Vector4(point.Spent, -1f, Brightness, Profile)
                };
                into[at + 1] = new Corner
                {
                    Place = new Vector3(right.x, right.y, depth),
                    Paint = paint,
                    Jet = new Vector4(point.Spent, 1f, Brightness, Profile)
                };
            }
        }
    }
}
