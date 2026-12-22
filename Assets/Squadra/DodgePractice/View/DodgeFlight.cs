using Squadra.DodgePractice;
using Squadra.Visuals;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// Dodge Practice's Dart, up close, and how it flies the moves the rules have it in. The Dart flies its moves
    /// rather than sliding: it leans into how fast it is moving, its nose pitching up as it lifts and down as it lowers
    /// and turning toward a roll's slide, and on coming back to the middle it passes it by a little and settles. Each
    /// move opens up its engine. A hit lights the hull white, knocks the Dart back along the bolt's way and lets it
    /// wobble back into place. At rest the Dart hovers, drifting a hair up and down and to the sides and rocking its
    /// wings a little, as a craft held in place on its thrusters does. All of this is drawn only: the spot the Dart is
    /// in is the rules', and the lean, the settle, the hover and the knock come and go around it.
    ///
    /// Its positioning thrusters fire for the motion drawn: the model is told every frame how the Dart's move, its
    /// lean, its swing past the middle and its settle change its motion, and it fires a burst away from each move as it
    /// starts and against it as the Dart slows. A hit's knock is the bolt's push, not the Dart's, and the hover holds
    /// it in place; neither fires a thruster.
    ///
    /// It sits on the stage (<see cref="DodgeStage"/>), in whose space the Dart flies. The Dart is made when the run
    /// starts; nothing is made or found per frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DodgeFlight : MonoBehaviour
    {
        // The point the Dart model names for its engine's nozzle, among the mounts its look lists.
        const string EngineMount = "Mount.Engine";

        [SerializeField] GameObject dartModel;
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
        [Tooltip("How far the Dart drifts as it hovers at rest; 0 holds it still.")]
        [SerializeField] float hoverDistance = 0.012f;
        [Tooltip("Degrees the Dart rocks its wings as it hovers.")]
        [SerializeField] float hoverRoll = 1.2f;
        [Tooltip("Seconds one slow drift of the hover takes.")]
        [SerializeField] float hoverSeconds = 2.6f;
        [Tooltip("How bright the white light on the hull flashes as it is hit.")]
        [SerializeField] float hullFlash = 5f;
        [Tooltip("Seconds the hull's flash lasts.")]
        [SerializeField] float hullFlashSeconds = 0.15f;
        [Tooltip("How bright the cool light the Dart's engine casts behind it is; 0 turns it off.")]
        [SerializeField] float engineLight = 1.5f;
        [Tooltip("The engine light's color.")]
        [SerializeField] Color engineLightColor = new Color(0.55f, 0.75f, 1f);
        [Tooltip("How far the engine light reaches.")]
        [SerializeField] float engineLightReach = 2.8f;
        // Nearer, it washes the Dart's tail pale and hides its finish: the tail and the wings' trailing edges should
        // only catch it.
        [Tooltip("How far behind the engine's nozzle the light sits, in the plume.")]
        [SerializeField] float engineLightBack = 0.7f;
        [Tooltip("How much the engine light flickers with the plume, as a share of its brightness.")]
        [SerializeField, Range(0f, 0.5f)] float engineFlicker = 0.15f;

        DodgeTuning tuning;
        Transform pivot;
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
        Light engineGlow;
        double hitAt = double.NegativeInfinity;
        Vector3 lastMove;
        float lastRoll;
        Vector2 lean;
        bool wasMoving;
        double settleAt = double.NegativeInfinity;
        Vector3 settleFrom;
        float settleRollFrom;
        Vector3 knockAlong;

        /// <summary>What moves the Dart, nose along its +Z and top along its +Y; null until it is built.</summary>
        public Transform Pivot => pivot;

        /// <summary>The Dart's model under <see cref="Pivot"/>; null where there is none.</summary>
        public Transform Model { get; private set; }

        /// <summary>Where the Dart is drawn now, from the stage's middle, in the stage's space.</summary>
        public Vector3 Offset => pivot != null ? pivot.localPosition : Vector3.zero;

        /// <summary>Makes the Dart, for a run with <paramref name="rules"/>.</summary>
        public void Build(DodgeTuning rules)
        {
            tuning = rules;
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
            BuildEngineLight(model);
            Model = model.transform;
        }

        // A cool light in the plume just behind the engine's nozzle, so what the Dart passes catches its glow. Where
        // the model names no engine mount, behind its middle.
        void BuildEngineLight(GameObject model)
        {
            if (engineLight <= 0f) return;

            Vector3 nozzle = Vector3.zero;
            INamedPoints points = model.GetComponentInChildren<INamedPoints>();
            if (points != null)
                for (int i = 0; i < points.PointCount; i++)
                    if (points.PointName(i) == EngineMount)
                        nozzle = pivot.InverseTransformPoint(points.PointPosition(i));

            engineGlow = new GameObject("Engine Light").AddComponent<Light>();
            engineGlow.transform.SetParent(pivot, false);
            engineGlow.transform.localPosition = nozzle + Vector3.back * engineLightBack;
            engineGlow.type = LightType.Point;
            engineGlow.range = engineLightReach;
            engineGlow.color = engineLightColor;
            engineGlow.intensity = engineLight;
            engineGlow.shadows = LightShadows.None;
        }

        /// <summary>A hit at <paramref name="at"/> knocks the Dart <paramref name="along"/> the bolt's way, in the stage's space.</summary>
        public void StartHit(double at, Vector3 along)
        {
            hitAt = at;
            knockAlong = along;
        }

        /// <summary>Draws the Dart as the run stands now, <paramref name="deltaTime"/> of the drill's time after the last frame.</summary>
        public void Show(DodgeRun run, float deltaTime)
        {
            ShowPose(run.Pose, run.Time, deltaTime);

            // The engine opens up through each move and settles back to cruising after it.
            bool open = run.PulseActive;
            if (engine != null && open != engineOpen) engine.Engine = open ? EngineState.Pushing : EngineState.Cruising;
            engineOpen = open;
            if (modelClock != null) modelClock.Advance(deltaTime);
        }

        // The Dart where the rules have it, leaning into its move, settling after it and knocked by a hit.
        void ShowPose(DartPose pose, double now, float deltaTime)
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

            // The hover: two slow drifts and a rocking of the wings, out of step so it never repeats exactly.
            if (hoverSeconds > 0f)
            {
                float w = (float)(now * Mathf.PI * 2d / hoverSeconds);
                move += new Vector3(Mathf.Sin(w * 0.71f + 1.3f), Mathf.Sin(w), 0f) * hoverDistance;
                roll += Mathf.Sin(w * 0.53f + 0.4f) * hoverRoll;
            }

            pivot.localPosition = move;
            pivot.localRotation = Quaternion.Euler(-lean.x, lean.y, roll);

            // The engine's light flickers a little with its plume, on the drill's clock.
            if (engineGlow != null)
                engineGlow.intensity = engineLight * (1f + engineFlicker * (Mathf.PerlinNoise((float)(now * 9d), 0.37f) * 2f - 1f));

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
    }
}
