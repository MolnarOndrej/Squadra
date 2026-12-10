using Squadra.DodgePractice;
using Squadra.Visuals;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// What Dodge Practice shows in 3D: the Dart up close from a chase camera close behind and a little above it, and the bolts,
    /// bars, salvos and Orbs on their way with the targeting lasers that warn of them. It draws a <see cref="DodgeRun"/> as it
    /// stands and decides nothing.
    ///
    /// The stage's own frame has the Dart's neutral middle at its origin, its nose along +Z and its top along +Y.
    /// The lanes come straight in: from the left along -X, from the right along +X, from ahead along +Z and from
    /// below along -Y. The rules' five spots stand where the manoeuvres take the Dart: the middle, lifted, lowered,
    /// slid left and slid right. Each bolt of a threat flies along its lane through the spots it covers, so a bolt
    /// from the side passes along the middle row and one from below up the middle column, and a salvo is the
    /// parallel bolts through every spot but its gap: what is drawn is what the rules decide. A bar from ahead is
    /// one tall shot standing across the middle column. A threat that hits bursts on the Dart and the shot
    /// that struck stops there; everything else flies on past the Dart, faster, until it is well off screen, so
    /// what has gone by clears the view quickly and never reads as something still to come. A caught Orb shrinks
    /// into the Dart.
    ///
    /// From the moment a threat appears, a thin laser runs down its lane along each line one of its shots will
    /// fly, ending just past the spot it covers nearest the Dart, so the lasers from ahead and from below, which the
    /// camera sees along one line, point in from opposite ends; a salvo's gap has none. A laser brightens as the threat comes, flares
    /// through its last call, when a move that escapes it earns an Orb, and goes out as the threat arrives. A
    /// threat from the side or below is seen only over the end of its lane, so its lasers are its cue. The camera
    /// holds its framing whatever the Dart does.
    ///
    /// A bolt is a white-hot core with a fading tail behind it and a light that glints on the hull as it passes;
    /// an Orb, a small cut amber crystal (<see cref="OrbModel"/>), carries a golden light. A hit flashes a shield ring round the Dart, throws sparks and shakes the camera;
    /// a last-call dodge turns the dodged threat's lasers into a golden streak and bursts an Orb out of the near
    /// miss. Each move opens up the Dart's engine. The camera trails a little of the Dart's move, a moment late, and
    /// keeps its heading.
    ///
    /// The Dart's positioning thrusters fire for the motion drawn: the stage tells the model every frame how the
    /// Dart's move, its lean, its swing past the middle and its settle change its motion, and the model fires a
    /// burst away from each move as it starts and against it as the Dart slows. A hit's knock is the bolt's push,
    /// not the Dart's, and fires nothing.
    ///
    /// The Dart flies its moves rather than sliding: it leans into how fast it is moving, its nose pitching up as
    /// it lifts and down as it lowers and turning toward a roll's slide, and on coming back to the middle it
    /// passes it by a little and settles. The camera's view widens a touch as each move starts, and more for a
    /// last-call dodge. A hit lights the hull white, knocks the Dart back along the bolt's way and lets it wobble
    /// back into place. All of this is drawn only: the spot the Dart is in is the rules', and the lean, the settle
    /// and the knock come and go around it.
    ///
    /// The stage stands far beyond the backdrop camera's far plane, so neither camera draws what the other one
    /// shows. Everything is made when the run starts; nothing is made or found per frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DodgeStage : MonoBehaviour
    {
        const int Slots = 10;
        const int MaxBolts = 4;
        const int RingSegments = 64;
        const int RingSides = 8;
        const float CatchSeconds = 0.15f;
        const float SameLine = 0.001f;
        static readonly Quaternion AlongZ = Quaternion.Euler(90f, 0f, 0f);
        static readonly DodgeLane[] Lanes = { DodgeLane.Left, DodgeLane.Right, DodgeLane.Front, DodgeLane.Below };
        static readonly DodgeSpot[] SpotOrder = { DodgeSpot.Center, DodgeSpot.Up, DodgeSpot.Down, DodgeSpot.Left, DodgeSpot.Right };
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        // One threat or Orb on screen; it outlives its place in the run until it has faded.
        sealed class Slot
        {
            public Transform Root;
            public readonly Transform[] Bolts = new Transform[MaxBolts];
            public readonly Renderer[] BoltRenderers = new Renderer[MaxBolts];
            public readonly Vector3[] Lines = new Vector3[MaxBolts];
            public readonly Transform[] Tails = new Transform[MaxBolts];
            public readonly Renderer[] TailRenderers = new Renderer[MaxBolts];
            public readonly Transform[] Lasers = new Transform[MaxBolts];
            public readonly Renderer[] LaserRenderers = new Renderer[MaxBolts];
            public float LaserLength;
            public int BoltCount;
            public int StruckBolt;
            public Transform Bar;
            public Renderer BarRenderer;
            public bool IsBar;
            public Transform Burst;
            public Renderer BurstRenderer;
            public Transform Orb;
            public OrbModel OrbModel;
            public Light Glow;
            public Incoming Incoming;
            public DodgeResult Result;
            public bool Resolved;
        }

        [SerializeField] GameObject dartModel;
        [SerializeField] Camera view;
        [SerializeField] Material boltMaterial;
        [Tooltip("The Orb's cut crystal (Squadra/OrbCrystal).")]
        [SerializeField] Material orbMaterial;
        [SerializeField] Material laserMaterial;
        [Tooltip("An additive material, tinted by vertex color: the bolts' tails and the shield ring.")]
        [SerializeField] Material glowMaterial;
        [SerializeField] DodgeEffects effects;

        [Header("Camera")]
        [Tooltip("Where the camera sits, from the Dart's middle: close behind it and a little above, so the Dart's "
            + "moves and its thrusters show up close, high enough to see the lanes from the sides and below.")]
        [SerializeField] Vector3 cameraOffset = new Vector3(0f, 0.85f, -2.1f);
        [Tooltip("The point the camera looks at, from the Dart's middle.")]
        [SerializeField] Vector3 lookAt = new Vector3(0f, -0.15f, 0.5f);
        [SerializeField, Range(20f, 90f)] float fieldOfView = 50f;
        [Tooltip("How much of the Dart's move the camera follows: 0 holds it still, 1 keeps the Dart in place.")]
        [SerializeField, Range(0f, 1f)] float follow = 0.2f;
        [Tooltip("Roughly how many seconds the camera takes to catch up with the Dart.")]
        [SerializeField] float followLag = 0.12f;
        [Tooltip("How far a hit shakes the camera at first.")]
        [SerializeField] float shakeDistance = 0.05f;
        [Tooltip("Seconds a hit's shake takes to die away.")]
        [SerializeField] float shakeSeconds = 0.35f;
        [Tooltip("Degrees the view widens as a move starts.")]
        [SerializeField] float moveKick = 2.5f;
        [Tooltip("Degrees the view widens for a last-call dodge.")]
        [SerializeField] float lastCallKick = 6f;
        [Tooltip("Seconds the view takes to widen and come back.")]
        [SerializeField] float kickSeconds = 0.35f;

        [Header("Flight")]
        [Tooltip("Degrees the Dart leans for each Dart length per second it moves: its nose up or down as it lifts or "
            + "lowers, and toward a roll's slide.")]
        [SerializeField] float leanPerSpeed = 3f;
        [Tooltip("The most the nose pitches up or down.")]
        [SerializeField] float leanPitch = 14f;
        [Tooltip("The most the nose turns toward a roll's slide.")]
        [SerializeField] float leanYaw = 8f;
        [Tooltip("Roughly how many seconds the lean takes to follow the move.")]
        [SerializeField] float leanLag = 0.05f;
        [Tooltip("How far past the middle the Dart swings on its way back, as a share of the move's travel.")]
        [SerializeField, Range(0f, 0.3f)] float settleOvershoot = 0.07f;
        [Tooltip("Degrees a roll swings past level on its way back.")]
        [SerializeField] float settleRoll = 10f;
        [Tooltip("Seconds the Dart takes to settle in the middle.")]
        [SerializeField] float settleSeconds = 0.4f;
        [Tooltip("How far a hit knocks the Dart along the bolt's way.")]
        [SerializeField] float knockDistance = 0.18f;
        [Tooltip("Degrees the Dart wobbles after a hit.")]
        [SerializeField] float knockRoll = 18f;
        [Tooltip("Seconds the Dart takes to come back from a hit.")]
        [SerializeField] float knockSeconds = 0.5f;
        [Tooltip("How bright the white light on the hull flashes as it is hit.")]
        [SerializeField] float hullFlash = 5f;
        [Tooltip("Seconds the hull's flash lasts.")]
        [SerializeField] float hullFlashSeconds = 0.15f;

        [Header("Lanes")]
        [Tooltip("How many times its own speed a shot or a missed Orb flies on at once past the Dart, to clear the view.")]
        [SerializeField] float flyOnSpeedUp = 2.5f;
        [Tooltip("How far past the Dart a shot or a missed Orb flies on, well off screen, before it is gone.")]
        [SerializeField] float flyOnDistance = 14f;
        [Tooltip("How far past the Dart a laser reaches. Keep it short: the lasers from ahead and from below run "
            + "along the same line on screen and are told apart by the end they come from.")]
        [SerializeField] float laserPast = 0.25f;
        [Tooltip("How far along its lane, before the Dart, a lane's key hint stands.")]
        [SerializeField] float hintDistance = 0.75f;
        [Tooltip("How far a lane's key hint stands off its lane: above the side lanes, right of the others.")]
        [SerializeField] float hintOffset = 0.65f;

        [Header("Scenery's room")]
        [Tooltip("How far clear of a lane's lines, past the spots the Dart can be in, anything passing by keeps.")]
        [SerializeField] float laneClear = 0.5f;
        [Tooltip("How far clear of a key hint anything passing by keeps.")]
        [SerializeField] float hintClear = 1f;
        [Tooltip("How far out to either side of the Dart the frame's edges run, from the inner edge to the outer.")]
        [SerializeField] Vector2 frameAcross = new Vector2(2.4f, 7f);
        [Tooltip("How far below and above the Dart the frame's edges run.")]
        [SerializeField] Vector2 frameUpDown = new Vector2(-3.5f, 2.2f);

        [Header("Look")]
        [SerializeField] float laserWidth = 0.012f;
        [Tooltip("How much wider a laser grows through its threat's last call.")]
        [SerializeField] float lastCallWidening = 2f;
        [SerializeField] float boltRadius = 0.022f;
        [SerializeField] float boltLength = 0.24f;
        [Tooltip("How much thicker than a bolt a bar is.")]
        [SerializeField] float barThickness = 1.3f;
        [Tooltip("How far round its girdle an Orb's crystal reaches from its middle, the Dart being 1 long.")]
        [SerializeField] float orbRadius = 0.065f;
        [Tooltip("How long a bolt's tail is, in seconds of its flight.")]
        [SerializeField] float tailSeconds = 0.2f;
        [Tooltip("How wide a bolt's tail starts, against the bolt.")]
        [SerializeField] float tailWidth = 1.6f;
        [Tooltip("How far the light of a bolt or an Orb reaches.")]
        [SerializeField] float lightRange = 1.6f;
        [SerializeField] float lightIntensity = 1.6f;
        [Tooltip("Seconds a hit's burst lasts.")]
        [SerializeField] float burstSeconds = 0.35f;
        [Tooltip("How far around the Dart a hit's shield ring spreads.")]
        [SerializeField] float shieldRadius = 0.55f;
        [Tooltip("Seconds a last-call dodge's golden streak takes to fade.")]
        [SerializeField] float streakSeconds = 0.55f;
        [Tooltip("How much wider than a laser the golden streak starts.")]
        [SerializeField] float streakWidening = 3f;
        [Tooltip("A laser as its threat appears.")]
        [SerializeField, ColorUsage(false, true)] Color laserFaint = new Color(0.35f, 0.02f, 0.02f);
        [Tooltip("A laser just before its threat's last call.")]
        [SerializeField, ColorUsage(false, true)] Color laserCue = new Color(1.6f, 0.08f, 0.06f);
        [Tooltip("A laser through its threat's last call.")]
        [SerializeField, ColorUsage(false, true)] Color laserLastCall = new Color(5f, 0.6f, 0.4f);
        [SerializeField, ColorUsage(false, true)] Color boltColor = new Color(1.8f, 1.05f, 0.4f);
        [SerializeField, ColorUsage(false, true)] Color tailColor = new Color(1.8f, 0.32f, 0.07f);
        [SerializeField] Color boltLight = new Color(1f, 0.5f, 0.2f);
        [SerializeField] Color orbLight = new Color(1f, 0.78f, 0.3f);
        [SerializeField, ColorUsage(false, true)] Color hitColor = new Color(6f, 1.4f, 0.6f);
        [SerializeField, ColorUsage(false, true)] Color shieldColor = new Color(0.5f, 1.5f, 3.2f);
        [SerializeField, ColorUsage(false, true)] Color streakColor = new Color(6f, 3.6f, 1.2f);

        readonly Slot[] slots = new Slot[Slots];
        MaterialPropertyBlock block;
        DodgeTuning tuning;
        Transform pivot;
        Transform shield;
        Renderer shieldRenderer;
        IEngineControl engine;
        IClockControl modelClock;
        IThrusterControl thrusters;
        bool flying;
        Vector3 flownAt;
        Quaternion flownTurn = Quaternion.identity;
        Vector3 flownVelocity;
        Vector3 flownSpin;
        bool engineOpen;
        Light flash;
        Vector3 cameraFollow;
        double now;
        double lastShown = double.NaN;
        double hitAt = double.NegativeInfinity;
        Vector3 lastMove;
        float lastRoll;
        Vector2 lean;
        bool wasMoving;
        double settleAt = double.NegativeInfinity;
        Vector3 settleFrom;
        float settleRollFrom;
        double kickAt = double.NegativeInfinity;
        float kickSize;
        Vector3 knockAlong;

        /// <summary>The camera the drill is seen through.</summary>
        public Camera View => view;

        /// <summary>The Dart's middle as it stands now, in the world.</summary>
        public Vector3 DartPoint => pivot != null ? pivot.position : transform.position;

        /// <summary>Where the Dart is drawn now, from the stage's middle, in the stage's space.</summary>
        public Vector3 DartOffset => pivot != null ? pivot.localPosition : Vector3.zero;

        /// <summary>
        /// Somewhere across the view, in the stage's space, that something <paramref name="radius"/> wide flying
        /// straight past along the lanes from ahead never crosses a lane's line, a key hint or the Dart: out at the
        /// frame's sides, from below the lanes to above them, never on the rows the side lanes fly along nor, below
        /// the Dart, the columns the lane from below rises up. Random each time; allocates nothing.
        /// </summary>
        public Vector2 ClearPoint(float radius)
        {
            float row = (tuning != null ? (float)tuning.LiftTravel : 0.5f) + laneClear + radius;
            float column = (tuning != null ? (float)tuning.SlideTravel : 0.55f) + laneClear + radius;
            for (int attempt = 0; attempt < 24; attempt++)
            {
                var point = new Vector2(
                    Random.Range(frameAcross.x, frameAcross.y) * (Random.value < 0.5f ? -1f : 1f),
                    Random.Range(frameUpDown.x, frameUpDown.y));
                if (Mathf.Abs(point.y) < row) continue;
                if (point.y < 0f && Mathf.Abs(point.x) < column) continue;
                if (NearHint(point, radius)) continue;
                return point;
            }

            // Out at the top of the frame's far side, where nothing is.
            return new Vector2(frameAcross.y, frameUpDown.y);
        }

        // Within reach of a hint standing beside a lane that crosses the Dart's plane.
        bool NearHint(Vector2 point, float radius)
        {
            for (int i = 0; i < Lanes.Length; i++)
            {
                if (Lanes[i] == DodgeLane.Front) continue; // its hint stands ahead, on the row of the side lanes
                Vector3 hint = Direction(Lanes[i]) * hintDistance + Outward(Lanes[i]) * hintOffset;
                if ((new Vector2(hint.x, hint.y) - point).sqrMagnitude < (hintClear + radius) * (hintClear + radius))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Beside a lane, in the world, clear of what comes down it: above the lanes from the sides, to the right of
        /// the lanes ahead and below.
        /// </summary>
        public Vector3 HintPoint(DodgeLane lane)
        {
            return transform.TransformPoint(Direction(lane) * hintDistance + Outward(lane) * hintOffset);
        }

        /// <summary>
        /// Makes the Dart, the pool of bolts, lasers and Orbs, and the effects for a run with <paramref name="rules"/>.
        /// </summary>
        public void Build(DodgeTuning rules)
        {
            tuning = rules;
            block = new MaterialPropertyBlock();

            BuildDart();
            Mesh tail = BuildTailMesh();
            Mesh crystal = OrbModel.BuildCrystal();
            for (int i = 0; i < slots.Length; i++)
                slots[i] = BuildSlot(i, tail, crystal);

            shieldRenderer = Part("Shield", transform, BuildRingMesh(0.04f), glowMaterial, Vector3.zero, Quaternion.identity, Vector3.one);
            shield = shieldRenderer.transform;
            shield.gameObject.SetActive(false);
            if (effects != null) effects.Build(this);
            PlaceCamera(0f);
        }

        // ------------------------------------------------------------------ the run

        /// <summary>A threat or an Orb appears at the far end of its lane.</summary>
        public void Launch(Incoming incoming)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                Slot slot = slots[i];
                if (slot.Incoming != null) continue;

                slot.Incoming = incoming;
                slot.Resolved = false;
                slot.StruckBolt = -1;
                Vector3 direction = Direction(incoming.Lane);
                Quaternion facing = Facing(incoming.Lane);
                slot.Root.localRotation = facing;
                slot.Root.localScale = Vector3.one;

                slot.BoltCount = incoming.IsThreat ? LinesOf(incoming, direction, slot.Lines) : 0;
                slot.IsBar = incoming.Kind == IncomingKind.Bar;
                Quaternion toRoot = Quaternion.Inverse(facing);
                block.SetColor(BaseColorId, boltColor);
                slot.Bar.gameObject.SetActive(slot.IsBar);
                slot.Bar.localScale = BarScale(1f);
                slot.BarRenderer.SetPropertyBlock(block);
                for (int b = 0; b < MaxBolts; b++)
                {
                    bool shown = b < slot.BoltCount && !slot.IsBar;
                    slot.Bolts[b].gameObject.SetActive(shown);
                    if (!shown) continue;

                    slot.Bolts[b].localPosition = toRoot * slot.Lines[b];
                    slot.Bolts[b].localScale = BoltScale(1f);
                    slot.BoltRenderers[b].SetPropertyBlock(block);
                }

                // A bar has no tails: behind it they would stretch it into a tall column on screen.
                block.SetColor(BaseColorId, tailColor);
                Vector3 middle = Vector3.zero;
                for (int b = 0; b < MaxBolts; b++)
                {
                    if (b < slot.BoltCount) middle += toRoot * slot.Lines[b];
                    bool shown = b < slot.BoltCount && !slot.IsBar;
                    slot.Tails[b].gameObject.SetActive(shown);
                    if (!shown) continue;

                    slot.Tails[b].localPosition = toRoot * slot.Lines[b];
                    slot.Tails[b].localScale = TailScale(incoming, 1f);
                    slot.TailRenderers[b].SetPropertyBlock(block);
                }

                // One light for the threat, among its shots; an Orb's is golden.
                slot.Glow.transform.localPosition = slot.BoltCount > 0 ? middle / slot.BoltCount : Vector3.zero;
                slot.Glow.color = incoming.IsThreat ? boltLight : orbLight;
                slot.Glow.intensity = 0f;

                // Each laser runs from where the threat appears, through its line's spot, on past the Dart.
                float far = (float)incoming.SpawnDistance;
                slot.LaserLength = far + laserPast;
                for (int b = 0; b < MaxBolts; b++)
                {
                    bool shown = b < slot.BoltCount;
                    slot.Lasers[b].gameObject.SetActive(shown);
                    if (!shown) continue;

                    slot.Lasers[b].SetLocalPositionAndRotation(slot.Lines[b] + direction * ((far - laserPast) * 0.5f), facing * AlongZ);
                    slot.Lasers[b].localScale = LaserScale(slot.LaserLength, 1f);
                }

                slot.Orb.gameObject.SetActive(!incoming.IsThreat);
                slot.Orb.localScale = Vector3.one;
                slot.Burst.gameObject.SetActive(false);
                slot.Root.gameObject.SetActive(true);
                return;
            }

            Debug.LogWarning("Squadra: Dodge Practice has more on its way than it can show; one launch is not drawn.", this);
        }

        /// <summary>Something reached the Dart: a hit bursts on it, a caught Orb shrinks into it, the rest fly on.</summary>
        public void Resolve(DodgeOutcome outcome)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                Slot slot = slots[i];
                if (slot.Incoming != outcome.Incoming) continue;

                slot.Resolved = true;
                slot.Result = outcome.Result;

                // A last-call dodge keeps its lasers a moment longer, as the golden streak.
                bool streak = outcome.Result == DodgeResult.LastCallDodged;
                for (int b = 0; b < MaxBolts; b++)
                    slot.Lasers[b].gameObject.SetActive(streak && b < slot.BoltCount);

                Vector3 along = transform.TransformDirection(-Direction(outcome.Incoming.Lane));
                if (outcome.Result == DodgeResult.Hit)
                {
                    // The shot along the line the Dart was on stops there and bursts: a bar, the whole of it.
                    Vector3 on = Across(Direction(outcome.Incoming.Lane), pivot.localPosition);
                    slot.StruckBolt = Nearest(slot, on);
                    if (slot.IsBar)
                    {
                        slot.Bar.gameObject.SetActive(false);
                        for (int b = 0; b < slot.BoltCount; b++)
                            slot.Tails[b].gameObject.SetActive(false);
                    }
                    else if (slot.StruckBolt >= 0)
                    {
                        slot.Bolts[slot.StruckBolt].gameObject.SetActive(false);
                        slot.Tails[slot.StruckBolt].gameObject.SetActive(false);
                    }

                    block.SetColor(BaseColorId, hitColor);
                    slot.BurstRenderer.SetPropertyBlock(block);
                    slot.Burst.gameObject.SetActive(true);

                    // The shield ring flashes round the Dart, turned to the camera so it reads as a ring, and the
                    // Dart is knocked back along the bolt's way.
                    hitAt = outcome.Incoming.CrossingTime;
                    knockAlong = -Direction(outcome.Incoming.Lane);
                    if (view != null) shield.rotation = view.transform.rotation;
                    shield.gameObject.SetActive(true);
                    if (effects != null) effects.Sparks(DartPoint, along);
                }
                else if (outcome.EarnedOrb && effects != null)
                {
                    effects.OrbBurst(DartPoint, along);
                }

                if (outcome.Result == DodgeResult.LastCallDodged) Kick(outcome.Incoming.CrossingTime, lastCallKick);

                return;
            }
        }

        /// <summary>Draws the run as it stands now.</summary>
        public void Show(DodgeRun run)
        {
            if (pivot == null) return;

            now = run.Time;
            float deltaTime = double.IsNaN(lastShown) ? 0f : (float)(now - lastShown);
            lastShown = now;
            ShowDart(run.Pose, deltaTime);

            // The engine opens up through each move and settles back to cruising after it.
            bool open = run.PulseActive;
            if (engine != null && open != engineOpen) engine.Engine = open ? EngineState.Pushing : EngineState.Cruising;
            engineOpen = open;
            if (modelClock != null) modelClock.Advance(deltaTime);

            for (int i = 0; i < slots.Length; i++)
                if (slots[i].Incoming != null)
                    ShowSlot(slots[i]);
            ShowShield();
            PlaceCamera(deltaTime);
        }

        /// <summary>A manoeuvre begins: the view widens a touch.</summary>
        public void Manoeuvre(DodgeManoeuvre manoeuvre)
        {
            if (pivot == null) return;

            Kick(now, moveKick);
        }

        void Kick(double at, float size)
        {
            // A kick still widening the view more than this one keeps going.
            if (KickAt(at) >= size) return;

            kickAt = at;
            kickSize = size;
        }

        // How many degrees the view is widened at a moment: quickly out, eased back.
        float KickAt(double at)
        {
            float t = (float)(at - kickAt);
            if (t < 0f || t >= kickSeconds || kickSize <= 0f) return 0f;

            const float Out = 0.05f;
            if (t < Out) return kickSize * t / Out;
            float back = 1f - (t - Out) / Mathf.Max(0.001f, kickSeconds - Out);
            return kickSize * back * back;
        }

        // The Dart where the rules have it, leaning into its move, settling after it and knocked by a hit.
        void ShowDart(DartPose pose, float deltaTime)
        {
            var move = new Vector3((float)pose.Slide, (float)pose.Lift, 0f);
            float roll = (float)pose.Roll;

            // The lean follows how fast the Dart moves, a moment late; it holds still while the drill does.
            if (deltaTime > 0f)
            {
                Vector3 velocity = (move - lastMove) / deltaTime;
                var target = new Vector2(Mathf.Clamp(velocity.y * leanPerSpeed, -leanPitch, leanPitch),
                    Mathf.Clamp(velocity.x * leanPerSpeed, -leanYaw, leanYaw));
                lean = Vector2.Lerp(lean, target, leanLag > 0f ? 1f - Mathf.Exp(-deltaTime / leanLag) : 1f);
            }

            // Back in the middle, the Dart swings past it the way it came and settles.
            bool moving = !pose.IsNeutral;
            if (wasMoving && !moving)
            {
                settleAt = now;
                settleFrom = new Vector3(Mathf.Sign(lastMove.x) * (float)tuning.SlideTravel * (Mathf.Abs(lastMove.x) > 1e-5f ? 1f : 0f),
                    Mathf.Sign(lastMove.y) * (float)tuning.LiftTravel * (Mathf.Abs(lastMove.y) > 1e-5f ? 1f : 0f), 0f);
                settleRollFrom = Mathf.Abs(lastRoll) > 1e-3f ? Mathf.Sign(lastRoll) : 0f;
            }

            wasMoving = moving;
            lastMove = move;
            lastRoll = roll;

            float settle = Swing((float)((now - settleAt) / settleSeconds));
            move += settleFrom * (settleOvershoot * settle);
            roll += settleRollFrom * settleRoll * settle;
            Fly(move, Quaternion.Euler(-lean.x, lean.y, roll), deltaTime);

            // A hit pushes the Dart along the bolt's way at once and lets it wobble back.
            float knock = (float)((now - hitAt) / knockSeconds);
            if (knock >= 0f && knock < 1f)
            {
                float left = (1f - knock) * (1f - knock);
                move += knockAlong * (knockDistance * Mathf.Sin(knock * Mathf.PI * 3f) * left);
                float side = knockAlong.x != 0f ? -Mathf.Sign(knockAlong.x) : 1f;
                roll += side * knockRoll * Mathf.Sin(knock * Mathf.PI * 4f) * left;
            }

            pivot.localPosition = move;
            pivot.localRotation = Quaternion.Euler(-lean.x, lean.y, roll);

            if (flash == null) return;
            float lit = (float)((now - hitAt) / hullFlashSeconds);
            bool on = lit >= 0f && lit < 1f;
            if (flash.enabled != on) flash.enabled = on;
            if (on) flash.intensity = hullFlash * (1f - lit) * (1f - lit);
        }

        // Tells the model how the motion the Dart flies itself changed since the last frame, as the world sees it,
        // so its thrusters fire for it. A still drill changes nothing.
        void Fly(Vector3 at, Quaternion turn, float deltaTime)
        {
            if (thrusters == null || deltaTime <= 0f) return;

            Vector3 velocity = (at - flownAt) / deltaTime;
            (turn * Quaternion.Inverse(flownTurn)).ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > 180f) angle -= 360f;
            Vector3 spin = Mathf.Abs(angle) > 1e-4f ? axis * (angle / deltaTime) : Vector3.zero;
            if (flying)
                thrusters.ChangeMotion(transform.TransformVector(velocity - flownVelocity),
                    transform.TransformDirection(spin - flownSpin));

            flying = true;
            flownAt = at;
            flownTurn = turn;
            flownVelocity = velocity;
            flownSpin = spin;
        }

        // A swing past the middle and back, dying away over t from 0 to 1: first the way past, then a little back.
        static float Swing(float t)
        {
            if (t < 0f || t >= 1f) return 0f;
            return -Mathf.Sin(t * Mathf.PI * 2f) * (1f - t) * (1f - t);
        }

        void ShowShield()
        {
            if (!shield.gameObject.activeSelf) return;

            float t = (float)((now - hitAt) / burstSeconds);
            if (t >= 1f || t < 0f)
            {
                shield.gameObject.SetActive(false);
                return;
            }

            shield.localPosition = pivot.localPosition;
            shield.localScale = Vector3.one * (shieldRadius * (0.45f + 0.55f * Mathf.Sqrt(t)));
            block.SetColor(BaseColorId, shieldColor * (1f - t));
            shieldRenderer.SetPropertyBlock(block);
        }

        void ShowSlot(Slot slot)
        {
            Incoming incoming = slot.Incoming;
            float distance = (float)incoming.DistanceAt(now);

            // Past the Dart, whatever flies on speeds up and keeps going until it is well off screen, shrinking
            // away over the last of the way.
            // A shot from ahead or from below flies on toward the camera behind and above the Dart, so it is gone
            // before it gets near, where it would fill the view.
            float boost = 1f;
            float fade = 1f;
            if (distance < 0f)
            {
                boost = flyOnSpeedUp;
                distance *= flyOnSpeedUp;
                float reach = incoming.Lane == DodgeLane.Below ? Mathf.Min(flyOnDistance, cameraOffset.y * 0.75f)
                    : incoming.Lane == DodgeLane.Front ? Mathf.Min(flyOnDistance, -cameraOffset.z * 0.75f)
                    : flyOnDistance;
                float shrink = Mathf.Max(0.01f, reach * 0.3f);
                fade = Mathf.Clamp01((reach + distance) / shrink);
            }

            slot.Root.localPosition = Direction(incoming.Lane) * distance;
            bool done = fade <= 0f;

            if (slot.Resolved && slot.Result == DodgeResult.Caught)
            {
                float t = (float)((now - incoming.CrossingTime) / CatchSeconds);
                slot.Root.localPosition = pivot.localPosition;
                slot.Orb.localScale = Vector3.one * Mathf.Max(0f, 1f - t);
                slot.OrbModel.Show(now, transform.rotation);
                done = t >= 1f;
            }
            else if (!incoming.IsThreat)
            {
                slot.Orb.localScale = Vector3.one * fade;
                slot.OrbModel.Show(now, transform.rotation);
            }
            else
            {
                Vector3 scale = BoltScale(fade);
                Vector3 tail = TailScale(incoming, fade, boost);
                for (int b = 0; b < slot.BoltCount; b++)
                {
                    slot.Bolts[b].localScale = scale;
                    slot.Tails[b].localScale = tail;
                }

                slot.Bar.localScale = BarScale(fade);
                if (!slot.Resolved) ShowLasers(slot);
                else if (slot.Result == DodgeResult.LastCallDodged) done = ShowStreak(slot) && done;
            }

            // The light brightens as the threat nears, so it glints on the hull as it passes, and fades with it.
            float near = Mathf.Clamp01(1f - Mathf.Abs(distance) / Mathf.Max(0.01f, (float)incoming.SpawnDistance));
            slot.Glow.intensity = lightIntensity * fade * (0.25f + 0.75f * near * near);

            if (slot.Resolved && slot.Result == DodgeResult.Hit)
            {
                float t = (float)((now - incoming.CrossingTime) / burstSeconds);
                slot.Burst.localPosition = pivot.localPosition;
                slot.Burst.localScale = Vector3.one * (boltRadius * 2f * (1f + t * 3f));
                if (t >= 1f) slot.Burst.gameObject.SetActive(false);
                done = done && t >= 1f;
            }

            if (!done) return;

            slot.Incoming = null;
            slot.Root.gameObject.SetActive(false);
            slot.Burst.gameObject.SetActive(false);
        }

        // A threat's lasers burn gold for a moment after a last-call dodge and fade out; true once they have.
        bool ShowStreak(Slot slot)
        {
            float t = (float)((now - slot.Incoming.CrossingTime) / streakSeconds);
            bool over = t >= 1f;
            float left = Mathf.Clamp01(1f - t);
            block.SetColor(BaseColorId, streakColor * (left * left));
            Vector3 scale = LaserScale(slot.LaserLength, 1f + (streakWidening - 1f) * left);
            for (int b = 0; b < slot.BoltCount; b++)
            {
                slot.Lasers[b].gameObject.SetActive(!over);
                slot.Lasers[b].localScale = scale;
                slot.LaserRenderers[b].SetPropertyBlock(block);
            }

            return over;
        }

        // A tail as long as the bolt flies in its tail's time, behind the bolt; longer as it speeds away.
        Vector3 TailScale(Incoming incoming, float fade, float boost = 1f)
        {
            float width = boltRadius * tailWidth * fade;
            return new Vector3(width, width, (float)incoming.Speed * boost * tailSeconds * fade);
        }

        // A bar stands up across the middle column, from just below the lowered spot to just above the lifted
        // one; the capsule stands two units tall along its Y, which the slot's root keeps upright for the lane ahead.
        Vector3 BarScale(float fade)
        {
            float diameter = boltRadius * 2f * barThickness * fade;
            return new Vector3(diameter, ((float)tuning.LiftTravel + boltRadius * barThickness) * fade, diameter);
        }

        Vector3 BoltScale(float fade)
        {
            float diameter = boltRadius * 2f * fade;
            return new Vector3(diameter, boltLength * 0.5f * fade, diameter);
        }

        // A laser of the given length, widened by the given factor; the cylinder stands two units tall.
        Vector3 LaserScale(float length, float widening)
        {
            float width = laserWidth * widening;
            return new Vector3(width, length * 0.5f, width);
        }

        // A threat's lasers brighten from faint to the cue as it comes, flare through its last call, and stay
        // lit, dimmer, once a move would be too late.
        void ShowLasers(Slot slot)
        {
            Incoming incoming = slot.Incoming;
            Color color;
            float widening = 1f;
            if (now < incoming.LastCallOpens)
            {
                float t = Mathf.Clamp01((float)((now - incoming.LaunchTime) / (incoming.LastCallOpens - incoming.LaunchTime)));
                float flicker = 0.85f + 0.15f * Mathf.Sin((float)(now * 70d));
                color = Color.Lerp(laserFaint, laserCue, t * t) * flicker;
            }
            else if (now <= incoming.LastCallCloses)
            {
                color = laserLastCall;
                widening = lastCallWidening;
            }
            else
            {
                color = laserCue;
            }

            block.SetColor(BaseColorId, color);
            Vector3 scale = LaserScale(slot.LaserLength, widening);
            for (int b = 0; b < slot.BoltCount; b++)
            {
                slot.Lasers[b].localScale = scale;
                slot.LaserRenderers[b].SetPropertyBlock(block);
            }
        }

        // The camera keeps its heading: it trails a share of the Dart's move a moment late, and a hit shakes it.
        void PlaceCamera(float deltaTime)
        {
            if (view == null) return;

            Vector3 target = pivot != null ? pivot.localPosition * follow : Vector3.zero;
            float step = followLag > 0f ? 1f - Mathf.Exp(-deltaTime / followLag) : 1f;
            cameraFollow = Vector3.Lerp(cameraFollow, target, step);

            Vector3 shake = Vector3.zero;
            float since = (float)(now - hitAt);
            if (since >= 0f && since < shakeSeconds)
            {
                float left = 1f - since / shakeSeconds;
                shake = new Vector3(Mathf.Sin(since * 61f), Mathf.Sin(since * 47f + 1.3f), 0f) * (shakeDistance * left * left);
            }

            view.transform.SetPositionAndRotation(transform.TransformPoint(cameraOffset + cameraFollow + shake),
                Quaternion.LookRotation(transform.TransformDirection(lookAt - cameraOffset), transform.up));
            view.fieldOfView = fieldOfView + KickAt(now);
        }

        // ------------------------------------------------------------------ lanes and spots

        // From the Dart toward where the lane comes from.
        static Vector3 Direction(DodgeLane lane)
        {
            switch (lane)
            {
                case DodgeLane.Left: return Vector3.left;
                case DodgeLane.Right: return Vector3.right;
                case DodgeLane.Front: return Vector3.forward;
                default: return Vector3.down;
            }
        }

        // Which way a lane's hint stands off its lane.
        static Vector3 Outward(DodgeLane lane)
        {
            return lane == DodgeLane.Left || lane == DodgeLane.Right ? Vector3.up : Vector3.right;
        }

        // Turned to fly down the lane, toward the Dart.
        static Quaternion Facing(DodgeLane lane)
        {
            Vector3 along = -Direction(lane);
            return Quaternion.LookRotation(along, lane == DodgeLane.Below ? Vector3.forward : Vector3.up);
        }

        Vector3 SpotPoint(DodgeSpot spot)
        {
            switch (spot)
            {
                case DodgeSpot.Up: return new Vector3(0f, (float)tuning.LiftTravel, 0f);
                case DodgeSpot.Down: return new Vector3(0f, (float)-tuning.LiftTravel, 0f);
                case DodgeSpot.Left: return new Vector3((float)-tuning.SlideTravel, 0f, 0f);
                case DodgeSpot.Right: return new Vector3((float)tuning.SlideTravel, 0f, 0f);
                default: return Vector3.zero;
            }
        }

        // A point's place across a lane: where on the lane's cross-section the line through it runs.
        static Vector3 Across(Vector3 direction, Vector3 point)
        {
            return point - direction * Vector3.Dot(point, direction);
        }

        // The lines across the lane that a threat's bolts fly along: one through each spot it covers, spots on
        // the same line sharing one bolt.
        int LinesOf(Incoming incoming, Vector3 direction, Vector3[] lines)
        {
            int count = 0;
            foreach (DodgeSpot spot in SpotOrder)
            {
                if (!incoming.Covers(spot)) continue;

                Vector3 line = Across(direction, SpotPoint(spot));
                bool known = false;
                for (int i = 0; i < count && !known; i++)
                    known = (lines[i] - line).sqrMagnitude < SameLine;
                if (!known && count < lines.Length) lines[count++] = line;
            }

            return count;
        }

        static int Nearest(Slot slot, Vector3 across)
        {
            int nearest = -1;
            float best = float.PositiveInfinity;
            for (int b = 0; b < slot.BoltCount; b++)
            {
                float d = (slot.Lines[b] - across).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                nearest = b;
            }

            return nearest;
        }

        // ------------------------------------------------------------------ building

        void BuildDart()
        {
            pivot = new GameObject("Dart").transform;
            pivot.SetParent(transform, false);
            if (dartModel == null)
            {
                Debug.LogError("Squadra: Dodge Practice has no Dart model. Run Squadra > Build Dodge Practice Scene.", this);
                return;
            }

            // A white light just above the hull flashes it as a hit lands.
            flash = new GameObject("Hull Flash").AddComponent<Light>();
            flash.transform.SetParent(pivot, false);
            flash.transform.localPosition = new Vector3(0f, 0.35f, -0.1f);
            flash.type = LightType.Point;
            flash.range = 1.2f;
            flash.color = Color.white;
            flash.shadows = LightShadows.None;
            flash.enabled = false;

            // The close-up model lies as the battlefield lays it: nose along +X, top toward -Z, left wing along +Y.
            GameObject model = Instantiate(dartModel, pivot);
            model.name = dartModel.name;
            model.transform.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.left);
            IPaintControl paint = model.GetComponentInChildren<IPaintControl>();
            if (paint != null) paint.Paint = Palette.Blue;
            engine = model.GetComponentInChildren<IEngineControl>();
            if (engine != null) engine.Engine = EngineState.Cruising;
            IBankControl bank = model.GetComponentInChildren<IBankControl>();
            if (bank != null) bank.Bank = 0f;
            // The engine's easing, flicker and puffs and the thrusters' bursts keep the drill's time, pausing and
            // slowing with it.
            modelClock = model.GetComponentInChildren<IClockControl>();
            if (modelClock != null) modelClock.TakeClock();
            thrusters = model.GetComponentInChildren<IThrusterControl>();
        }

        Slot BuildSlot(int index, Mesh tail, Mesh crystal)
        {
            var root = new GameObject("Incoming " + index).transform;
            root.SetParent(transform, false);

            // The capsule stands along its Y; the slot's root faces down the lane.
            Mesh capsule = Resources.GetBuiltinResource<Mesh>("Capsule.fbx");
            Mesh sphere = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            var slot = new Slot { Root = root };
            for (int b = 0; b < MaxBolts; b++)
            {
                Renderer bolt = Part("Bolt " + b, root, capsule, boltMaterial, Vector3.zero, AlongZ, BoltScale(1f));
                slot.Bolts[b] = bolt.transform;
                slot.BoltRenderers[b] = bolt;
                Renderer trail = Part("Tail " + b, root, tail, glowMaterial, Vector3.zero, Quaternion.identity, Vector3.one);
                slot.Tails[b] = trail.transform;
                slot.TailRenderers[b] = trail;
            }

            slot.BarRenderer = Part("Bar", root, capsule, boltMaterial, Vector3.zero, Quaternion.identity, Vector3.one);
            slot.Bar = slot.BarRenderer.transform;
            slot.Bar.gameObject.SetActive(false);

            var glow = new GameObject("Light").AddComponent<Light>();
            glow.transform.SetParent(root, false);
            glow.type = LightType.Point;
            glow.range = lightRange;
            glow.shadows = LightShadows.None;
            glow.intensity = 0f;
            slot.Glow = glow;

            slot.OrbModel = new OrbModel(root, crystal, orbMaterial, orbRadius);
            slot.Orb = slot.OrbModel.Root;

            // The lasers and the burst stay put on the stage, not with the threat flying on.
            Mesh cylinder = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
            for (int b = 0; b < MaxBolts; b++)
            {
                Renderer laser = Part("Laser " + index + "." + b, transform, cylinder, laserMaterial, Vector3.zero, Quaternion.identity, Vector3.one);
                laser.gameObject.SetActive(false);
                slot.Lasers[b] = laser.transform;
                slot.LaserRenderers[b] = laser;
            }

            slot.BurstRenderer = Part("Burst " + index, transform, sphere, boltMaterial, Vector3.zero, Quaternion.identity, Vector3.one);
            slot.Burst = slot.BurstRenderer.transform;
            slot.Burst.gameObject.SetActive(false);
            root.gameObject.SetActive(false);
            return slot;
        }

        static Renderer Part(string name, Transform parent, Mesh mesh, Material material, Vector3 position,
            Quaternion rotation, Vector3 scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetLocalPositionAndRotation(position, rotation);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        // A cone from a unit circle round Z at its base to a point at -Z 1, white at the base and fading to nothing
        // at the point through its vertex colors, which the additive glow material multiplies in.
        static Mesh BuildTailMesh()
        {
            const int sides = 12;
            var vertices = new Vector3[sides + 2];
            var colors = new Color[vertices.Length];
            var triangles = new int[sides * 6];
            for (int s = 0; s < sides; s++)
            {
                float a = s * Mathf.PI * 2f / sides;
                vertices[s] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                colors[s] = Color.white;
            }

            int tip = sides;
            int cap = sides + 1;
            vertices[tip] = new Vector3(0f, 0f, -1f);
            colors[tip] = new Color(1f, 1f, 1f, 0f);
            vertices[cap] = Vector3.zero;
            colors[cap] = Color.white;
            int t = 0;
            for (int s = 0; s < sides; s++)
            {
                int next = (s + 1) % sides;
                triangles[t++] = s;
                triangles[t++] = next;
                triangles[t++] = tip;
                triangles[t++] = next;
                triangles[t++] = s;
                triangles[t++] = cap;
            }

            var mesh = new Mesh { name = "Dodge Bolt Tail", vertices = vertices, colors = colors, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // A ring of radius 1 around Z, its tube <paramref name="tube"/> thick.
        static Mesh BuildRingMesh(float tube)
        {
            var vertices = new Vector3[(RingSegments + 1) * (RingSides + 1)];
            var normals = new Vector3[vertices.Length];
            var colors = new Color[vertices.Length];
            var triangles = new int[RingSegments * RingSides * 6];
            for (int s = 0; s <= RingSegments; s++)
            {
                float a = s * Mathf.PI * 2f / RingSegments;
                var center = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                for (int k = 0; k <= RingSides; k++)
                {
                    float b = k * Mathf.PI * 2f / RingSides;
                    Vector3 normal = center * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b);
                    int v = s * (RingSides + 1) + k;
                    vertices[v] = center + normal * tube;
                    normals[v] = normal;
                    colors[v] = Color.white;
                }
            }

            int t = 0;
            for (int s = 0; s < RingSegments; s++)
                for (int k = 0; k < RingSides; k++)
                {
                    int a = s * (RingSides + 1) + k;
                    int b = a + RingSides + 1;
                    triangles[t++] = a;
                    triangles[t++] = a + 1;
                    triangles[t++] = b;
                    triangles[t++] = b;
                    triangles[t++] = a + 1;
                    triangles[t++] = b + 1;
                }

            var mesh = new Mesh { name = "Dodge Ring", vertices = vertices, normals = normals, colors = colors, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
