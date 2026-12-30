using System.Collections.Generic;
using Squadra.Visuals;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// A Dart's close-up model, as its <see cref="DartLook"/> draws it: shown one or a few at a time, lit by the
    /// scene. The Showcase supplies sampled engine heat and thrust. Dodge Practice still controls the
    /// four engine looks and bank independently. Both use the same paint, charge and positioning jets.
    ///
    /// The paint, the charge and the glows are set per renderer and material slot, so the shared materials never
    /// change. The engine eases from one state's look to the next, and the body eases toward a new bank, both on
    /// real time in Play Mode (the Showcase's flight runs on it too), or on the owner's clock once it takes it, as a
    /// drill does that pauses and slows: then the plumes flicker and the puffs fire on that clock too. In Edit Mode
    /// they show at once.
    ///
    /// In Dodge Practice the owner reports the Dart's motion changing: the change becomes a lift
    /// along the Dart's top, a roll and a pitch about its centre of mass, each paid out as a burst on the model's
    /// clock, and the three thrusters share them as the layout of their ports asks. A thruster pushing the Dart
    /// toward its top fires out of its underside: that side's jet streams out, its light ring brightens and its
    /// vanes glow, in the owner's color. Nothing reported, they rest.
    ///
    /// The main engine burns as a volume of gas (<see cref="EngineFlame"/>). Opening it up makes it surge: the flame
    /// leaps and a bright wave runs down it, and its bell heats up at once and cools slowly (<see cref="EngineSurge"/>).
    /// The positioning jets flare from their bores. Only the main engine emits particles in Play Mode
    /// (<see cref="DartExhaust"/>), on the model's clock.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DartCloseUp : MonoBehaviour, IPaintControl, IEngineControl, IBankControl, IChargeControl, INamedPoints,
        IClockControl, IThrusterControl, IFlightControl
    {
        static readonly int PaintColorId = Shader.PropertyToID("_PaintColor");
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        static readonly int EngineHeatId = Shader.PropertyToID("_EngineHeat");
        static readonly int EngineLightId = Shader.PropertyToID("_EngineLight");
        static readonly int EngineClockId = Shader.PropertyToID("_EngineClock");
        static readonly int HullDetailId = Shader.PropertyToID("_HullDetail");
        static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        static readonly int FlickerId = Shader.PropertyToID("_Flicker");
        static readonly int SeedId = Shader.PropertyToID("_Seed");
        static readonly int EdgeColorId = Shader.PropertyToID("_EdgeColor");
        static readonly int OwnClockId = Shader.PropertyToID("_OwnClock");
        static readonly int ClockId = Shader.PropertyToID("_Clock");

        // The engine's mount point, at its nozzle with its +X toward the nose: the exhaust streams out along its -X.
        const string EngineMount = "Mount.Engine";

        // The hull's own part, whose space the hull material draws its panel lines in (DartHull.shader): the other
        // parts share the material, each in a space of its own, so they are drawn without the lines.
        const string HullPart = "Hull";

        // A plume shorter than this, in Dart lengths, is not drawn at all.
        const float ShortestPlume = 0.004f;

        [Tooltip("The look this model belongs to: its materials, engine states, bank and charge glow.")]
        [SerializeField] DartLook look;

        [Tooltip("Rolls with the bank, around its +X: the model under it.")]
        [SerializeField] Transform body;

        [Tooltip("The main engine, whose nozzle glows inside.")]
        [SerializeField] Renderer engine;

        [Tooltip("The retro jets, whose nozzles glow while they fire.")]
        [SerializeField] Renderer[] retroJets = new Renderer[0];

        [Tooltip("The retro jets' flames, firing forward while the Dart brakes.")]
        [SerializeField] Renderer[] retroFlames = new Renderer[0];

        [Tooltip("The side thrusters' puffs, now and then while the Dart holds still.")]
        [SerializeField] Renderer[] puffs = new Renderer[0];

        [Tooltip("The positioning thrusters: the left wing's, the right wing's and the spine's, each standing at its "
            + "port's centre.")]
        [SerializeField] Renderer[] thrusters = new Renderer[0];

        [Tooltip("The positioning thrusters' jets: each thruster's up, then its down, in the thrusters' order.")]
        [SerializeField] Renderer[] thrusterJets = new Renderer[0];

        [Tooltip("The Dart's centre of mass, which the positioning thrusters push about.")]
        [SerializeField] Transform centreOfMass;

        [Tooltip("The mount points, named by their objects (DartLook.MountNames).")]
        [SerializeField] Transform[] mountPoints = new Transform[0];

        [Tooltip("The muzzle points, named by their objects (DartLook.MuzzleNames); each fires along its gun's +X.")]
        [SerializeField] Transform[] muzzlePoints = new Transform[0];

        // Each renderer's material slots that take the paint, the charge glow or a nozzle's glow.
        readonly List<Renderer> slotRenderers = new List<Renderer>();
        readonly List<int> slotIndices = new List<int>();
        readonly List<SlotKind> slotKinds = new List<SlotKind>();
        readonly List<int> slotThrusters = new List<int>();
        Renderer hullPart;

        // How hard each positioning thruster fires now, from -1 to 1: positive pushes the Dart toward its top.
        readonly double[] thrusts = new double[ThrusterLayout.Count];

        MaterialPropertyBlock block;
        bool ready;
        Vector4 engineGlowAtFull;
        EngineFlame flame;
        EngineLight engineLight;
        bool engineCastsLight;
        EngineSurge surge;
        float ignition;
        Plume[] flamePlumes;
        Plume[] puffPlumes;
        float[] puffPeriods;
        float[] puffOffsets;
        Plume[] jetPlumes;
        ThrusterLayout thrusterLayout;
        ThrustBurst liftBurst;
        ThrustBurst rollBurst;
        ThrustBurst pitchBurst;
        Vector4 ringRestTop;
        Vector4 ringRestUnder;
        DartExhaust exhaust;

        // The change of motion reported and not yet fired, as the world sees it.
        Vector3 reportedSpeed;
        Vector3 reportedTurn;

        Color paintColor = Palette.Blue;
        EngineState engineState = EngineState.Cruising;
        float bank;
        float shownBank;
        float charge;
        bool clockTaken;
        float clock;

        // The engine as shown now, easing toward the state's look.
        float plumeLength;
        float plumeWidth;
        float plumeBrightness;
        float plumeFlicker;
        float pulse;
        float nozzleGlow;
        float retroLength;
        float retroBrightness;
        float puffStrength;

        enum SlotKind
        {
            Paint,
            Charge,
            EngineGlow,
            RetroGlow,
            ThrusterRingTop,
            ThrusterRingUnder,
            ThrusterVanesTop,
            ThrusterVanesUnder,
        }

        // A plume's renderer, the axis its mesh runs along from its root, and its scale as imported (the prefab keeps
        // it no longer than its root, so its length is taken from its width).
        struct Plume
        {
            public Renderer Renderer;
            public int Axis;
            public Vector3 Scale;
            public float Seed;
        }

        /// <summary>The look this model belongs to.</summary>
        public DartLook Look => look;

        public Color Paint
        {
            get => paintColor;
            set
            {
                paintColor = value;
                if (!Ready()) return;
                exhaust?.Paint(value);
                ApplySlots();
                DrawEngine(Now());
                DrawThrusters();
            }
        }

        public EngineState Engine
        {
            get => engineState;
            set
            {
                engineState = value;
                if (!Ready()) return;
                OpenEngine(StateThrust(value));
                if (!Application.isPlaying || look.EngineEaseSeconds <= 0f) EaseEngine(1f);
                if (!Application.isPlaying) SettleEngine();
                DrawEngine(Now());
            }
        }

        public bool EngineCastsLight
        {
            get => engineCastsLight;
            set
            {
                engineCastsLight = value;
                if (!Ready()) return;
                Transform nozzle = MountPoint(EngineMount);
                if (value && engineLight == null && nozzle != null) engineLight = new EngineLight(body, nozzle, look);
                DrawEngine(Now());
            }
        }

        // Flight takes over the engine only when requested. Dodge Practice still flies
        // its own choreography with the original four looks and animated bank.
        bool flightControl;
        public FlightSettings Settings => look.Flight;
        public float HeatSeconds => look.HeatSeconds;
        public DartThrust Thrust { get; private set; }

        public void ShowThrust(DartThrust thrust, float heat)
        {
            if (!Ready()) return;
            if (!flightControl)
            {
                flightControl = true;
                foreach (Renderer jet in retroJets) jet.enabled = false;
                var mounts = new List<Transform>();
                foreach (Transform point in mountPoints)
                    if (point != null && !point.name.StartsWith("Mount.RetroJet.")) mounts.Add(point);
                mountPoints = mounts.ToArray();
            }
            Thrust = thrust;
            thrusterLayout?.Split(thrust.Lift, thrust.Roll, thrust.Pitch, thrusts);
            DartEngineLook burn = look.Engine(EngineState.Pushing);
            // Even a light burn is bright. Keep some headroom for a hard push.
            float strength = Mathf.Min(1f, 4f * Mathf.Sqrt((float)thrust.Main));
            OpenEngine(strength);
            plumeLength = look.BurnReach * strength;
            plumeWidth = burn.PlumeWidth * Mathf.Sqrt(strength);
            plumeBrightness = burn.PlumeBrightness * strength;
            plumeFlicker = burn.PlumeFlicker;
            nozzleGlow = burn.NozzleGlow * heat;
            pulse = retroBrightness = retroLength = puffStrength = 0f;
            DrawEngine(Now());
            DrawThrusters();
        }

        public float LargestBank => look != null ? look.LargestBank : 0f;

        public float Bank
        {
            get => bank;
            set
            {
                bank = Mathf.Clamp(value, -LargestBank, LargestBank);
                if (!Application.isPlaying || look == null || look.BankEaseSeconds <= 0f) Roll(bank);
            }
        }

        public float Charge
        {
            get => charge;
            set
            {
                charge = Mathf.Clamp01(value);
                if (Ready()) ApplySlots();
            }
        }

        public void ChangeMotion(Vector3 speedChange, Vector3 turnChange)
        {
            reportedSpeed += speedChange;
            reportedTurn += turnChange;
        }

        public int PointCount => mountPoints.Length + muzzlePoints.Length;

        public string PointName(int index)
        {
            Transform point = Point(index);
            return point != null ? point.name : string.Empty;
        }

        public Vector3 PointPosition(int index)
        {
            Transform point = Point(index);
            return point != null ? point.position : transform.position;
        }

        public bool TryPointDirection(int index, out Vector3 direction)
        {
            direction = Vector3.zero;
            if (index < mountPoints.Length) return false;

            Transform point = Point(index);
            if (point == null) return false;
            direction = MuzzleDirection(point);
            return true;
        }

        /// <summary>
        /// Where the gun at <paramref name="index"/> fires from and which way, in the model's own space as it lies
        /// level, whatever its bank; false when it has no such muzzle point.
        /// </summary>
        public bool TryGetLevelMuzzle(int index, out Vector3 position, out Vector3 direction)
        {
            position = Vector3.zero;
            direction = Vector3.right;
            if (index < 0 || index >= muzzlePoints.Length || muzzlePoints[index] == null || body == null) return false;

            // The body is the model level: the root's own space, shifted by where the body sits in it.
            Transform muzzle = muzzlePoints[index];
            position = body.localPosition + body.InverseTransformPoint(muzzle.position);
            direction = body.InverseTransformDirection(MuzzleDirection(muzzle));
            return true;
        }

        // A muzzle point's arrow points along its own axis as Blender drew it; the gun fires along its +X.
        static Vector3 MuzzleDirection(Transform muzzle)
        {
            Transform gun = muzzle.parent != null ? muzzle.parent : muzzle;
            return gun.TransformDirection(Vector3.right).normalized;
        }

        Transform MountPoint(string name)
        {
            foreach (Transform point in mountPoints)
                if (point != null && point.name == name) return point;
            return null;
        }

        Transform Point(int index)
        {
            if (index < 0) return null;
            if (index < mountPoints.Length) return mountPoints[index];
            index -= mountPoints.Length;
            return index < muzzlePoints.Length ? muzzlePoints[index] : null;
        }

        // The plumes stay as the prefab keeps them, unlit and no longer than their roots, until the engine is first
        // drawn: a scene that measures the model as it comes in measures the Dart, not its plumes.
        void Awake()
        {
            if (!Ready()) return;
            EaseEngine(1f);
            SettleEngine();
            ApplySlots();
            DrawThrusters();
            Roll(bank);
        }

        void OnDestroy()
        {
            exhaust?.Destroy();
            flame?.Destroy();
            engineLight?.Destroy();
        }

        /// <summary>
        /// Puts the model at <paramref name="position"/>, turned to <paramref name="rotation"/>, without flying it
        /// there, as an owner that flies one model on one flight after another does: its exhaust starts afresh there,
        /// leaving nothing behind and flinging nothing across the jump.
        /// </summary>
        public void Place(Vector3 position, Quaternion rotation)
        {
            transform.SetPositionAndRotation(position, rotation);
            exhaust?.Clear();
            flame?.Straighten();
        }

        public void TakeClock()
        {
            clockTaken = true;
        }

        public bool ClockTaken => clockTaken;

        public void ReturnClock()
        {
            clockTaken = false;
        }

        public void Advance(float deltaTime)
        {
            if (!ready || !clockTaken) return;

            clock += deltaTime;
            Step(deltaTime);
        }

        void Update()
        {
            // On real time, as the Showcase's flight and camera are, whatever game speed the settings hold.
            if (ready && !clockTaken) Step(Time.unscaledDeltaTime);
        }

        void Step(float deltaTime)
        {
            if (!Mathf.Approximately(shownBank, bank))
            {
                float bankStep = 1f - Mathf.Exp(-3f * deltaTime / Mathf.Max(look.BankEaseSeconds, 0.0001f));
                Roll(Mathf.Abs(bank - shownBank) < 0.01f ? bank : Mathf.Lerp(shownBank, bank, bankStep));
            }

            if (!flightControl)
                EaseEngine(1f - Mathf.Exp(-3f * deltaTime / Mathf.Max(look.EngineEaseSeconds, 0.0001f)));
            surge.Advance(deltaTime, flightControl ? nozzleGlow : look.Engine(engineState).NozzleGlow);
            if (!flightControl) FireThrusters(deltaTime);
            DrawThrusters();
            if (exhaust != null)
            {
                exhaust.Step(deltaTime, plumeLength / Mathf.Max(look.Engine(EngineState.Pushing).PlumeLength, 0.01f), ignition);
                if (deltaTime > 0f) ignition = 0f;
                flame?.Lean(exhaust.Motion, look.GasSpeed, look.LeanSeconds, deltaTime);
            }

            DrawEngine(Now());
        }

        // How hard the engine burns in a state, as a share of its thrust while it pushes.
        float StateThrust(EngineState state)
        {
            return look.Engine(state).PlumeBrightness / Mathf.Max(look.Engine(EngineState.Pushing).PlumeBrightness, 0.01f);
        }

        void OpenEngine(float strength)
        {
            double before = surge.Kick;
            if (surge.Open(strength)) ignition = Mathf.Max(ignition, (float)(surge.Kick - before));
        }

        void SettleEngine()
        {
            surge.Settle(look.Engine(engineState).NozzleGlow);
            ignition = 0f;
        }

        float Now()
        {
            if (clockTaken) return clock;
            return Application.isPlaying ? Time.unscaledTime : 0f;
        }

        // A bank to the right lowers the right wing, which lies along -Y, away from the camera above (+Z).
        void Roll(float degrees)
        {
            shownBank = degrees;
            if (body != null) body.localRotation = Quaternion.AngleAxis(-degrees, Vector3.right);
        }

        // ------------------------------------------------------------------ setup

        bool Ready()
        {
            if (ready) return true;
            if (look == null || body == null)
            {
                Debug.LogError("Squadra: the Dart's close-up model has no look or body. Run Squadra > Build Showcase Scene.", this);
                return false;
            }

            block = new MaterialPropertyBlock();
            Material engineGlow = look.EngineGlow;
            engineGlowAtFull = engineGlow != null ? engineGlow.GetVector(EmissionColorId) : Vector4.zero;
            CollectSlots();
            surge = new EngineSurge(look.KickSeconds, look.BellHeatSeconds, look.BellCoolSeconds);
            surge.Open(StateThrust(engineState));
            Transform nozzle = MountPoint(EngineMount);
            if (look.EngineFlame != null && nozzle != null)
                flame = new EngineFlame(body, nozzle, look.EngineFlame, 0.37f);
            else
                Debug.LogError("Squadra: the Dart's look has no engine flame material, or its model no engine mount. Run "
                    + "Squadra > Build Showcase Scene.", this);
            flamePlumes = MakePlumes(retroFlames, 1.9f);
            puffPlumes = MakePlumes(puffs, 3.3f);
            MakeJets();
            thrusterLayout = MakeLayout();
            ringRestTop = Emission(look.ThrusterGlowTop);
            ringRestUnder = Emission(look.ThrusterGlowUnder);

            // The exhaust's particles only while playing: nothing steps them in Edit Mode.
            if (Application.isPlaying)
            {
                if (look.Exhaust != null)
                {
                    exhaust = new DartExhaust(transform, look, nozzle, paintColor);
                }
                else
                {
                    Debug.LogError("Squadra: the Dart's look has no exhaust material. Run Squadra > Build Showcase Scene.", this);
                }
            }

            // Each puff on a beat of its own, so they never fire together.
            puffPeriods = new float[puffs.Length];
            puffOffsets = new float[puffs.Length];
            for (int i = 0; i < puffs.Length; i++)
            {
                puffPeriods[i] = look.PuffInterval * (0.75f + 0.5f * Hash(i * 12.9898f));
                puffOffsets[i] = puffPeriods[i] * Hash(i * 78.233f + 4.1f);
            }

            ready = true;
            return true;
        }

        void CollectSlots()
        {
            var renderers = new List<Renderer>();
            body.GetComponentsInChildren(true, renderers);
            foreach (Renderer target in renderers)
            {
                if (target.name == HullPart) hullPart = target;
                Material[] materials = target.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material material = materials[i];
                    if (material == null) continue;
                    if (material == look.Hull) AddSlot(target, i, SlotKind.Paint);
                    else if (material == look.ChargeGlow) AddSlot(target, i, SlotKind.Charge);
                    else if (material == look.EngineGlow && target == engine) AddSlot(target, i, SlotKind.EngineGlow);
                    else if (material == look.EngineGlow && System.Array.IndexOf(retroJets, target) >= 0) AddSlot(target, i, SlotKind.RetroGlow);
                    else if (material == look.ThrusterGlowTop) AddSlot(target, i, SlotKind.ThrusterRingTop);
                    else if (material == look.ThrusterGlowUnder) AddSlot(target, i, SlotKind.ThrusterRingUnder);
                    else if (material == look.ThrusterVanesTop) AddSlot(target, i, SlotKind.ThrusterVanesTop);
                    else if (material == look.ThrusterVanesUnder) AddSlot(target, i, SlotKind.ThrusterVanesUnder);
                }
            }
        }

        void AddSlot(Renderer target, int index, SlotKind kind)
        {
            slotRenderers.Add(target);
            slotIndices.Add(index);
            slotKinds.Add(kind);
            slotThrusters.Add(System.Array.IndexOf(thrusters, target));
        }

        static Vector4 Emission(Material material)
        {
            return material != null ? material.GetVector(EmissionColorId) : Vector4.zero;
        }

        // Where the thrusters stand about the centre of mass, in the body's own space: along the nose (+X) and
        // across to the right wing (-Y). Without them, or placed so they can't move the Dart, they never fire.
        internal ThrusterLayout MakeLayout(Vector3[] ports = null)
        {
            if (thrusters.Length != ThrusterLayout.Count || centreOfMass == null)
            {
                Debug.LogWarning("Squadra: the Dart's close-up model has no positioning thrusters or centre of mass, so "
                    + "they won't fire. Run Squadra > Build Showcase Scene.", this);
                return null;
            }

            var along = new double[ThrusterLayout.Count];
            var across = new double[ThrusterLayout.Count];
            for (int i = 0; i < ThrusterLayout.Count; i++)
            {
                if (thrusters[i] == null) return null;
                Vector3 port = body.InverseTransformPoint(thrusters[i].transform.position);
                if (ports != null) ports[i] = port;
                along[i] = port.x;
                across[i] = -port.y;
            }

            Vector3 mass = body.InverseTransformPoint(centreOfMass.position);
            try
            {
                return new ThrusterLayout(along, across, mass.x, -mass.y);
            }
            catch (System.ArgumentException problem)
            {
                Debug.LogError("Squadra: the Dart's positioning thrusters won't fire: " + problem.Message, this);
                return null;
            }
        }

        // Keep the six exported roots and their rotations. Each draws the front of a box around
        // the gas, sized from the port so the wing jets stay narrower than the spine jet.
        void MakeJets()
        {
            jetPlumes = new Plume[thrusterJets.Length];
            if (look.PositioningJet == null)
            {
                Debug.LogError("Squadra: the Dart's look has no positioning jet material. Run Squadra > Build Dodge Practice Scene.", this);
                return;
            }

            Mesh box = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            for (int i = 0; i < jetPlumes.Length; i++)
            {
                Renderer jet = thrusterJets[i];
                if (jet == null) continue;
                // Measure the fixed port, which survives a script reload even after the cone is replaced.
                // All bores span the same fraction of the port. The spine is 0.05055 units across.
                Mesh port = thrusters[i / 2].GetComponent<MeshFilter>().sharedMesh;
                float width = port.bounds.size.x / 0.05055f;
                jetPlumes[i] = new Plume
                {
                    Renderer = jet,
                    Axis = 0,
                    Scale = new Vector3(1f, width, width),
                    Seed = 5.1f + i * 0.71f,
                };
                jet.GetComponent<MeshFilter>().sharedMesh = box;
                jet.sharedMaterial = look.PositioningJet;
                jet.localBounds = new Bounds(Vector3.right * 0.5f, new Vector3(1f, 0.09f, 0.09f));
            }
        }

        static Plume[] MakePlumes(Renderer[] renderers, float seed)
        {
            var plumes = new Plume[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
                plumes[i] = MakePlume(renderers[i], seed + i * 0.71f);
            return plumes;
        }

        // A plume's mesh runs one Dart length from its root along one of its own axes.
        static Plume MakePlume(Renderer renderer, float seed)
        {
            var plume = new Plume { Renderer = renderer, Axis = 0, Scale = Vector3.one, Seed = seed };
            if (renderer == null) return plume;

            plume.Axis = PlumeAxis(renderer);
            plume.Scale = renderer.transform.localScale;
            plume.Scale[plume.Axis] = plume.Scale[(plume.Axis + 1) % 3];
            return plume;
        }

        /// <summary>The axis of its own a plume's mesh runs along from its root: the one its middle is off.</summary>
        public static int PlumeAxis(Renderer plume)
        {
            var filter = plume.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) return 0;

            Vector3 centre = filter.sharedMesh.bounds.center;
            Vector3 off = new Vector3(Mathf.Abs(centre.x), Mathf.Abs(centre.y), Mathf.Abs(centre.z));
            return off.x >= off.y && off.x >= off.z ? 0 : off.y >= off.z ? 1 : 2;
        }

        static float Hash(float value)
        {
            float x = Mathf.Sin(value) * 43758.5453f;
            return x - Mathf.Floor(x);
        }

        // ------------------------------------------------------------------ drawing

        void EaseEngine(float step)
        {
            DartEngineLook target = look.Engine(engineState);
            plumeLength = Mathf.Lerp(plumeLength, target.PlumeLength, step);
            plumeWidth = Mathf.Lerp(plumeWidth, target.PlumeWidth, step);
            plumeBrightness = Mathf.Lerp(plumeBrightness, target.PlumeBrightness, step);
            plumeFlicker = Mathf.Lerp(plumeFlicker, target.PlumeFlicker, step);
            pulse = Mathf.Lerp(pulse, target.Pulse, step);
            nozzleGlow = Mathf.Lerp(nozzleGlow, target.NozzleGlow, step);
            retroLength = Mathf.Lerp(retroLength, target.RetroLength, step);
            retroBrightness = Mathf.Lerp(retroBrightness, target.RetroBrightness, step);
            puffStrength = Mathf.Lerp(puffStrength, target.Puffs, step);
        }

        // The paint and the charge glow: set when they change, never per frame.
        void ApplySlots()
        {
            // The hull takes the look's deeper shade of the owner's color; the plumes' edges keep the color itself.
            Color hullPaint = look.PaintFor(paintColor);
            Vector4 glow = (Vector4)(look.ChargeGlowColor.linear * (look.ChargeGlowBrightness * charge));
            for (int i = 0; i < slotRenderers.Count; i++)
            {
                SlotKind kind = slotKinds[i];
                if (kind != SlotKind.Paint && kind != SlotKind.Charge) continue;

                Renderer target = slotRenderers[i];
                target.GetPropertyBlock(block, slotIndices[i]);
                if (kind == SlotKind.Paint)
                {
                    block.SetColor(PaintColorId, hullPaint);
                    block.SetFloat(HullDetailId, target == hullPart ? 1f : 0f);
                }
                else block.SetVector(EmissionColorId, glow);
                target.SetPropertyBlock(block, slotIndices[i]);
            }
        }

        // The plumes, puffs and nozzle glows as the engine shows now.
        void DrawEngine(float time)
        {
            float pulseShare = 1f - pulse * 0.5f * (1f + Mathf.Sin(2f * Mathf.PI * look.PulseRate * time));
            Vector4 edge = paintColor.linear;
            var kick = (float)surge.Kick;
            // How hard it burns, as a share of its thrust while it pushes.
            float power = plumeBrightness / Mathf.Max(look.Engine(EngineState.Pushing).PlumeBrightness, 0.01f);
            float flare = pulseShare * (1f + look.KickBrightness * kick);
            engineLight?.Draw(paintColor, engineCastsLight ? look.EngineLight * power * flare : 0f, look.EngineLightFlicker, time);
            flame?.Draw(plumeLength * (1f + look.KickStretch * kick), plumeWidth * (1f + 0.15f * kick),
                plumeBrightness * flare, power, plumeFlicker, edge,
                kick > 0.01f ? (float)surge.SinceKick * look.WaveSpeed : -1f, kick, clockTaken, clock);
            for (int i = 0; i < flamePlumes.Length; i++)
                DrawPlume(flamePlumes[i], retroLength, 1f, retroBrightness, 0.6f, edge);
            for (int i = 0; i < puffPlumes.Length; i++)
            {
                float puff = puffStrength * PuffEnvelope(i, time);
                DrawPlume(puffPlumes[i], look.PuffLength * (0.4f + 0.6f * puff) * (puff > 0f ? 1f : 0f), 1f,
                    look.PuffBrightness * puff, 0.3f, edge);
            }

            // Planned flight already supplies the bell's warming and cooling at this instant.
            float heat = flightControl ? nozzleGlow : (float)surge.Heat * pulseShare * (1f + 0.5f * kick);
            // The flame's light on the bell is the owner's color, paled; it goes with the flame, as the heat does not.
            Vector4 bellLight = Vector4.Lerp(edge, Vector4.one, 0.15f) * Mathf.Clamp01(plumeBrightness * (1f + kick));
            Vector4 engineGlow = engineGlowAtFull * (nozzleGlow * pulseShare * look.ThroatGlow);
            Vector4 retroGlow = engineGlowAtFull * Mathf.Min(retroBrightness, 1f);
            for (int i = 0; i < slotRenderers.Count; i++)
            {
                SlotKind kind = slotKinds[i];
                Renderer target = slotRenderers[i];
                // The engine's own hull slot takes the bell's heat: it glows from inside, and on after the flame.
                bool bell = kind == SlotKind.Paint && target == engine;
                if (kind != SlotKind.EngineGlow && kind != SlotKind.RetroGlow && !bell) continue;

                target.GetPropertyBlock(block, slotIndices[i]);
                if (bell)
                {
                    block.SetFloat(EngineHeatId, heat);
                    block.SetVector(EngineLightId, bellLight);
                    block.SetFloat(EngineClockId, time);
                }
                else block.SetVector(EmissionColorId, kind == SlotKind.EngineGlow ? engineGlow : retroGlow);
                target.SetPropertyBlock(block, slotIndices[i]);
            }
        }

        // The motion reported since the last step, in the body's own frame (its top is -Z, its nose +X, its right wing
        // -Y, one unit a Dart length), becomes a lift, a roll and a pitch, each paid out as a burst, and the thrusters
        // share them.
        void FireThrusters(float deltaTime)
        {
            if (thrusterLayout == null) return;

            float burst = look.ThrusterBurstSeconds;
            if (liftBurst == null || liftBurst.Length != burst)
            {
                // Made again only when the look's burst length is changed in the Inspector.
                liftBurst = new ThrustBurst(burst);
                rollBurst = new ThrustBurst(burst);
                pitchBurst = new ThrustBurst(burst);
            }

            Vector3 speed = body.InverseTransformVector(reportedSpeed);
            Vector3 turn = body.InverseTransformDirection(reportedTurn);
            reportedSpeed = Vector3.zero;
            reportedTurn = Vector3.zero;

            // A turn about +X raises the right wing, one about +Y raises the nose (Quaternion.AngleAxis).
            liftBurst.Advance(deltaTime, -speed.z);
            rollBurst.Advance(deltaTime, turn.x);
            pitchBurst.Advance(deltaTime, turn.y);
            double lift = liftBurst.Pending / look.ThrusterLiftAtFull;
            double roll = rollBurst.Pending / look.ThrusterRollAtFull;
            double pitch = pitchBurst.Pending / look.ThrusterPitchAtFull;
            thrusterLayout.Split(lift, roll, pitch, thrusts);
        }

        // The jets, light rings and vanes as the thrusters fire now: each side shows only as it fires.
        void DrawThrusters()
        {
            Vector4 owner = paintColor.linear;
            for (int i = 0; i < jetPlumes.Length; i++)
            {
                float firing = Firing(i / 2, i % 2 == 0);
                float reach = flightControl ? look.ManeuverReach : look.JetReach;
                float brightness = flightControl ? look.ManeuverBrightness : look.JetBrightness;
                DrawPlume(jetPlumes[i], reach * Mathf.Sqrt(firing), 1f, brightness * firing, 0f, owner);
            }

            for (int i = 0; i < slotRenderers.Count; i++)
            {
                SlotKind kind = slotKinds[i];
                Vector4 glow;
                switch (kind)
                {
                    case SlotKind.ThrusterRingTop:
                        glow = Vector4.Lerp(ringRestTop * look.RingGlowAtRest, owner * look.RingGlowAtFull,
                            Firing(slotThrusters[i], true));
                        break;
                    case SlotKind.ThrusterRingUnder:
                        glow = Vector4.Lerp(ringRestUnder * look.RingGlowAtRest, owner * look.RingGlowAtFull,
                            Firing(slotThrusters[i], false));
                        break;
                    case SlotKind.ThrusterVanesTop:
                    case SlotKind.ThrusterVanesUnder:
                        glow = owner * Mathf.Lerp(look.VaneGlowAtRest, look.VaneGlowAtFull,
                            Firing(slotThrusters[i], kind == SlotKind.ThrusterVanesTop));
                        break;
                    default:
                        continue;
                }

                Renderer target = slotRenderers[i];
                target.GetPropertyBlock(block, slotIndices[i]);
                block.SetVector(EmissionColorId, glow);
                target.SetPropertyBlock(block, slotIndices[i]);
            }
        }

        // A push toward the top streams out underneath.
        float Firing(int thruster, bool top)
        {
            if (thruster < 0 || thruster >= thrusts.Length) return 0f;
            float thrust = (float)thrusts[thruster];
            return top ? Mathf.Max(0f, -thrust) : Mathf.Max(0f, thrust);
        }

        // From 0 to 1 and back over one puff, on the puff's own beat; 0 between puffs.
        float PuffEnvelope(int index, float time)
        {
            if (!Application.isPlaying) return 0f;
            float phase = Mathf.Repeat(time + puffOffsets[index], puffPeriods[index]);
            return phase < look.PuffSeconds ? Mathf.Sin(Mathf.PI * phase / look.PuffSeconds) : 0f;
        }

        void DrawPlume(Plume plume, float length, float width, float brightness, float flicker, Vector4 edge)
        {
            Renderer target = plume.Renderer;
            if (target == null) return;

            bool shown = length > ShortestPlume && brightness > 0.001f;
            if (target.enabled != shown) target.enabled = shown;
            if (!shown) return;

            Vector3 scale = plume.Scale * width;
            scale[plume.Axis] = plume.Scale[plume.Axis] * length;
            target.transform.localScale = scale;

            target.GetPropertyBlock(block);
            block.SetFloat(IntensityId, brightness);
            block.SetFloat(FlickerId, flicker);
            block.SetFloat(SeedId, plume.Seed);
            block.SetVector(EdgeColorId, edge);
            // The flicker runs on the shader's own time unless the owner has taken the clock.
            block.SetFloat(OwnClockId, clockTaken ? 1f : 0f);
            block.SetFloat(ClockId, clock);
            target.SetPropertyBlock(block);
        }
    }
}
