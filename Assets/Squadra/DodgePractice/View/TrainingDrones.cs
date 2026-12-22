using System.Collections.Generic;
using Squadra.DodgePractice;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// Dodge Practice's training drones on stage, as the run has them (<see cref="DodgeDrone"/>). Each faces straight
    /// down its lane with the mouths of its five barrels on the lines that lane's shots fly along, one through each
    /// spot the Dart can be in (<see cref="DroneShape"/>), where that lane's shots come into view, and fires each shot
    /// from the barrel on its line: a bolt from one, a salvo from several, a bar from the upright arm, its three
    /// barrels and the rail between them together, and an Orb from the middle. The drone ahead sits at the far end
    /// of its lane, where the shots from ahead appear, drifting further off as the pace rises. Those to the sides and
    /// the one below stay mostly outside the view, only their barrels' mouths reaching in over the edge, so they take
    /// nothing from the view and the shots come into it from its edge, their lasers the cue. Moving between lanes,
    /// joining or leaving, a drone dashes out of the view past the edge nearest it, swings round outside the view,
    /// turning to its new lane, and comes back in, so it never crosses a lane, a hint or the Dart. The arms whose
    /// barrels its lane never uses fold back along its core, out of sight: from the side a drone shows the upright
    /// three, from below the level three, and ahead the whole plus.
    ///
    /// The look is a placeholder until a model is made: a gunmetal gun platform with pale trim and cooling fins on
    /// its barrels that hovers gently, a small cool-white running light on each pod blinking slowly, and a lens in
    /// each barrel's mouth. A lens glows a dim red at rest and brightens while a shot of its own is on its way to it,
    /// amber for an Orb. Over the last moment before the shot leaves it charges: it swells and burns hotter and a
    /// small glow gathers at the mouth, so the moment it fires reads at a glance. It flashes as the shot leaves, when
    /// a hot flash bursts forward from that barrel and the drone kicks back. A bar on its way lights the rail too.
    ///
    /// The shots fly the rules' lanes from where the rules launch them; the stage shows each only from where its
    /// drone sits (<see cref="ShotStart"/>), so it leaves the barrel. Everything runs on the drill's time and is made
    /// when the run starts; nothing it does per frame allocates.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TrainingDrones : MonoBehaviour
    {
        const int MaxShots = 6;
        const int Middle = 0;
        const float LightRadius = 0.018f;
        static readonly Quaternion FoldTurn = Quaternion.Euler(-90f, 0f, 0f);
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        // The meshes every drone shares.
        struct Parts
        {
            public Mesh Core;
            public Mesh UpArm;
            public Mesh SideArm;
            public Mesh Rail;
            public Mesh Sphere;
        }

        // A shot of a drone's: when it leaves, from which barrels, and what it is.
        struct Shot
        {
            public double FiresAt;
            public int Barrels;
            public bool Orb;
            public bool Bar;
        }

        // One drone's parts and its shots on their way or lately gone.
        sealed class Body
        {
            public Transform Root;
            public readonly Transform[] Arms = new Transform[DroneShape.Barrels];
            public readonly Renderer[] Lenses = new Renderer[DroneShape.Barrels];
            public readonly Renderer[] Flashes = new Renderer[DroneShape.Barrels];
            public readonly Renderer[] Rails = new Renderer[2];
            public readonly Renderer[] Lights = new Renderer[DroneShape.Barrels];
            public readonly Shot[] Shots = new Shot[MaxShots];
            public int ShotCount;
            public float Phase;
            public bool Shown;
        }

        [Tooltip("The drones' hull: a lit gunmetal.")]
        [SerializeField] Material hullMaterial;
        [Tooltip("An unlit material tinted through its base color: the lenses and the bar's rail.")]
        [SerializeField] Material lensMaterial;
        [Tooltip("A soft glow (Squadra/DodgeBeam): a barrel's flash and charge.")]
        [SerializeField] Material flashMaterial;
        [Tooltip("The drones' trim: a pale lit band round each pod and the core.")]
        [SerializeField] Material trimMaterial;

        [Header("Places")]
        [Tooltip("How far into the view the barrels' mouths of a drone to the side or below reach, as a share of the "
            + "view: 0 at its edge, below 0 out of sight. The rest of the drone stays outside.")]
        [SerializeField, Range(-0.2f, 0.3f)] float reach = 0.04f;
        [Tooltip("How far out round the view a moving drone swings, past the view's edge: 1 is the edge's middle, "
            + "1.42 just clears its corners.")]
        [SerializeField] float swingOut = 1.9f;
        [Tooltip("Seconds the drone ahead takes to drift to where the shots from ahead appear as the pace changes.")]
        [SerializeField] float driftSeconds = 0.4f;

        [Header("Look")]
        [Tooltip("How far a drone drifts as it hovers.")]
        [SerializeField] float hoverDistance = 0.025f;
        [Tooltip("Seconds one slow drift of the hover takes.")]
        [SerializeField] float hoverSeconds = 2.1f;
        [SerializeField, ColorUsage(false, true)] Color lensRest = new Color(0.4f, 0.02f, 0.02f);
        [Tooltip("A lens while a shot of its own is on its way to its barrel, and the rail while a bar is.")]
        [SerializeField, ColorUsage(false, true)] Color lensCued = new Color(1.5f, 0.09f, 0.05f);
        [Tooltip("A lens and the rail as a shot leaves.")]
        [SerializeField, ColorUsage(false, true)] Color lensFire = new Color(6f, 1.6f, 0.8f);
        [Tooltip("The middle lens while an Orb is on its way to it.")]
        [SerializeField, ColorUsage(false, true)] Color lensOrb = new Color(1.6f, 0.95f, 0.12f);
        [Tooltip("Seconds before its shot leaves that a barrel starts to charge.")]
        [SerializeField] float chargeSeconds = 0.33f;
        [Tooltip("How much a charging lens swells, at its fullest: 1 doubles it.")]
        [SerializeField] float chargeSwell = 0.6f;
        [Tooltip("How much of the way to the firing flare a charging lens burns, at its fullest.")]
        [SerializeField, Range(0f, 1f)] float chargeHeat = 0.4f;
        [Tooltip("How large the glow gathering at a charging barrel's mouth grows, against its flash.")]
        [SerializeField] float chargeSize = 0.55f;
        [Tooltip("The glow gathering at a charging barrel's mouth.")]
        [SerializeField, ColorUsage(false, true)] Color chargeColor = new Color(2.4f, 0.14f, 0.06f);
        [Tooltip("The glow gathering at the middle barrel's mouth before an Orb leaves it.")]
        [SerializeField, ColorUsage(false, true)] Color orbChargeColor = new Color(2.2f, 1.3f, 0.16f);
        [SerializeField, ColorUsage(false, true)] Color flashColor = new Color(4f, 2.2f, 1f);
        [Tooltip("The middle barrel's flash as an Orb leaves it.")]
        [SerializeField, ColorUsage(false, true)] Color orbFlashColor = new Color(3.2f, 2.2f, 0.5f);
        [Tooltip("How far out from its barrel's mouth a barrel's flash spreads, the Dart being 1 long.")]
        [SerializeField] float flashSize = 0.1f;
        [Tooltip("Seconds a barrel's flash and its lens's flare last.")]
        [SerializeField] float flashSeconds = 0.14f;
        [Tooltip("How many times longer than it is wide a barrel's flash bursts forward along the barrel.")]
        [SerializeField] float flashStretch = 2.4f;
        [Tooltip("How far a drone kicks back as it fires.")]
        [SerializeField] float recoilDistance = 0.05f;
        [Tooltip("Seconds a drone takes to come back from its kick.")]
        [SerializeField] float recoilSeconds = 0.3f;
        [Tooltip("The running lights at their brightest, as they blink. Cool and white: red belongs to the threats.")]
        [SerializeField, ColorUsage(false, true)] Color lightColor = new Color(1.6f, 1.8f, 2.2f);
        [Tooltip("How bright the running lights stay between blinks, against their blink.")]
        [SerializeField, Range(0f, 1f)] float lightRest = 0.3f;
        [Tooltip("Seconds from one blink of a running light to its next.")]
        [SerializeField] float blinkSeconds = 2.2f;
        [Tooltip("Seconds a blink of a running light lasts.")]
        [SerializeField] float blinkOnSeconds = 0.16f;

        DodgeStage stage;
        DodgeTuning tuning;
        Body[] bodies;
        MaterialPropertyBlock block;
        BeamTint glows;
        readonly float[] sideDistance = new float[4];
        readonly Quaternion[] laneFacing = new Quaternion[4];
        readonly Vector3[] barrels = new Vector3[DroneShape.Barrels];
        readonly Pose[] hinges = new Pose[DroneShape.Barrels];
        readonly Vector3[] lines = new Vector3[DroneShape.Barrels];
        readonly bool[] cued = new bool[DroneShape.Barrels];
        readonly bool[] orbCued = new bool[DroneShape.Barrels];
        readonly double[] firedAt = new double[DroneShape.Barrels];
        readonly bool[] orbFired = new bool[DroneShape.Barrels];
        readonly double[] firesNext = new double[DroneShape.Barrels];
        readonly bool[] orbNext = new bool[DroneShape.Barrels];
        readonly Vector3[] mouths = new Vector3[DroneShape.Barrels];
        Material[] hullMaterials;
        float frontDistance;
        DroneFlightPath path;
        double now = double.NaN;

        /// <summary>
        /// Makes a body for each of the run's drones round <paramref name="room"/>, and finds where each lane comes
        /// into its view at rest.
        /// </summary>
        public void Build(DodgeStage room, DodgeRun run)
        {
            stage = room;
            Camera view = room != null ? room.View : null;
            if (view == null || run == null || hullMaterial == null || lensMaterial == null || flashMaterial == null
                || trimMaterial == null)
            {
                Debug.LogError("Squadra: Dodge Practice's training drones are missing their view or materials. "
                    + "Run Squadra > Build Dodge Practice Scene.", this);
                enabled = false;
                return;
            }

            tuning = run.Tuning;
            block = new MaterialPropertyBlock();
            glows = new BeamTint();
            path = new DroneFlightPath(view);
            float lift = (float)tuning.LiftTravel;
            float slide = (float)tuning.SlideTravel;
            for (int b = 0; b < barrels.Length; b++)
            {
                barrels[b] = DroneShape.Barrel(b, lift, slide);
                if (b != Middle) hinges[b] = DroneShape.Hinge(b, lift, slide);

                // The middle barrel is the core's; each other is on its own arm.
                mouths[b] = b == Middle ? barrels[b] : DroneShape.MouthOnArm(barrels[b].magnitude);
            }

            hullMaterials = new[] { hullMaterial, trimMaterial };

            for (int i = 0; i < DodgeControls.Lanes.Count; i++)
            {
                DodgeLane lane = DodgeControls.Lanes[i];
                laneFacing[(int)lane] = FacingDown(lane);
                if (lane != DodgeLane.Front) sideDistance[(int)lane] = Entry(lane, view);
            }

            frontDistance = (float)tuning.SpawnDistance(run.NextSpeed);

            var parts = new Parts
            {
                Core = DroneShape.Make(),
                UpArm = DroneShape.MakeArm(lift),
                SideArm = DroneShape.MakeArm(slide),
                Rail = DroneShape.MakeRail(lift),
                Sphere = Resources.GetBuiltinResource<Mesh>("Sphere.fbx"),
            };
            IReadOnlyList<DodgeDrone> drones = run.Drones;
            bodies = new Body[drones.Count];
            for (int i = 0; i < bodies.Length; i++)
                bodies[i] = BuildBody(i, parts);
        }

        /// <summary>
        /// Where along its lane, from the Dart, <paramref name="incoming"/> comes into sight: out of its drone's
        /// barrels, or where it was launched without drones. Counts the shot for its barrels' lenses and flashes.
        /// </summary>
        public float ShotStart(Incoming incoming)
        {
            float far = (float)incoming.SpawnDistance;
            DodgeDrone drone = incoming.Drone;
            if (bodies == null || drone == null || drone.Slot >= bodies.Length) return far;

            float from = Mathf.Min(far, PostDistance(incoming.Lane));

            // It leaves the barrel once the rules have it as far off as the stage first shows it, slower on screen
            // from the side or below.
            float leaves = Mathf.Min(far, from / stage.ShownPace(incoming, from));
            var shot = new Shot
            {
                FiresAt = incoming.LaunchTime + (far - leaves) / incoming.Speed,
                Barrels = BarrelsOf(incoming),
                Orb = !incoming.IsThreat,
                Bar = incoming.Kind == IncomingKind.Bar,
            };

            Body body = bodies[drone.Slot];
            if (body.ShotCount < MaxShots) body.Shots[body.ShotCount++] = shot;
            else
            {
                // The earliest of its shots makes room: it has long left its barrel.
                int earliest = 0;
                for (int s = 1; s < MaxShots; s++)
                    if (body.Shots[s].FiresAt < body.Shots[earliest].FiresAt) earliest = s;
                body.Shots[earliest] = shot;
            }

            return from;
        }

        /// <summary>
        /// The drones cease fire: the shots they were about to be seen firing are off. They hover where they are.
        /// </summary>
        public void CallOff()
        {
            if (bodies == null) return;

            foreach (Body body in bodies) body.ShotCount = 0;
        }

        /// <summary>Draws the run's drones as they stand now.</summary>
        public void Show(DodgeRun run)
        {
            if (bodies == null) return;

            float deltaTime = double.IsNaN(now) ? 0f : (float)(run.Time - now);
            now = run.Time;
            float target = (float)tuning.SpawnDistance(run.NextSpeed);
            // With no drill time passing, under the pause menu or in a hit-stop, it stays where it had drifted to.
            float step = driftSeconds > 0f ? 1f - Mathf.Exp(-deltaTime / driftSeconds) : 1f;
            frontDistance = Mathf.Lerp(frontDistance, target, step);

            IReadOnlyList<DodgeDrone> drones = run.Drones;
            for (int i = 0; i < bodies.Length && i < drones.Count; i++)
                ShowDrone(bodies[i], drones[i]);
        }

        void ShowDrone(Body body, DodgeDrone drone)
        {
            bool shown = drone.InDrillAt(now);
            if (shown != body.Shown)
            {
                body.Root.gameObject.SetActive(shown);
                body.Shown = shown;
                if (shown) body.ShotCount = 0;
            }

            if (!shown) return;

            Vector3 at = Place(drone, out DodgeLane was, out DodgeLane next, out float turn);
            Quaternion facing = Quaternion.Slerp(laneFacing[(int)was], laneFacing[(int)next], turn);
            FoldArms(body, was, next, turn);
            ReadShots(body, out double fired, out double railFired, out bool railCued);

            // It hovers, each drone out of step, and kicks back down its lane as it fires.
            float swing = (float)(now / Mathf.Max(0.1f, hoverSeconds) * Mathf.PI * 2d) + body.Phase;
            Vector3 hover = stage.transform.TransformDirection(new Vector3(Mathf.Sin(swing * 0.73f), Mathf.Sin(swing), 0f))
                * hoverDistance;
            float kick = Fading((float)(now - fired), recoilSeconds);
            Vector3 back = facing * Vector3.back * (recoilDistance * kick * kick);
            body.Root.SetPositionAndRotation(at + hover + back, facing);

            for (int b = 0; b < DroneShape.Barrels; b++)
                ShowBarrel(body, b);
            ShowLights(body);

            float railFlash = Fading((float)(now - railFired), flashSeconds);
            Color rail = Color.Lerp(railCued ? lensCued : lensRest, lensFire, railFlash);
            for (int r = 0; r < body.Rails.Length; r++)
                Tint(body.Rails[r], rail);
        }

        // Where the drone is and which way it faces: down its lane, or, on its way round to the next while out of the
        // view, a share <paramref name="turn"/> of the way from facing down the lane it left to down the next.
        Vector3 Place(DodgeDrone drone, out DodgeLane was, out DodgeLane next, out float turn)
        {
            float flight = DroneFlightPath.Smooth((float)drone.FlightAt(now));
            was = drone.HasLane ? drone.Lane : drone.From;
            next = was;
            turn = 0f;
            if (!drone.HasLane) return Fly(drone.From, drone.From, flight, true, false);
            if (flight >= 1f) return Post(drone.Lane);
            if (!drone.FromLane) return Fly(drone.Lane, drone.Lane, flight, false, true);

            was = drone.From;
            next = drone.Lane;
            turn = DroneFlightPath.Smooth((flight - 0.3f) / 0.4f);
            return Fly(drone.From, drone.Lane, flight, true, true);
        }

        // Its arms fold and unfold for its next lane as it turns.
        void FoldArms(Body body, DodgeLane was, DodgeLane next, float turn)
        {
            for (int b = 0; b < DroneShape.Barrels; b++)
            {
                if (b == Middle) continue;

                float fold = Mathf.Lerp(Folded(was, b), Folded(next, b), turn);
                Quaternion open = hinges[b].rotation;
                body.Arms[b].localRotation = Quaternion.Slerp(open, open * FoldTurn, fold);
            }
        }

        // Its shots, barrel by barrel: whether one is on its way to each, and the latest each has fired; and when it
        // last fired at all, when its rail last did and whether a bar is on its way to it.
        void ReadShots(Body body, out double fired, out double railFired, out bool railCued)
        {
            fired = double.NegativeInfinity;
            railFired = double.NegativeInfinity;
            railCued = false;
            for (int b = 0; b < DroneShape.Barrels; b++)
            {
                cued[b] = false;
                orbCued[b] = false;
                firedAt[b] = double.NegativeInfinity;
                orbFired[b] = false;
                firesNext[b] = double.PositiveInfinity;
                orbNext[b] = false;
            }

            for (int s = 0; s < body.ShotCount; s++)
            {
                Shot shot = body.Shots[s];
                bool coming = shot.FiresAt > now;
                if (!coming && shot.FiresAt > fired) fired = shot.FiresAt;
                if (shot.Bar)
                {
                    if (coming) railCued = true;
                    else if (shot.FiresAt > railFired) railFired = shot.FiresAt;
                }

                for (int b = 0; b < DroneShape.Barrels; b++)
                {
                    if ((shot.Barrels & (1 << b)) == 0) continue;

                    if (coming)
                    {
                        if (shot.Orb) orbCued[b] = true;
                        else cued[b] = true;
                        if (shot.FiresAt < firesNext[b])
                        {
                            firesNext[b] = shot.FiresAt;
                            orbNext[b] = shot.Orb;
                        }
                    }
                    else if (shot.FiresAt > firedAt[b])
                    {
                        firedAt[b] = shot.FiresAt;
                        orbFired[b] = shot.Orb;
                    }
                }
            }
        }

        void ShowBarrel(Body body, int b)
        {
            // A barrel charges over the last moment before its next shot leaves, and flashes as one does.
            float flash = Fading((float)(now - firedAt[b]), flashSeconds);
            float charge = chargeSeconds > 0f && firesNext[b] < double.PositiveInfinity
                ? Mathf.Clamp01(1f - (float)(firesNext[b] - now) / chargeSeconds)
                : 0f;
            Color rest = orbCued[b] ? lensOrb : cued[b] ? lensCued : lensRest;
            Tint(body.Lenses[b], Color.Lerp(rest, lensFire, Mathf.Max(flash, chargeHeat * charge)));
            body.Lenses[b].transform.localScale = Vector3.one * (DroneShape.LensRadius * (1f + chargeSwell * charge * charge));

            Renderer burst = body.Flashes[b];
            bool lit = flash > 0f || charge > 0f;
            burst.gameObject.SetActive(lit);
            if (!lit) return;

            // The flash bursts forward from the mouth along the barrel; the charge gathers round the mouth.
            Transform glow = burst.transform;
            Color color;
            if (flash > 0f)
            {
                float size = flashSize * (0.6f + 0.4f * flash);
                glow.localScale = new Vector3(size, size, size * flashStretch);
                glow.localPosition = mouths[b] + Vector3.forward * (size * flashStretch * 0.55f);
                color = (orbFired[b] ? orbFlashColor : flashColor) * (flash * flash);
            }
            else
            {
                glow.localScale = Vector3.one * (flashSize * chargeSize * charge);
                glow.localPosition = mouths[b];
                color = (orbNext[b] ? orbChargeColor : chargeColor) * (charge * charge);
            }

            glows.ShowGlow(burst, color);
        }

        // The running lights blink slowly, each out of step with the others.
        void ShowLights(Body body)
        {
            for (int l = 0; l < body.Lights.Length; l++)
            {
                double beat = now / Mathf.Max(0.1f, blinkSeconds) + body.Phase * 0.29d + l * 0.37d;
                float into = (float)(beat - System.Math.Floor(beat)) * blinkSeconds;
                float blink = blinkOnSeconds > 0f && into < blinkOnSeconds ? 1f - into / blinkOnSeconds : 0f;
                Tint(body.Lights[l], lightColor * Mathf.Lerp(lightRest, 1f, blink));
            }
        }

        void Tint(Renderer part, Color color)
        {
            block.Clear();
            block.SetColor(BaseColorId, color);
            part.SetPropertyBlock(block);
        }

        // From 1 as something happens down to 0 after <paramref name="seconds"/>; 0 before it happens.
        static float Fading(float since, float seconds)
        {
            return seconds > 0f && since >= 0f && since < seconds ? 1f - since / seconds : 0f;
        }

        // ------------------------------------------------------------------ barrels

        // Whether barrel <paramref name="barrel"/>'s arm is folded away at the lane: the side lanes' lines run one
        // above another, and those from below side by side, so neither uses the other arms.
        static float Folded(DodgeLane lane, int barrel)
        {
            bool upright = barrel == 1 || barrel == 2;
            bool level = barrel == 3 || barrel == 4;
            if (lane == DodgeLane.Below) return upright ? 1f : 0f;
            if (lane == DodgeLane.Left || lane == DodgeLane.Right) return level ? 1f : 0f;
            return 0f;
        }

        // The barrels <paramref name="incoming"/> leaves, one bit each: those on its shots' lines, or the middle one
        // for an Orb.
        int BarrelsOf(Incoming incoming)
        {
            int count = stage.ShotLines(incoming, lines);
            if (count == 0) return 1 << Middle;

            int mask = 0;
            Quaternion toDrone = Quaternion.Inverse(laneFacing[(int)incoming.Lane]);
            for (int i = 0; i < count; i++)
            {
                Vector3 line = toDrone * stage.transform.TransformDirection(lines[i]);
                int nearest = Middle;
                float best = float.PositiveInfinity;
                for (int b = 0; b < barrels.Length; b++)
                {
                    float x = line.x - barrels[b].x;
                    float y = line.y - barrels[b].y;
                    float d = x * x + y * y;
                    if (d >= best) continue;
                    best = d;
                    nearest = b;
                }

                mask |= 1 << nearest;
            }

            return mask;
        }

        // Facing straight down the lane toward the Dart, its top toward the stage's up, or toward the camera for the
        // drone below, which faces straight up.
        Quaternion FacingDown(DodgeLane lane)
        {
            Vector3 toDart = stage.LanePoint(lane, 0f) - stage.LanePoint(lane, 1f);
            Vector3 up = stage.transform.up;
            if (Mathf.Abs(Vector3.Dot(toDart.normalized, up)) > 0.9f) up = -stage.transform.forward;
            return Quaternion.LookRotation(toDart, up);
        }

        // ------------------------------------------------------------------ places

        // How far from the Dart along its lane a drone at the lane sits: where its barrels' mouths are.
        float PostDistance(DodgeLane lane)
        {
            return lane == DodgeLane.Front ? frontDistance : sideDistance[(int)lane];
        }

        Vector3 Post(DodgeLane lane)
        {
            return stage.LanePoint(lane, PostDistance(lane));
        }

        Vector3 Fly(DodgeLane from, DodgeLane to, float flight, bool leaves, bool arrives)
        {
            return path.At(Post(from), Post(to), flight, leaves, arrives, swingOut);
        }

        // How far along a lane from the Dart a drone can sit at rest with the mouths of the barrels its lane uses
        // inside the view's edge by the reach: the farthest such point, found by halving.
        float Entry(DodgeLane lane, Camera view)
        {
            float inside = 0.3f;
            float outside = 40f;
            for (int i = 0; i < 30; i++)
            {
                float middle = (inside + outside) * 0.5f;
                Vector3 post = stage.LanePoint(lane, middle);
                bool seen = true;
                for (int b = 0; b < barrels.Length && seen; b++)
                {
                    if (Folded(lane, b) > 0f) continue;

                    Vector3 point = view.WorldToViewportPoint(post + laneFacing[(int)lane] * barrels[b]);
                    seen = point.z > 0f && point.x >= reach && point.x <= 1f - reach
                        && point.y >= reach && point.y <= 1f - reach;
                }

                if (seen) inside = middle;
                else outside = middle;
            }

            return inside;
        }

        // ------------------------------------------------------------------ building

        Body BuildBody(int index, Parts parts)
        {
            var root = new GameObject("Drone " + index).transform;
            root.SetParent(transform, false);
            var body = new Body { Root = root, Phase = index * 1.7f };

            Part("Core", root, parts.Core, hullMaterials, Vector3.zero, Vector3.one);
            body.Lights[Middle] = Part("Light", root, parts.Sphere, lensMaterial, DroneShape.CoreLight,
                Vector3.one * LightRadius);
            for (int b = 0; b < DroneShape.Barrels; b++)
            {
                // The middle barrel is the core's; each other is on its own arm, hinged to the core.
                Transform holder = root;
                Vector3 mouth = mouths[b];
                if (b != Middle)
                {
                    bool upright = b == 1 || b == 2;
                    holder = new GameObject("Arm " + b).transform;
                    holder.SetParent(root, false);
                    holder.SetLocalPositionAndRotation(hinges[b].position, hinges[b].rotation);
                    Part("Arm", holder, upright ? parts.UpArm : parts.SideArm, hullMaterials, Vector3.zero, Vector3.one);
                    if (upright) body.Rails[b - 1] = Part("Rail", holder, parts.Rail, lensMaterial, Vector3.zero, Vector3.one);
                    body.Lights[b] = Part("Light", holder, parts.Sphere, lensMaterial,
                        DroneShape.LightOnArm(barrels[b].magnitude), Vector3.one * LightRadius);
                    body.Arms[b] = holder;
                }

                // The built-in sphere is 1 in radius.
                body.Lenses[b] = Part("Lens " + b, holder, parts.Sphere, lensMaterial,
                    mouth + Vector3.back * DroneShape.LensDepth, Vector3.one * DroneShape.LensRadius);
                body.Flashes[b] = Part("Flash " + b, holder, parts.Sphere, flashMaterial, mouth + Vector3.forward * 0.03f,
                    Vector3.one);
                body.Flashes[b].gameObject.SetActive(false);
            }

            root.gameObject.SetActive(false);
            return body;
        }

        static Renderer Part(string name, Transform parent, Mesh mesh, Material material, Vector3 position, Vector3 scale)
        {
            Renderer part = Shapes.CreatePart(name, parent, mesh, material);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            return part;
        }

        static Renderer Part(string name, Transform parent, Mesh mesh, Material[] materials, Vector3 position, Vector3 scale)
        {
            Renderer part = Part(name, parent, mesh, materials[0], position, scale);
            part.sharedMaterials = materials;
            return part;
        }
    }
}
