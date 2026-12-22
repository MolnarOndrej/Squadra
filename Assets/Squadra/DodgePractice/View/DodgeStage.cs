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
    /// The stage puts its parts together, each a component beside it that draws its own share: the Dart and how it
    /// flies (<see cref="DodgeFlight"/>), what is on its way (<see cref="DodgeShots"/>), the camera
    /// (<see cref="DodgeCamera"/>) and the passing effects (<see cref="DodgeEffects"/>). It tells them what happened
    /// and draws them in order. It keeps what belongs to the whole: where the lanes leave room for hints and for the
    /// scenery passing by, and what lights up round the Dart.
    /// A hit is taken by the Dart's shield (<see cref="EnergyShield"/>), which lights where the shot struck it and
    /// spreads its energy from there, splashes sparks off it and shakes the camera, a wide ray harder than a bolt. The
    /// shield shows the energy it has left, and the hit that takes the last of it breaks it and calls off whatever is
    /// still on its way. A last-call dodge sends a golden
    /// ring out from the Dart and bursts an Orb out of the near miss, while the dodged threat's lasers go out as for
    /// any dodge.
    ///
    /// The stage's own frame has the Dart's neutral middle at its origin, its nose along +Z and its top along +Y, and
    /// the lanes run in it as <see cref="DodgeLanes"/> has them. The stage stands far beyond the backdrop camera's far
    /// plane, so neither camera draws what the other one shows. Everything is made when the run starts; nothing is made
    /// or found per frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DodgeStage : MonoBehaviour
    {
        static readonly DodgeLane[] Lanes = { DodgeLane.Left, DodgeLane.Right, DodgeLane.Front, DodgeLane.Below };
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] DodgeCamera chase;
        [SerializeField] DodgeFlight flight;
        [SerializeField] DodgeShots shots;
        [SerializeField] DodgeEffects effects;
        [Tooltip("The Dart's shield, lit by a hit (Squadra/EnergyShield).")]
        [SerializeField] Material shieldMaterial;
        [Tooltip("An additive material, tinted by vertex color: the last call's ring.")]
        [SerializeField] Material glowMaterial;

        [Header("Hints")]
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
        [Tooltip("The shield's size round the Dart: across, up and along; large enough to hold all of it, the wingtips "
            + "and the nose a tenth inside, so a hit's dent doesn't reach them.")]
        [SerializeField] Vector3 shieldSize = new Vector3(0.86f, 0.36f, 1.44f);
        [Tooltip("The shield's middle, from the Dart's: behind it, as the Dart is widest at its tail.")]
        [SerializeField] Vector3 shieldMiddle = new Vector3(0f, 0.01f, -0.14f);
        [Tooltip("The color a shot burns in on the shield as it strikes, before it cools to the shield's own.")]
        [SerializeField, ColorUsage(false, true)] Color shieldHeat = new Color(3.4f, 0.95f, 0.22f);
        [Tooltip("How bright a hit's light on the shield shines on the Dart; 0 turns it off.")]
        [SerializeField] float shieldLight = 1.6f;
        [Tooltip("How much harder than a bolt's hit the shield's breaking shakes the camera.")]
        [SerializeField] float breakShake = 2.4f;
        [Tooltip("From how many places round the shield sparks fly as it breaks.")]
        [SerializeField] int breakBursts = 7;
        [Tooltip("How far from the Dart's middle, toward the side a hit came from, its hull vents afterwards.")]
        [SerializeField] float ventOffset = 0.12f;
        [Tooltip("How far above the Dart's middle it vents, so the vapor streams back over the hull in view.")]
        [SerializeField] float ventLift = 0.05f;
        [Tooltip("How far a last-call dodge's golden ring spreads round the Dart.")]
        [SerializeField] float waveRadius = 0.9f;
        [Tooltip("Seconds a last-call dodge's golden ring takes to spread and fade.")]
        [SerializeField] float waveSeconds = 0.45f;
        [SerializeField, ColorUsage(false, true)] Color waveColor = new Color(4f, 2.6f, 0.8f);

        MaterialPropertyBlock block;
        DodgeTuning tuning;
        DodgeLanes lanes;
        EnergyShield shield;
        Transform wave;
        Renderer waveRenderer;
        bool built;
        double now;
        double lastShown = double.NaN;
        double waveAt = double.NegativeInfinity;

        /// <summary>The camera the drill is seen through.</summary>
        public Camera View => chase != null ? chase.View : null;

        /// <summary>
        /// How fast the world flies past now, 1 at the drill's base speed, as the scenery has it: the view widens with
        /// it.
        /// </summary>
        public float WorldPace { get; set; } = 1f;

        /// <summary>How far into a rush's look the drill is, from 0 for none to 1 for all of it: the view widens with it.</summary>
        public float Rush { get; set; }

        /// <summary>The Dart's middle as it stands now, in the world.</summary>
        public Vector3 DartPoint => built ? flight.Pivot.position : transform.position;

        /// <summary>
        /// Where the Dart is drawn now, from the stage's middle, in the stage's space; as it leaves the drill, its place
        /// in it.
        /// </summary>
        public Vector3 DartOffset => built ? flight.Offset - flight.Away : Vector3.zero;

        /// <summary>How far the view ahead has slid as the camera turned; see <see cref="DodgeCamera.Slid"/>.</summary>
        public Vector2 ViewSlid => built ? chase.Slid : Vector2.zero;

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
                Vector3 hint = DodgeLanes.Direction(Lanes[i]) * hintDistance + DodgeLanes.Outward(Lanes[i]) * hintOffset;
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
            return transform.TransformPoint(DodgeLanes.Direction(lane) * hintDistance + DodgeLanes.Outward(lane) * hintOffset);
        }

        /// <summary>A point <paramref name="distance"/> along <paramref name="lane"/> from the Dart's middle at rest, in the world.</summary>
        public Vector3 LanePoint(DodgeLane lane, float distance)
        {
            return transform.TransformPoint(DodgeLanes.Direction(lane) * distance);
        }

        /// <summary>
        /// The lines across its lane that <paramref name="incoming"/>'s shots fly along, one through each spot it
        /// covers, written into <paramref name="lines"/> as offsets from the lane's line in the stage's own space; how
        /// many there are. An Orb has none: it flies down the lane's line.
        /// </summary>
        public int ShotLines(Incoming incoming, Vector3[] lines)
        {
            return incoming.IsThreat ? lanes.LinesOf(incoming, lines) : 0;
        }

        /// <summary>
        /// Makes the Dart, the pool of bolts, lasers and Orbs, and the effects for a run with <paramref name="rules"/>.
        /// </summary>
        public void Build(DodgeTuning rules)
        {
            if (chase == null || flight == null || shots == null)
            {
                Debug.LogError("Squadra: Dodge Practice's stage is missing its camera, flight or shots. "
                    + "Run Squadra > Build Dodge Practice Scene.", this);
                return;
            }

            tuning = rules;
            lanes = new DodgeLanes(rules);
            block = new MaterialPropertyBlock();

            flight.Build(rules);
            shield = new EnergyShield("Shield", transform, shieldMaterial, shieldSize, shieldLight);
            PlaceShield();
            shots.Build(rules, lanes, chase, effects, shield);
            waveRenderer = Shapes.CreatePart("Last Call Ring", transform, RingShape.Make(0.025f), glowMaterial);
            wave = waveRenderer.transform;
            wave.gameObject.SetActive(false);
            built = true;
            if (effects != null) effects.Build(this);
            PlaceCamera(0f);
        }

        // ------------------------------------------------------------------ the run

        /// <summary>
        /// How fast <paramref name="incoming"/> moves on screen, against its own speed, if it is seen from
        /// <paramref name="from"/> along its lane on (<see cref="DodgeShots.ShownPace"/>).
        /// </summary>
        public float ShownPace(Incoming incoming, float from)
        {
            return shots.ShownPace(incoming, from);
        }

        /// <summary>A threat or an Orb appears at the far end of its lane.</summary>
        public void Launch(Incoming incoming)
        {
            Launch(incoming, (float)incoming.SpawnDistance);
        }

        /// <summary>
        /// A threat or an Orb is launched, to be seen from <paramref name="from"/> along its lane on, where the drone
        /// that fires it sits, and its lasers run from there.
        /// </summary>
        public void Launch(Incoming incoming, float from)
        {
            if (built) shots.Launch(incoming, from);
        }

        /// <summary>Something reached the Dart: a hit bursts on its shield, a caught Orb shrinks into it, the rest fly on.</summary>
        public void Resolve(DodgeOutcome outcome)
        {
            // What was never drawn changes nothing on stage.
            if (!built || !shots.Resolve(outcome, flight.Offset, out Vector3 contact)) return;

            double at = outcome.Incoming.CrossingTime;
            Vector3 lane = DodgeLanes.Direction(outcome.Incoming.Lane);
            Vector3 along = transform.TransformDirection(-lane);
            if (outcome.Result == DodgeResult.Hit)
            {
                // The shield takes the shot where and as hard as it struck, and the Dart is knocked back along the
                // shot's way.
                float strength = DodgeShots.StrengthOf(outcome.Incoming);
                float weight = ShieldStrength.Size(strength);
                shield.Strike(at, contact, shieldHeat, strength);
                shield.Energy = (float)outcome.ShieldEnergy / DodgeTuning.FullShield;
                if (outcome.BrokeShield) BreakShield(at, contact);
                flight.StartHit(at, -lane, weight);
                chase.StartHit(at, outcome.BrokeShield ? Mathf.Max(weight, breakShake) : weight);
                if (effects != null)
                {
                    effects.Sparks(transform.TransformPoint(contact), transform.TransformDirection((contact - shield.Root.localPosition).normalized),
                        weight);
                    // The struck side vents for a moment: the side the bolt came from.
                    if (along.sqrMagnitude > 1e-6f)
                        effects.StartVent(flight.Pivot, flight.Pivot.InverseTransformDirection(-along.normalized) * ventOffset + Vector3.up * ventLift);
                }
            }
            else if (outcome.EarnedOrb && effects != null)
            {
                effects.OrbBurst(DartPoint, along);
            }

            if (outcome.Result == DodgeResult.LastCallDodged)
            {
                chase.StartLastCall(at);
                waveAt = at;
                wave.gameObject.SetActive(true);
            }
        }

        // The shield tears open from where the last shot struck, sparks fly off it all round, and nothing more comes.
        void BreakShield(double at, Vector3 contact)
        {
            shield.Break(at, contact);
            shots.CallOff(at);
            if (effects == null) return;

            for (int i = 0; i < breakBursts; i++)
            {
                Vector3 outward = Random.onUnitSphere;
                Vector3 on = shield.Contact(shield.Root.localPosition, outward);
                effects.Sparks(transform.TransformPoint(on), transform.TransformDirection(outward), 0.5f);
            }
        }

        /// <summary>The run is over: what is still on its way to the Dart goes out.</summary>
        public void CallOff()
        {
            if (built) shots.CallOff(now);
        }

        /// <summary>The Dart leaves the drill and flies away into the distance.</summary>
        public void Leave()
        {
            if (built) flight.StartLeaving(now);
        }

        /// <summary>There is no Dart to fly while the player is grounded: the drill's space stands empty.</summary>
        public void StayAway()
        {
            if (built) flight.StayAway();
        }

        /// <summary>Draws the run as it stands now.</summary>
        public void Show(DodgeRun run)
        {
            if (!built) return;

            now = run.Time;
            float deltaTime = double.IsNaN(lastShown) ? 0f : (float)(now - lastShown);
            lastShown = now;

            // The Dart first: everything else is drawn from where it stands.
            flight.Show(run, deltaTime);
            PlaceShield();
            shots.Show(now, flight.Offset);
            shield.Show(now);
            ShowWave();
            PlaceCamera(deltaTime);
        }

        /// <summary>A manoeuvre begins: the view widens a touch.</summary>
        public void Manoeuvre(DodgeManoeuvre manoeuvre)
        {
            if (built) chase.StartMove(now);
        }

        // Round the Dart as it flies, turning with it, so its wings stay inside through a roll and a hit's knock.
        void PlaceShield()
        {
            Quaternion turn = flight.Pivot.localRotation;
            shield.Place(flight.Offset + turn * shieldMiddle, turn);
        }

        void OnDestroy()
        {
            shield?.Destroy();
        }

        void PlaceCamera(float deltaTime)
        {
            chase.Place(now, flight.Offset - flight.Away, flight.Away, WorldPace, Rush, deltaTime);
        }

        // A last-call dodge's golden ring, spreading out from the Dart, turned to the camera, and fading.
        void ShowWave()
        {
            if (!wave.gameObject.activeSelf) return;

            float t = (float)((now - waveAt) / waveSeconds);
            if (t >= 1f || t < 0f)
            {
                wave.gameObject.SetActive(false);
                return;
            }

            float spread = 1f - (1f - t) * (1f - t);
            wave.localPosition = flight.Offset;
            if (View != null) wave.rotation = View.transform.rotation;
            wave.localScale = Vector3.one * (waveRadius * (0.2f + 0.8f * spread));
            block.SetColor(BaseColorId, waveColor * ((1f - t) * (1f - t)));
            waveRenderer.SetPropertyBlock(block);
        }
    }
}
