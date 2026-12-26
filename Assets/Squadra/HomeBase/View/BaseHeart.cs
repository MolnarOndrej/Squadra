using System.Collections.Generic;
using Squadra.HomeBase;
using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// The base's heart, the reactor under the citadel, and what it sends round: every now and then a swell of light runs
    /// down it and then out along the lines of the roads to the platforms. The roads are read from the marks in the wheel's
    /// model (<c>Road.*.A</c> and <c>.B</c>), as the traffic does, so one that is added there carries the light by itself. The hull's
    /// shader lights the heart; the roads get light of their own (<c>RoadLight.shader</c>). Runs on real time.
    /// </summary>
    // After HomeBaseScreen, which stands the citadel up: the heart's marks are in its model.
    [DefaultExecutionOrder(10)]
    public sealed class BaseHeart : MonoBehaviour
    {
        const string RoadPrefix = "Road.";
        const string TopMark = "Heart.Top";
        const string FootMark = "Heart.Foot";

        static readonly int HeartId = Shader.PropertyToID("_Heart");
        static readonly int HeartBeatId = Shader.PropertyToID("_HeartBeat");

        // Over the deck and what is painted on it.
        const float OverDeck = 0.008f;

        [Tooltip("The wheel, whose model carries the marks of the roads.")]
        [SerializeField] Transform wheel;
        [Tooltip("The dock of the citadel, which the heart hangs under.")]
        [SerializeField] Transform citadel;
        [SerializeField] Material roadLight;

        [Header("Its beat")]
        [Tooltip("Seconds from one to the next.")]
        [Min(1f)]
        [SerializeField] float every = 13f;
        [Tooltip("Seconds until the first one, once the base has opened.")]
        [Min(0f)]
        [SerializeField] float pause = 4f;
        [Tooltip("Seconds the light takes down the heart.")]
        [Min(0.1f)]
        [SerializeField] float downSeconds = 2.8f;
        [Tooltip("How fast it goes along the roads, in units a second.")]
        [Min(0.1f)]
        [SerializeField] float roadSpeed = 2.7f;
        [Tooltip("How far it gets on them.")]
        [Min(0.1f)]
        [SerializeField] float roadReach = 19f;
        [Tooltip("Half the width of the light on a road.")]
        [Min(0.01f)]
        [SerializeField] float halfWidth = 0.25f;

        HeartBeat beat;
        Mesh roads;
        double clock;

        void Start()
        {
            Transform top = Mark(TopMark);
            Transform foot = Mark(FootMark);
            if (wheel == null || roadLight == null || top == null || foot == null)
            {
                Debug.LogError("Squadra: the base's heart lacks the wheel, its material or the marks " + TopMark + " and " + FootMark
                    + " in the citadel's model. Run Squadra > Build Base of Operations Scene.", this);
                enabled = false;
                return;
            }

            Vector3 at = top.position;
            Shader.SetGlobalVector(HeartId, new Vector4(at.x, at.z, at.y, foot.position.y));
            beat = new HeartBeat(every, downSeconds, roadSpeed, roadReach);
            clock = -pause;
            roads = MakeRoads(new System.Numerics.Vector2(at.x, at.z));
            gameObject.AddComponent<MeshFilter>().sharedMesh = roads;
            var drawn = gameObject.AddComponent<MeshRenderer>();
            drawn.sharedMaterial = roadLight;
            drawn.shadowCastingMode = ShadowCastingMode.Off;
            drawn.receiveShadows = false;
        }

        Transform Mark(string name)
        {
            if (citadel == null) return null;

            foreach (Transform mark in citadel.GetComponentsInChildren<Transform>())
                if (mark.name == name) return mark;
            return null;
        }

        void Update()
        {
            clock += Time.unscaledDeltaTime;
            beat.At(clock, out float sunk, out float swell, out float front, out float strength);
            Shader.SetGlobalVector(HeartBeatId, new Vector4(sunk, swell, front, strength));
        }

        // A strip down the middle of every road. Its texture coordinates say how far across it a point is (-1 to 1), how far
        // from the road's first end and half the strip's width, and how far both ends are from the heart.
        Mesh MakeRoads(System.Numerics.Vector2 heart)
        {
            var ends = new List<Vector3>();
            foreach (Transform start in wheel)
            {
                if (!start.name.StartsWith(RoadPrefix, System.StringComparison.Ordinal) || !start.name.EndsWith(".A", System.StringComparison.Ordinal))
                    continue;

                Transform end = wheel.Find(start.name.Substring(0, start.name.Length - 1) + "B");
                if (end == null) continue;

                ends.Add(Flat(start.position));
                ends.Add(Flat(end.position));
            }

            var flat = new System.Numerics.Vector2[ends.Count];
            for (int i = 0; i < flat.Length; i++) flat[i] = new System.Numerics.Vector2(ends[i].x, ends[i].z);
            var reach = new RoadReach(heart, flat);

            var points = new Vector3[ends.Count * 2];
            var places = new Vector3[points.Length];
            var reaches = new Vector3[points.Length];
            var triangles = new int[ends.Count * 3];
            for (int road = 0; road < ends.Count / 2; road++)
            {
                Vector3 a = ends[2 * road];
                Vector3 b = ends[2 * road + 1];
                Vector3 across = Vector3.Cross(Vector3.up, (b - a).normalized) * halfWidth;
                float length = Vector3.Distance(a, b);
                int v = road * 4;
                for (int i = 0; i < 4; i++)
                {
                    float side = i % 2 == 0 ? -1f : 1f;
                    points[v + i] = transform.InverseTransformPoint((i < 2 ? a : b) + across * side);
                    places[v + i] = new Vector3(side, i < 2 ? 0f : length, halfWidth);
                    reaches[v + i] = new Vector3(reach.Of(road, 0), reach.Of(road, 1), length);
                }

                int t = road * 6;
                triangles[t] = v;
                triangles[t + 1] = v + 2;
                triangles[t + 2] = v + 1;
                triangles[t + 3] = v + 1;
                triangles[t + 4] = v + 2;
                triangles[t + 5] = v + 3;
            }

            var mesh = new Mesh { name = "Road Light", vertices = points, triangles = triangles };
            mesh.SetUVs(0, places);
            mesh.SetUVs(1, reaches);
            mesh.RecalculateBounds();
            return mesh;
        }

        // A road's deck lies at the wheel's own height, though its marks lie on the floors it leads to.
        Vector3 Flat(Vector3 end) => new Vector3(end.x, wheel.position.y + OverDeck, end.z);

        void OnDestroy()
        {
            Destroy(roads);
            // Other scenes draw the same hull.
            Shader.SetGlobalVector(HeartId, Vector4.zero);
            Shader.SetGlobalVector(HeartBeatId, Vector4.zero);
        }
    }
}
