using System.Collections.Generic;
using Squadra.Visuals;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace Squadra
{
    /// <summary>
    /// The Showcase: one model at a time from its <see cref="ShowcaseModels"/> list, lit in the middle of an
    /// otherwise empty scene over the space backdrop, laid as the game lays it (flat in the battlefield's
    /// plane, front along +X). Its <see cref="ShowcaseCamera"/> orbits and zooms around it, and its
    /// <see cref="ShowcasePanel"/> offers what every model gets (the preset angles, a turntable, the model's
    /// named points) and the actions the model offers through its controls (<see cref="IPaintControl"/>,
    /// <see cref="IEngineControl"/>, <see cref="IBankControl"/>, <see cref="IChargeControl"/>), plus a flight
    /// mode for a model with both an engine and a bank, flying a fixed loop with its engine state and bank
    /// following its motion through <see cref="DartMotion"/>. Nothing here is particular to the Dart.
    ///
    /// An authoring scene, played in the Editor only. Edit Mode shows the list's first model still, from the
    /// top preset, at its defaults (for a model painted in its owner's color, Blue). The model is made when
    /// the scene opens and is never saved. Nothing a run changes is kept.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class Showcase : MonoBehaviour
    {
        /// <summary>The layer the model is drawn on: only the Showcase's camera and lights see it.</summary>
        public const string ModelLayer = "Showcase";

        const string HolderName = "Showcase Model (made on load, not saved)";
        const HideFlags Transient = HideFlags.DontSave | HideFlags.NotEditable;

        // How much closer and further than its closest view the wheel lets a model be seen.
        const float ClosestZoom = 0.15f;
        const float FarthestZoom = 12f;

        [SerializeField] ShowcaseModels models;
        [SerializeField] ShowcaseCamera orbit;
        [SerializeField] ShowcasePanel panel;

        [Tooltip("How fast the turntable turns the model, in degrees per second.")]
        [SerializeField] float turntableSpeed = 20f;

        [Tooltip("The loop the model flies in flight mode.")]
        [SerializeField] ShowcaseFlight flight = new ShowcaseFlight();

        readonly DartMotion motion = new DartMotion();
        GameObject holder;
        GameObject instance;
        GameObject shownSource;
        int shown = -1;
        float length = 1f;
        float closestHeight = 2f;
        bool turntable;
        float turntableAngle;
        bool flying;
        float flightTime;
        EngineState engineBeforeFlight;
        float bankBeforeFlight;

        /// <summary>The models the Showcase can show, in order.</summary>
        public IReadOnlyList<ShowcaseModel> Models => models != null ? models.Models : System.Array.Empty<ShowcaseModel>();

        /// <summary>The index of the model shown, or -1.</summary>
        public int Shown => shown;

        /// <summary>The camera the model is seen through.</summary>
        public Camera Camera => orbit != null ? orbit.Camera : null;

        /// <summary>The shown model's paint, or null when it has none; likewise for its other controls.</summary>
        public IPaintControl Paint { get; private set; }

        public IEngineControl Engine { get; private set; }

        public IBankControl Bank { get; private set; }

        public IChargeControl Charge { get; private set; }

        public INamedPoints Points { get; private set; }

        /// <summary>How the view's edges are smoothed, for this run.</summary>
        public AntialiasingMode Antialiasing
        {
            get => orbit != null ? orbit.Antialiasing : AntialiasingMode.None;
            set
            {
                if (orbit != null) orbit.Antialiasing = value;
            }
        }

        /// <summary>True for a model that can fly: one whose engine state and bank can follow its motion.</summary>
        public bool CanFly => Engine != null && Bank != null;

        /// <summary>True while the model flies its loop.</summary>
        public bool Flying => flying;

        /// <summary>True while the turntable turns the model; it holds still while the model flies.</summary>
        public bool Turntable
        {
            get => turntable;
            set => turntable = value;
        }

        void OnEnable()
        {
            // Script reload calls OnDisable and OnEnable again, but not Start.
            ShowModel(0);
            if (Application.isPlaying && panel != null) panel.Bind(this);
        }

        void OnDisable()
        {
            Clear();
        }

        void Update()
        {
            if (!Application.isPlaying)
            {
                // The list's first model was changed in the Inspector: show the new one.
                IReadOnlyList<ShowcaseModel> list = Models;
                if (list.Count > 0 && list[0].Model != shownSource) ShowModel(0);
                return;
            }

            // What the pointer does over the panel is the panel's. The camera runs on real time, as the
            // turntable and the flight do, whatever game speed the settings hold.
            bool overPanel = panel != null && panel.IsPointerOver();
            if (orbit != null) orbit.Tick(overPanel);
            if (panel != null && !overPanel && PointerPressed()) panel.Blur();

            float deltaTime = Time.unscaledDeltaTime;
            if (flying)
            {
                flightTime += deltaTime;
                Fly();
            }
            else if (turntable && holder != null)
            {
                turntableAngle = Mathf.Repeat(turntableAngle + turntableSpeed * deltaTime, 360f);
                holder.transform.localRotation = Quaternion.Euler(0f, 0f, turntableAngle);
            }

            if (panel != null) panel.Refresh();
        }

        static bool PointerPressed()
        {
            Pointer pointer = Pointer.current;
            return pointer != null && pointer.press.wasPressedThisFrame;
        }

        // ------------------------------------------------------------------ the model

        /// <summary>
        /// Shows the model at <paramref name="index"/> in the list, at the top preset at its closest view, with
        /// its actions at their defaults. The owner's color carries over when both models are painted.
        /// </summary>
        public void ShowModel(int index)
        {
            IReadOnlyList<ShowcaseModel> list = Models;
            Color paint = Paint != null ? Paint.Paint : Palette.Blue;
            Clear();
            if (index < 0 || index >= list.Count) return;

            ShowcaseModel entry = list[index];
            shown = index;
            shownSource = entry.Model;
            if (entry.Model == null)
            {
                Debug.LogWarning("Squadra: the Showcase's model " + entry.Name + " has no model to show.", models);
                return;
            }

            holder = new GameObject(HolderName);
            holder.transform.SetParent(transform, false);
            instance = Instantiate(entry.Model, holder.transform);
            instance.name = entry.Model.name;
            if (!Application.isPlaying)
            {
                holder.hideFlags = Transient;
                foreach (Transform part in instance.GetComponentsInChildren<Transform>(true))
                    part.gameObject.hideFlags = Transient;
            }

            int layer = LayerMask.NameToLayer(ModelLayer);
            if (layer < 0) Debug.LogError("Squadra: the project has no " + ModelLayer + " layer. Run Squadra > Build Showcase Scene.", this);
            else SetLayer(instance.transform, layer);

            length = Length(instance);
            closestHeight = entry.ClosestView * length;
            Paint = instance.GetComponentInChildren<IPaintControl>();
            Engine = instance.GetComponentInChildren<IEngineControl>();
            Bank = instance.GetComponentInChildren<IBankControl>();
            Charge = instance.GetComponentInChildren<IChargeControl>();
            Points = instance.GetComponentInChildren<INamedPoints>();

            // The defaults: Blue, or the color carried over, cruising, level and uncharged.
            if (Paint != null) Paint.Paint = paint;
            if (Engine != null)
            {
                Engine.Engine = EngineState.Cruising;
                Engine.EngineCastsLight = true;
            }

            if (Bank != null) Bank.Bank = 0f;
            if (Charge != null) Charge.Charge = 0f;

            if (orbit != null)
            {
                float reach = length * (flight.Reach + 0.75f);
                orbit.Frame(closestHeight * ClosestZoom, closestHeight * FarthestZoom, reach, (float)SidePanel.ScreenShare);
                orbit.Show(ShowcaseView.Top, closestHeight);
            }
        }

        /// <summary>Shows the model from a preset angle at its closest view.</summary>
        public void ShowView(ShowcaseView view)
        {
            if (orbit != null) orbit.Show(view, closestHeight);
        }

        void Clear()
        {
            flying = false;
            turntableAngle = 0f;
            Paint = null;
            Engine = null;
            Bank = null;
            Charge = null;
            Points = null;
            instance = null;
            shown = -1;
            shownSource = null;
            if (holder == null) return;

            if (Application.isPlaying) Destroy(holder);
            else DestroyImmediate(holder);
            holder = null;
        }

        static void SetLayer(Transform part, int layer)
        {
            part.gameObject.layer = layer;
            foreach (Transform child in part)
                SetLayer(child, layer);
        }

        // Its length along its front, +X, as laid; a model with nothing drawn counts as one unit long.
        static float Length(GameObject model)
        {
            var renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return 1f;

            Bounds bounds = renderers[0].bounds;
            foreach (Renderer part in renderers)
                bounds.Encapsulate(part.bounds);
            return bounds.size.x > 0.0001f ? bounds.size.x : 1f;
        }

        // ------------------------------------------------------------------ flight

        /// <summary>
        /// Starts or ends flight mode, for a model that can fly. Ending it puts the model back in the middle,
        /// level and facing +X, with the engine state and bank it had before.
        /// </summary>
        public void SetFlying(bool value)
        {
            if (value == flying || (value && !CanFly) || holder == null) return;

            flying = value;
            if (value)
            {
                engineBeforeFlight = Engine.Engine;
                bankBeforeFlight = Bank.Bank;
                flightTime = 0f;
                Fly();
                return;
            }

            turntableAngle = 0f;
            holder.transform.localPosition = Vector3.zero;
            holder.transform.localRotation = Quaternion.identity;
            Engine.Engine = engineBeforeFlight;
            Bank.Bank = bankBeforeFlight;
        }

        // Places the model on its loop and shows the engine state and bank its motion gives.
        void Fly()
        {
            flight.Sample(flightTime, out Vector2 position, out float heading, out float speed,
                out float acceleration, out float turnRate);
            holder.transform.localPosition = new Vector3(position.x, position.y, 0f) * length;
            holder.transform.localRotation = Quaternion.Euler(0f, 0f, heading * Mathf.Rad2Deg);
            Engine.Engine = motion.Engine(speed, acceleration);
            Bank.Bank = (float)motion.Bank(turnRate) * Bank.LargestBank;
        }
    }
}
