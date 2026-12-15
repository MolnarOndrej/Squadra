using System.Collections.Generic;
using Squadra.DodgePractice;
using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// Dodge Practice's training drones on stage, as the run has them (<see cref="DodgeDrone"/>): each sits on its
    /// lane's line where that lane's shots come into view and fires them from its gun. The drone ahead sits at the
    /// far end of its lane, where the shots from ahead appear, drifting further off as the pace rises, and is drawn
    /// larger so it reads that far off; those to the sides sit just inside the view's edges, and the one below just
    /// inside the bottom edge, all of each in view. Moving between lanes,
    /// joining or leaving, a drone dashes out of the view past the edge nearest it, swings round outside the view and
    /// comes back in at its new lane, so it never crosses a lane, a hint or the Dart.
    ///
    /// The look is a placeholder until a model is made (<see cref="DroneShape"/>): a gunmetal hull about half the
    /// Dart's length that hovers gently and turns to face the Dart, with a round lens over its gun. The lens glows a
    /// dim red at rest, brightens while a shot of its own is on its way to the gun, and flashes as the shot leaves it,
    /// when a hot flash bursts from the muzzle and the drone kicks back.
    ///
    /// The shots fly the rules' lanes from where the rules launch them; the stage shows each only from where its
    /// drone sits (<see cref="ShotStart"/>), so it leaves the gun. Everything runs on the drill's time and is made
    /// when the run starts; nothing it does per frame allocates.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TrainingDrones : MonoBehaviour
    {
        const int Shots = 6;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int PulseStrengthId = Shader.PropertyToID("_PulseStrength");
        static readonly int PulseOffsetId = Shader.PropertyToID("_PulseOffset");
        static readonly int LengthId = Shader.PropertyToID("_Length");

        // One drone's parts and the moments its shots leave the gun.
        sealed class Body
        {
            public Transform Root;
            public Transform Hull;
            public Renderer Lens;
            public Transform Flash;
            public Renderer FlashRenderer;
            public readonly double[] FiresAt = new double[Shots];
            public int FireCount;
            public Quaternion Facing = Quaternion.identity;
            public float Phase;
            public bool Shown;
        }

        [Tooltip("The drones' hull: a lit gunmetal.")]
        [SerializeField] Material hullMaterial;
        [Tooltip("An unlit material tinted through its base color: the lens.")]
        [SerializeField] Material lensMaterial;
        [Tooltip("A soft glow (Squadra/DodgeBeam): the muzzle's flash.")]
        [SerializeField] Material flashMaterial;

        [Header("Places")]
        [Tooltip("How far inside the view's edge the tail of a drone to the side or below stays, as a share of the "
            + "view: the whole drone in view.")]
        [SerializeField, Range(0f, 0.3f)] float edgeMargin = 0.03f;
        [Tooltip("How far out round the view a moving drone swings, past the view's edge: 1 is the edge's middle, "
            + "1.42 just clears its corners.")]
        [SerializeField] float swingOut = 1.7f;
        [Tooltip("Seconds the drone ahead takes to drift to where the shots from ahead appear as the pace changes.")]
        [SerializeField] float driftSeconds = 0.4f;

        [Header("Look")]
        [Tooltip("A drone's length, the Dart being 1 long.")]
        [SerializeField] float length = 0.42f;
        [Tooltip("How much larger the drone ahead is drawn than the others, so it reads at the far end of its lane.")]
        [SerializeField] float aheadSize = 1.8f;
        [Tooltip("How far a drone drifts as it hovers.")]
        [SerializeField] float hoverDistance = 0.025f;
        [Tooltip("Seconds one slow drift of the hover takes.")]
        [SerializeField] float hoverSeconds = 2.1f;
        [Tooltip("Seconds a drone takes to turn to face the Dart from where it is.")]
        [SerializeField] float turnSeconds = 0.25f;
        [SerializeField, ColorUsage(false, true)] Color lensRest = new Color(0.4f, 0.02f, 0.02f);
        [Tooltip("The lens while a shot of its own is on its way to the gun.")]
        [SerializeField, ColorUsage(false, true)] Color lensCued = new Color(1.5f, 0.09f, 0.05f);
        [Tooltip("The lens as a shot leaves the gun.")]
        [SerializeField, ColorUsage(false, true)] Color lensFire = new Color(6f, 1.6f, 0.8f);
        [SerializeField, ColorUsage(false, true)] Color flashColor = new Color(4f, 2.2f, 1f);
        [Tooltip("How far across the muzzle's flash spreads, the Dart being 1 long.")]
        [SerializeField] float flashSize = 0.1f;
        [Tooltip("Seconds the muzzle's flash and the lens's flare last.")]
        [SerializeField] float flashSeconds = 0.14f;
        [Tooltip("How far a drone kicks back as it fires.")]
        [SerializeField] float recoilDistance = 0.05f;
        [Tooltip("Seconds a drone takes to come back from its kick.")]
        [SerializeField] float recoilSeconds = 0.3f;

        DodgeStage stage;
        DodgeTuning tuning;
        Body[] bodies;
        MaterialPropertyBlock block;
        readonly float[] sideDistance = new float[4];
        float frontDistance;
        Vector3 eye;
        Quaternion eyeTurn;
        float tanHalf;
        float aspect;
        double now = double.NaN;

        /// <summary>
        /// Makes a body for each of the run's drones round <paramref name="room"/>, and finds where each lane comes
        /// into its view at rest.
        /// </summary>
        public void Build(DodgeStage room, DodgeRun run)
        {
            stage = room;
            Camera view = room != null ? room.View : null;
            if (view == null || run == null || hullMaterial == null || lensMaterial == null || flashMaterial == null)
            {
                Debug.LogError("Squadra: Dodge Practice's training drones are missing their view or materials. "
                    + "Run Squadra > Build Dodge Practice Scene.", this);
                enabled = false;
                return;
            }

            tuning = run.Tuning;
            block = new MaterialPropertyBlock();
            eye = view.transform.position;
            eyeTurn = view.transform.rotation;
            tanHalf = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad);
            aspect = view.aspect;
            for (int i = 0; i < DodgeControls.Lanes.Count; i++)
            {
                DodgeLane lane = DodgeControls.Lanes[i];
                if (lane != DodgeLane.Front) sideDistance[(int)lane] = Entry(lane, view);
            }

            frontDistance = (float)tuning.SpawnDistance(run.NextSpeed);

            Mesh hull = DroneShape.Make();
            Mesh sphere = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            IReadOnlyList<DodgeDrone> drones = run.Drones;
            bodies = new Body[drones.Count];
            for (int i = 0; i < bodies.Length; i++)
                bodies[i] = BuildBody(i, hull, sphere);
        }

        /// <summary>
        /// Where along its lane, from the Dart, <paramref name="incoming"/> comes into sight: out of its drone's gun,
        /// or where it was launched without drones. Counts the shot for its drone's lens and flash.
        /// </summary>
        public float ShotStart(Incoming incoming)
        {
            float far = (float)incoming.SpawnDistance;
            DodgeDrone drone = incoming.Drone;
            if (bodies == null || drone == null || drone.Slot >= bodies.Length) return far;

            float from = Mathf.Min(far, PostDistance(incoming.Lane));
            Body body = bodies[drone.Slot];
            double fires = incoming.LaunchTime + (far - from) / incoming.Speed;
            if (body.FireCount < Shots) body.FiresAt[body.FireCount++] = fires;
            else
            {
                // The earliest of its shots makes room: it has long left the gun.
                int earliest = 0;
                for (int s = 1; s < Shots; s++)
                    if (body.FiresAt[s] < body.FiresAt[earliest]) earliest = s;
                body.FiresAt[earliest] = fires;
            }

            return from;
        }

        /// <summary>Draws the run's drones as they stand now.</summary>
        public void Show(DodgeRun run)
        {
            if (bodies == null) return;

            float deltaTime = double.IsNaN(now) ? 0f : (float)(run.Time - now);
            now = run.Time;
            float target = (float)tuning.SpawnDistance(run.NextSpeed);
            frontDistance = driftSeconds > 0f && deltaTime > 0f
                ? Mathf.Lerp(frontDistance, target, 1f - Mathf.Exp(-deltaTime / driftSeconds))
                : target;

            IReadOnlyList<DodgeDrone> drones = run.Drones;
            for (int i = 0; i < bodies.Length && i < drones.Count; i++)
                ShowDrone(bodies[i], drones[i], deltaTime);
        }

        void ShowDrone(Body body, DodgeDrone drone, float deltaTime)
        {
            bool shown = drone.InDrillAt(now);
            if (shown != body.Shown)
            {
                body.Root.gameObject.SetActive(shown);
                body.Shown = shown;
                if (shown) body.FireCount = 0;
            }

            if (!shown) return;

            float flight = (float)drone.FlightAt(now);
            Vector3 at;
            float size;
            if (!drone.HasLane)
            {
                at = Swing(Post(drone.From), Post(drone.From), Smooth(flight), true, false);
                size = SizeAt(drone.From);
            }
            else if (flight >= 1f || !drone.FromLane)
            {
                at = flight >= 1f ? Post(drone.Lane) : Swing(Post(drone.Lane), Post(drone.Lane), Smooth(flight), false, true);
                size = SizeAt(drone.Lane);
            }
            else
            {
                at = Swing(Post(drone.From), Post(drone.Lane), Smooth(flight), true, true);
                size = Mathf.Lerp(SizeAt(drone.From), SizeAt(drone.Lane), Smooth(flight));
            }

            // Its shots: the latest to have left the gun, and whether another is still on its way to it.
            double fired = double.NegativeInfinity;
            bool cued = false;
            for (int s = 0; s < body.FireCount; s++)
            {
                double fires = body.FiresAt[s];
                if (fires > now) cued = true;
                else if (fires > fired) fired = fires;
            }

            float since = (float)(now - fired);
            float flash = flashSeconds > 0f && since >= 0f && since < flashSeconds ? 1f - since / flashSeconds : 0f;
            float kick = recoilSeconds > 0f && since >= 0f && since < recoilSeconds ? 1f - since / recoilSeconds : 0f;

            // It hovers, each drone out of step, and turns to face the Dart.
            float swing = (float)(now / Mathf.Max(0.1f, hoverSeconds) * Mathf.PI * 2d) + body.Phase;
            Vector3 hover = stage.transform.TransformDirection(new Vector3(Mathf.Sin(swing * 0.73f), Mathf.Sin(swing), 0f))
                * hoverDistance;
            Vector3 toDart = stage.DartPoint - at;
            Quaternion facing = Face(toDart);
            body.Facing = turnSeconds > 0f && deltaTime > 0f
                ? Quaternion.Slerp(body.Facing, facing, 1f - Mathf.Exp(-deltaTime / turnSeconds))
                : facing;

            // The muzzle stands where the shots leave it; the drone kicks back from there as it fires.
            Vector3 muzzle = body.Facing * (DroneShape.Muzzle * (length * size));
            Vector3 back = body.Facing * Vector3.back * (recoilDistance * size * kick * kick);
            body.Root.SetPositionAndRotation(at - muzzle + hover + back, body.Facing);
            body.Root.localScale = Vector3.one * size;

            Color lens = Color.Lerp(cued ? lensCued : lensRest, lensFire, flash);
            block.Clear();
            block.SetColor(BaseColorId, lens);
            body.Lens.SetPropertyBlock(block);

            body.Flash.gameObject.SetActive(flash > 0f);
            if (flash > 0f)
            {
                body.Flash.localScale = Vector3.one * (flashSize * (0.6f + 0.4f * flash));
                block.Clear();
                block.SetColor(BaseColorId, flashColor * (flash * flash));
                block.SetFloat(PulseStrengthId, 0f);
                block.SetFloat(PulseOffsetId, 0f);
                block.SetFloat(LengthId, 2f);
                body.FlashRenderer.SetPropertyBlock(block);
            }
        }

        // Turned to face along <paramref name="toDart"/>, its top toward the stage's up, or toward the camera for
        // the drone below, which faces straight up.
        Quaternion Face(Vector3 toDart)
        {
            if (toDart.sqrMagnitude < 1e-6f) return stage.transform.rotation;

            Vector3 up = stage.transform.up;
            if (Mathf.Abs(Vector3.Dot(toDart.normalized, up)) > 0.9f) up = -stage.transform.forward;
            return Quaternion.LookRotation(toDart, up);
        }

        // ------------------------------------------------------------------ places

        // How large a drone at the lane is drawn, against its length.
        float SizeAt(DodgeLane lane)
        {
            return lane == DodgeLane.Front ? aheadSize : 1f;
        }

        // How far from the Dart along its lane a drone at the lane sits.
        float PostDistance(DodgeLane lane)
        {
            return lane == DodgeLane.Front ? frontDistance : sideDistance[(int)lane];
        }

        Vector3 Post(DodgeLane lane)
        {
            return stage.LanePoint(lane, PostDistance(lane));
        }

        // How far along a lane from the Dart a drone can sit with all of it in the view at rest, its tail inside by
        // the edge margin: the farthest such point, found by halving.
        float Entry(DodgeLane lane, Camera view)
        {
            float tail = length * (DroneShape.Muzzle.z + 0.55f);
            float inside = 0.3f;
            float outside = 40f;
            for (int i = 0; i < 30; i++)
            {
                float middle = (inside + outside) * 0.5f;
                Vector3 point = view.WorldToViewportPoint(stage.LanePoint(lane, middle + tail));
                bool seen = point.z > 0f && point.x >= edgeMargin && point.x <= 1f - edgeMargin
                    && point.y >= edgeMargin && point.y <= 1f - edgeMargin;
                if (seen) inside = middle;
                else outside = middle;
            }

            return inside;
        }

        // A point along a flight round the view's edge from one post to another: out past the edge nearest the
        // first, round outside the view, and in at the second. A join only comes in; a leave only goes out.
        Vector3 Swing(Vector3 from, Vector3 to, float t, bool leaves, bool arrives)
        {
            Vector3 a = ToView(from);
            Vector3 b = ToView(to);
            float outward = Mathf.Max(swingOut, Mathf.Max(a.y, b.y));
            float angleA = a.x;
            float angleB = b.x;
            if (leaves && arrives)
            {
                // Out, round, in: the shorter way round.
                float turn = Mathf.DeltaAngle(angleA * Mathf.Rad2Deg, angleB * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                if (t < 0.3f) return FromView(angleA, Mathf.Lerp(a.y, outward, Smooth(t / 0.3f)), a.z);
                if (t > 0.7f) return FromView(angleB, Mathf.Lerp(outward, b.y, Smooth((t - 0.7f) / 0.3f)), b.z);
                float round = Smooth((t - 0.3f) / 0.4f);
                return FromView(angleA + turn * round, outward, Mathf.Lerp(a.z, b.z, round));
            }

            if (leaves) return FromView(angleA, Mathf.Lerp(a.y, outward, t), a.z);
            return FromView(angleB, Mathf.Lerp(outward, b.y, t), b.z);
        }

        // A world point in the rest view's terms: its angle round the view's middle, how far out toward the view's
        // edge it is (1 at the middle of an edge), and its depth.
        Vector3 ToView(Vector3 world)
        {
            Vector3 local = Quaternion.Inverse(eyeTurn) * (world - eye);
            float depth = Mathf.Max(0.01f, local.z);
            float x = local.x / (depth * tanHalf * aspect);
            float y = local.y / (depth * tanHalf);
            return new Vector3(Mathf.Atan2(y, x), Mathf.Sqrt(x * x + y * y), depth);
        }

        Vector3 FromView(float angle, float outward, float depth)
        {
            var local = new Vector3(Mathf.Cos(angle) * outward * depth * tanHalf * aspect,
                Mathf.Sin(angle) * outward * depth * tanHalf, depth);
            return eye + eyeTurn * local;
        }

        static float Smooth(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        // ------------------------------------------------------------------ building

        Body BuildBody(int index, Mesh hull, Mesh sphere)
        {
            var root = new GameObject("Drone " + index).transform;
            root.SetParent(transform, false);
            var body = new Body { Root = root, Phase = index * 1.7f };

            Renderer shell = Part("Hull", root, hull, hullMaterial, Vector3.zero, Vector3.one * length);
            shell.shadowCastingMode = ShadowCastingMode.Off;
            body.Hull = shell.transform;
            body.Lens = Part("Lens", root, sphere, lensMaterial, DroneShape.Lens * length,
                Vector3.one * (DroneShape.LensRadius * 2f * length));
            body.FlashRenderer = Part("Muzzle Flash", root, sphere, flashMaterial, DroneShape.Muzzle * length, Vector3.one);
            body.Flash = body.FlashRenderer.transform;
            body.Flash.gameObject.SetActive(false);
            root.gameObject.SetActive(false);
            return body;
        }

        static Renderer Part(string name, Transform parent, Mesh mesh, Material material, Vector3 position, Vector3 scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }
    }
}
