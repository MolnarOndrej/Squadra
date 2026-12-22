using Squadra.DodgePractice;
using Squadra.Visuals;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// Dodge Practice's Dart, up close, and how it flies the moves the rules have it in. The Dart flies its moves
    /// rather than sliding: it leans into how fast it is moving, its nose pitching up as it lifts and down as it lowers
    /// and turning toward a roll's slide, and on coming back to the middle it passes it by a little and settles. Each
    /// move opens up its engine. A hit lights the hull for an instant, knocks the Dart back along the bolt's way and
    /// lets it wobble back into place. At rest the Dart hovers, drifting a hair up and down and to the sides and rocking its
    /// wings a little, as a craft held in place on its thrusters does. All of this is drawn only: the spot the Dart is
    /// in is the rules', and the lean, the settle, the hover and the knock come and go around it.
    ///
    /// Its positioning thrusters fire for the motion drawn: the model is told every frame how the Dart's move, its
    /// lean, its swing past the middle and its settle change its motion, and it fires a burst away from each move as it
    /// starts and against it as the Dart slows. A hit's knock is the bolt's push, not the Dart's, and the hover holds
    /// it in place; neither fires a thruster. Once its shield is gone the Dart leaves the drill, its engine wide open.
    ///
    /// It sits on the stage (<see cref="DodgeStage"/>), in whose space the Dart flies. The Dart is made when the run
    /// starts; nothing is made or found per frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DodgeFlight : MonoBehaviour
    {
        // How far away the leaving Dart stops being drawn, in Dart lengths.
        const float OutOfSight = 90f;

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
        [Tooltip("How far a bolt's hit knocks the Dart along its way; a wide ray's, harder, knocks it farther.")]
        [SerializeField] float knockDistance = 0.18f;
        [Tooltip("Degrees the Dart wobbles after a bolt's hit; more after a wide ray's.")]
        [SerializeField] float knockRoll = 18f;
        [Tooltip("Seconds the Dart takes to come back from a hit.")]
        [SerializeField] float knockSeconds = 0.5f;
        [Tooltip("How far the Dart drifts as it hovers at rest; 0 holds it still.")]
        [SerializeField] float hoverDistance = 0.012f;
        [Tooltip("Degrees the Dart rocks its wings as it hovers.")]
        [SerializeField] float hoverRoll = 1.2f;
        [Tooltip("Seconds one slow drift of the hover takes.")]
        [SerializeField] float hoverSeconds = 2.6f;
        [Tooltip("How fast the Dart gathers speed as it flies away, in Dart lengths per second each second: to the side, up and ahead.")]
        [SerializeField] Vector3 leaveThrust = new Vector3(2.2f, 1.1f, 13f);
        [Tooltip("Degrees it banks into its turn away.")]
        [SerializeField] float leaveBank = 38f;
        [Tooltip("How bright the white light on the hull flashes as it is hit; much brighter and it outshines the impact on the shield.")]
        [SerializeField] float hullFlash = 1.2f;
        [Tooltip("Seconds the hull's flash lasts.")]
        [SerializeField] float hullFlashSeconds = 0.15f;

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
        double hitAt = double.NegativeInfinity;
        float hitWeight = 1f;
        Vector3 lastMove;
        float lastRoll;
        Vector2 lean;
        bool wasMoving;
        double settleAt = double.NegativeInfinity;
        Vector3 settleFrom;
        float settleRollFrom;
        Vector3 knockAlong;
        double leaveAt = double.PositiveInfinity;

        /// <summary>What moves the Dart, nose along its +Z and top along its +Y; null until it is built.</summary>
        public Transform Pivot => pivot;

        /// <summary>The Dart's model under <see cref="Pivot"/>; null where there is none.</summary>
        public Transform Model { get; private set; }

        /// <summary>Where the Dart is drawn now, from the stage's middle, in the stage's space.</summary>
        public Vector3 Offset => pivot != null ? pivot.localPosition : Vector3.zero;

        /// <summary>How far of <see cref="Offset"/> the Dart has flown away from its place in the drill.</summary>
        public Vector3 Away { get; private set; }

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
            if (engine != null)
            {
                engine.Engine = EngineState.Cruising;
                // What the Dart passes catches its flame's glow.
                engine.EngineCastsLight = true;
            }

            IBankControl bank = model.GetComponentInChildren<IBankControl>();
            if (bank != null) bank.Bank = 0f;
            // The engine's easing, flicker and puffs and the thrusters' bursts keep the drill's time, pausing and
            // slowing with it.
            modelClock = model.GetComponentInChildren<IClockControl>();
            if (modelClock != null) modelClock.TakeClock();
            thrusters = model.GetComponentInChildren<IThrusterControl>();
            Model = model.transform;
        }

        /// <summary>
        /// A hit at <paramref name="at"/> knocks the Dart <paramref name="along"/> the shot's way, in the stage's space,
        /// <paramref name="weight"/> times as far as a bolt does.
        /// </summary>
        public void StartHit(double at, Vector3 along, float weight)
        {
            hitAt = at;
            hitWeight = weight;
            knockAlong = along;
        }

        /// <summary>
        /// The Dart leaves the drill at <paramref name="at"/>: it gathers itself, opens its engine, banks away and is
        /// gone into the distance ahead.
        /// </summary>
        public void StartLeaving(double at)
        {
            leaveAt = at;
        }

        /// <summary>The Dart is not in the drill: it is not drawn.</summary>
        public void StayAway()
        {
            if (pivot != null) pivot.gameObject.SetActive(false);
        }

        /// <summary>Draws the Dart as the run stands now, <paramref name="deltaTime"/> of the drill's time after the last frame.</summary>
        public void Show(DodgeRun run, float deltaTime)
        {
            ShowPose(run.Pose, run.Time, deltaTime);

            // The engine opens up through each move and settles back to cruising after it.
            bool open = run.PulseActive || run.Time >= leaveAt;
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
                float left = (1f - knock) * (1f - knock) * hitWeight;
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

            Quaternion heading = Leave((float)(now - leaveAt), ref roll);
            pivot.localPosition = move + Away;
            // From here on it is less than a dot.
            if (Away.sqrMagnitude > OutOfSight * OutOfSight && pivot.gameObject.activeSelf) pivot.gameObject.SetActive(false);
            pivot.localRotation = heading * Quaternion.Euler(-lean.x, lean.y, roll);

            if (flash == null) return;
            float lit = (float)((now - hitAt) / hullFlashSeconds);
            bool on = lit >= 0f && lit < 1f;
            if (flash.enabled != on) flash.enabled = on;
            if (on) flash.intensity = hullFlash * (1f - lit) * (1f - lit);
        }

        // The Dart's way out of the drill: it draws back a little, then surges ahead, up and to the side, its nose along
        // its way and banked into the turn. Sets how far away it is and returns the way it heads.
        Quaternion Leave(float since, ref float roll)
        {
            Away = Vector3.zero;
            if (!(since > 0f)) return Quaternion.identity;

            const float Gather = 0.35f;
            float back = since < Gather ? Mathf.Sin(since / Gather * Mathf.PI) : 0f;
            float surge = Mathf.Max(0f, since - Gather * 0.5f);
            Away = leaveThrust * (0.5f * surge * surge) + Vector3.back * (0.07f * back);

            // It eases into its heading, which is the same all the way as it gathers speed evenly every way.
            float turned = Mathf.SmoothStep(0f, 1f, surge / 0.7f);
            roll -= Mathf.Sign(leaveThrust.x) * leaveBank * turned * (1f - 0.5f * Mathf.SmoothStep(0f, 1f, (surge - 0.8f) / 1.2f));
            return leaveThrust.sqrMagnitude > 1e-6f
                ? Quaternion.Slerp(Quaternion.identity, Quaternion.LookRotation(leaveThrust), turned)
                : Quaternion.identity;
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
