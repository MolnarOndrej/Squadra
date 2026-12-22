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
    /// <see cref="IFlightControl"/> and <see cref="IChargeControl"/>). Flight mode follows a fixed trip.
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

        GameObject holder;
        GameObject instance;
        GameObject shownSource;
        int shown = -1;
        float length = 1f;
        float closestHeight = 2f;
        bool turntable;
        float turntableAngle;
        bool flying;
        double flightTime;
        double previousFlightTime;
        IClockControl modelClock;
        IThrusterControl thrusters;
        ThrusterMotion motion;
        float heat;
        float puffTime;
        DartThrust puff;
        float power;

        public bool Burning { get; private set; }

        /// <summary>The models the Showcase can show, in order.</summary>
        public IReadOnlyList<ShowcaseModel> Models => models != null ? models.Models : System.Array.Empty<ShowcaseModel>();

        /// <summary>The index of the model shown, or -1.</summary>
        public int Shown => shown;

        /// <summary>The camera the model is seen through.</summary>
        public Camera Camera => orbit != null ? orbit.Camera : null;

        /// <summary>The shown model's paint, or null when it has none; likewise for its other controls.</summary>
        public IPaintControl Paint { get; private set; }

        public IFlightControl Drive { get; private set; }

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

        public bool CanFly => Drive != null;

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

            if (!flying && Drive != null)
            {
                puffTime = Mathf.Max(0, puffTime - deltaTime);
                power = Mathf.MoveTowards(power, Burning ? 1f : 0f, deltaTime / 0.09f);
                heat = Burning ? 1f : Mathf.Max(0, heat - deltaTime / Drive.HeatSeconds);
                float strength = Mathf.Clamp01(puffTime / 0.08f);
                Drive.ShowThrust(new DartThrust(puff.Lift * strength, puff.Roll * strength,
                    puff.Pitch * strength, power), heat);
            }

            modelClock?.Advance(deltaTime);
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
            length = Length(instance);
            closestHeight = entry.ClosestView * length;
            Paint = instance.GetComponentInChildren<IPaintControl>();
            Drive = instance.GetComponentInChildren<IFlightControl>();
            Charge = instance.GetComponentInChildren<IChargeControl>();
            Points = instance.GetComponentInChildren<INamedPoints>();

            if (Drive != null)
            {
                modelClock = instance.GetComponentInChildren<IClockControl>();
                thrusters = instance.GetComponentInChildren<IThrusterControl>();
                modelClock?.TakeClock();
                Drive.ShowThrust(default, 0);
            }
            if (!Application.isPlaying)
            {
                holder.hideFlags = Transient;
                foreach (Transform part in instance.GetComponentsInChildren<Transform>(true))
                    part.gameObject.hideFlags = Transient;
            }

            int layer = LayerMask.NameToLayer(ModelLayer);
            if (layer < 0) Debug.LogError("Squadra: the project has no " + ModelLayer + " layer. Run Squadra > Build Showcase Scene.", this);
            else SetLayer(instance.transform, layer);

            if (Paint != null) Paint.Paint = paint;
            var engine = instance.GetComponentInChildren<IEngineControl>();
            if (engine != null) engine.EngineCastsLight = true;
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
            Drive = null;
            modelClock = null;
            thrusters = null;
            motion = null;
            Burning = false;
            heat = power = puffTime = 0;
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

        public void SetBurning(bool value)
        {
            if (!flying && CanFly) Burning = value;
        }

        public void Fire(DartThrust thrust)
        {
            if (flying || !CanFly) return;
            puff = thrust;
            puffTime = 0.32f;
        }

        public void SetFlying(bool value)
        {
            if (value == flying || (value && !CanFly) || holder == null) return;

            flying = value;
            puffTime = 0;
            if (value)
            {
                flight.Plan(Drive);
                motion = new ThrusterMotion();
                flightTime = previousFlightTime = 0;
                Fly();
                return;
            }

            turntableAngle = 0f;
            holder.transform.localPosition = Vector3.zero;
            holder.transform.localRotation = Quaternion.identity;
            Drive.ShowThrust(new DartThrust(0, 0, 0, power), heat);
        }

        void Fly()
        {
            FlightSample sample = flight.Sample(flightTime, out float nozzleHeat, out var pose);
            FlightState state = sample.State;
            var q = state.Rotation;
            var rotation = new Quaternion(q.X, q.Y, q.Z, q.W);
            Vector3 offset = rotation * new Vector3(0, -(float)pose.Slide, -(float)pose.Lift);
            Quaternion roll = Quaternion.AngleAxis((float)pose.Roll, Vector3.right);
            holder.transform.localPosition = (new Vector3(state.Position.X, state.Position.Y, 0) + offset) * length;
            holder.transform.localRotation = rotation * roll;

            // Only report the drill's motion. The trip already provides its own impulses.
            motion.Fly(thrusters, transform, offset * length, rotation * roll * Quaternion.Inverse(rotation),
                (float)(flightTime - previousFlightTime));
            previousFlightTime = flightTime;
            Drive.ShowThrust(sample.Thrust, nozzleHeat);
        }
    }
}
