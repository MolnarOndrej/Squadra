using Squadra.DodgePractice;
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
    /// (<see cref="DodgeCamera"/>), the wingtips' vapor trails (<see cref="WingTrails"/>) and the passing effects
    /// (<see cref="DodgeEffects"/>). It tells them what happened and draws them in order. It keeps what belongs to the
    /// whole: where the lanes leave room for hints and for the scenery passing by, and what lights up round the Dart.
    /// A hit lights the Dart's shield, a bubble of hexagonal cells (<c>Squadra/DodgeShield</c>) flaring where the bolt
    /// struck and rippling out from there, throws sparks and shakes the camera; a last-call dodge sends a golden ring
    /// out from the Dart and bursts an Orb out of the near miss, while the dodged threat's lasers go out as for any
    /// dodge.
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
        static readonly int HitDirectionId = Shader.PropertyToID("_HitDirection");
        static readonly int SpreadId = Shader.PropertyToID("_Spread");
        static readonly int FadeId = Shader.PropertyToID("_Fade");

        [SerializeField] DodgeCamera chase;
        [SerializeField] DodgeFlight flight;
        [SerializeField] DodgeShots shots;
        [SerializeField] DodgeEffects effects;
        [SerializeField] WingTrails wingTrails;
        [Tooltip("The Dart's shield, lit by a hit (Squadra/DodgeShield).")]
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
        [Tooltip("The shield bubble's size round the Dart: across, up and along.")]
        [SerializeField] Vector3 shieldSize = new Vector3(0.55f, 0.28f, 0.72f);
        [Tooltip("Seconds the shield takes to ripple out from a hit and fade.")]
        [SerializeField] float shieldSeconds = 0.42f;
        [Tooltip("How far from the Dart's middle, toward the side a hit came from, its hull vents afterwards.")]
        [SerializeField] float ventOffset = 0.12f;
        [Tooltip("How far above the Dart's middle it vents, so the vapor streams back over the hull in view.")]
        [SerializeField] float ventLift = 0.05f;
        [Tooltip("How far a last-call dodge's golden ring spreads round the Dart.")]
        [SerializeField] float waveRadius = 0.9f;
        [Tooltip("Seconds a last-call dodge's golden ring takes to spread and fade.")]
        [SerializeField] float waveSeconds = 0.45f;
        [SerializeField, ColorUsage(false, true)] Color shieldColor = new Color(0.35f, 1.05f, 2.4f);
        [SerializeField, ColorUsage(false, true)] Color waveColor = new Color(4f, 2.6f, 0.8f);

        MaterialPropertyBlock block;
        DodgeTuning tuning;
        DodgeLanes lanes;
        Transform shield;
        Renderer shieldRenderer;
        Transform wave;
        Renderer waveRenderer;
        bool built;
        double now;
        double lastShown = double.NaN;
        double hitAt = double.NegativeInfinity;
        double waveAt = double.NegativeInfinity;
        Vector3 hitDirection = Vector3.forward;

        /// <summary>The camera the drill is seen through.</summary>
        public Camera View => chase != null ? chase.View : null;

        /// <summary>
        /// How fast the world flies past now, 1 at the drill's base speed, as the scenery has it: the wingtips' trails
        /// stream back at it and the view widens with it.
        /// </summary>
        public float WorldPace { get; set; } = 1f;

        /// <summary>How far into a rush's look the drill is, from 0 for none to 1 for all of it: the view widens with it.</summary>
        public float Rush { get; set; }

        /// <summary>The Dart's middle as it stands now, in the world.</summary>
        public Vector3 DartPoint => built ? flight.Pivot.position : transform.position;

        /// <summary>Where the Dart is drawn now, from the stage's middle, in the stage's space.</summary>
        public Vector3 DartOffset => built ? flight.Offset : Vector3.zero;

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
            if (wingTrails != null && flight.Model != null) wingTrails.Build(transform, flight.Pivot, flight.Model, View);
            shots.Build(rules, lanes, chase, effects);

            shieldRenderer = Shapes.CreatePart("Shield", transform, Resources.GetBuiltinResource<Mesh>("Sphere.fbx"), shieldMaterial);
            shield = shieldRenderer.transform;
            shield.gameObject.SetActive(false);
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

        /// <summary>Something reached the Dart: a hit bursts on it, a caught Orb shrinks into it, the rest fly on.</summary>
        public void Resolve(DodgeOutcome outcome)
        {
            // What was never drawn changes nothing on stage.
            if (!built || !shots.Resolve(outcome, flight.Offset)) return;

            double at = outcome.Incoming.CrossingTime;
            Vector3 lane = DodgeLanes.Direction(outcome.Incoming.Lane);
            Vector3 along = transform.TransformDirection(-lane);
            if (outcome.Result == DodgeResult.Hit)
            {
                // The shield lights round the Dart, flaring where the bolt struck, and the Dart is knocked back
                // along the bolt's way.
                hitAt = at;
                hitDirection = lane;
                shield.gameObject.SetActive(true);
                flight.StartHit(at, -lane);
                chase.StartHit(at);
                if (effects != null)
                {
                    effects.Sparks(DartPoint, along);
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

        /// <summary>Draws the run as it stands now.</summary>
        public void Show(DodgeRun run)
        {
            if (!built) return;

            now = run.Time;
            float deltaTime = double.IsNaN(lastShown) ? 0f : (float)(now - lastShown);
            lastShown = now;

            // The Dart first: everything else is drawn from where it stands.
            flight.Show(run, deltaTime);
            shots.Show(now, flight.Offset);
            ShowShield();
            ShowWave();
            if (wingTrails != null) wingTrails.Show(deltaTime, WorldPace);
            PlaceCamera(deltaTime);
        }

        /// <summary>A manoeuvre begins: the view widens a touch.</summary>
        public void Manoeuvre(DodgeManoeuvre manoeuvre)
        {
            if (built) chase.StartMove(now);
        }

        void PlaceCamera(float deltaTime)
        {
            chase.Place(now, flight.Offset, WorldPace, Rush, deltaTime);
        }

        // The shield bubble round the Dart: a flare where the bolt struck, a ring of cells rippling out from there,
        // fading as it goes.
        void ShowShield()
        {
            if (!shield.gameObject.activeSelf) return;

            float t = (float)((now - hitAt) / shieldSeconds);
            if (t >= 1f || t < 0f)
            {
                shield.gameObject.SetActive(false);
                return;
            }

            shield.localPosition = flight.Offset;
            shield.localScale = shieldSize * (0.92f + 0.08f * Mathf.Sqrt(t));
            block.Clear();
            block.SetColor(BaseColorId, shieldColor);
            block.SetVector(HitDirectionId, hitDirection);
            block.SetFloat(SpreadId, Mathf.Sqrt(t));
            block.SetFloat(FadeId, (1f - t) * (1f - t));
            shieldRenderer.SetPropertyBlock(block);
            block.Clear();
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
