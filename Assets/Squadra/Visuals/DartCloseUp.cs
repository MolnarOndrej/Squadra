using System.Collections.Generic;
using Squadra.Visuals;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// A Dart's close-up model, as its <see cref="DartLook"/> draws it: shown one or a few at a time, lit by the
    /// scene. It offers the Dart's controls: the owner's paint, the four engine states, the bank and the guns'
    /// charge glow, and names its mount and muzzle points. Training mini-games and per-Dart battles drive the same
    /// controls; the Showcase is their first user.
    ///
    /// The paint, the charge and the glows are set per renderer and material slot, so the shared materials never
    /// change. The engine eases from one state's look to the next, and the body eases toward a new bank, both on
    /// real time in Play Mode (the Showcase's flight runs on it too), or on the owner's clock once it takes it, as a
    /// drill does that pauses and slows: then the plumes flicker and the puffs fire on that clock too. In Edit Mode
    /// they show at once.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DartCloseUp : MonoBehaviour, IPaintControl, IEngineControl, IBankControl, IChargeControl, INamedPoints,
        IClockControl
    {
        static readonly int PaintColorId = Shader.PropertyToID("_PaintColor");
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        static readonly int FlickerId = Shader.PropertyToID("_Flicker");
        static readonly int SeedId = Shader.PropertyToID("_Seed");
        static readonly int EdgeColorId = Shader.PropertyToID("_EdgeColor");
        static readonly int OwnClockId = Shader.PropertyToID("_OwnClock");
        static readonly int ClockId = Shader.PropertyToID("_Clock");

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

        [Tooltip("The main engine's plume.")]
        [SerializeField] Renderer enginePlume;

        [Tooltip("The retro jets' flames, firing forward while the Dart brakes.")]
        [SerializeField] Renderer[] retroFlames = new Renderer[0];

        [Tooltip("The side thrusters' puffs, now and then while the Dart holds still.")]
        [SerializeField] Renderer[] puffs = new Renderer[0];

        [Tooltip("The mount points, named by their objects (DartLook.MountNames).")]
        [SerializeField] Transform[] mountPoints = new Transform[0];

        [Tooltip("The muzzle points, named by their objects (DartLook.MuzzleNames); each fires along its gun's +X.")]
        [SerializeField] Transform[] muzzlePoints = new Transform[0];

        // Each renderer's material slots that take the paint, the charge glow or a nozzle's glow.
        readonly List<Renderer> slotRenderers = new List<Renderer>();
        readonly List<int> slotIndices = new List<int>();
        readonly List<SlotKind> slotKinds = new List<SlotKind>();

        MaterialPropertyBlock block;
        bool ready;
        Vector4 engineGlowAtFull;
        Plume mainPlume;
        Plume[] flamePlumes;
        Plume[] puffPlumes;
        float[] puffPeriods;
        float[] puffOffsets;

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
                ApplySlots();
                DrawEngine(Now());
            }
        }

        public EngineState Engine
        {
            get => engineState;
            set
            {
                engineState = value;
                if (!Ready()) return;
                if (!Application.isPlaying || look.EngineEaseSeconds <= 0f) EaseEngine(1f);
                DrawEngine(Now());
            }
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
            ApplySlots();
            Roll(bank);
        }

        public void TakeClock()
        {
            clockTaken = true;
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

            EaseEngine(1f - Mathf.Exp(-3f * deltaTime / Mathf.Max(look.EngineEaseSeconds, 0.0001f)));
            DrawEngine(Now());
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
            mainPlume = MakePlume(enginePlume, 0.37f);
            flamePlumes = MakePlumes(retroFlames, 1.9f);
            puffPlumes = MakePlumes(puffs, 3.3f);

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
                Material[] materials = target.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material material = materials[i];
                    if (material == null) continue;
                    if (material == look.Hull) AddSlot(target, i, SlotKind.Paint);
                    else if (material == look.ChargeGlow) AddSlot(target, i, SlotKind.Charge);
                    else if (material == look.EngineGlow && target == engine) AddSlot(target, i, SlotKind.EngineGlow);
                    else if (material == look.EngineGlow && System.Array.IndexOf(retroJets, target) >= 0) AddSlot(target, i, SlotKind.RetroGlow);
                }
            }
        }

        void AddSlot(Renderer target, int index, SlotKind kind)
        {
            slotRenderers.Add(target);
            slotIndices.Add(index);
            slotKinds.Add(kind);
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
                if (kind == SlotKind.Paint) block.SetColor(PaintColorId, hullPaint);
                else block.SetVector(EmissionColorId, glow);
                target.SetPropertyBlock(block, slotIndices[i]);
            }
        }

        // The plumes, puffs and nozzle glows as the engine shows now.
        void DrawEngine(float time)
        {
            float pulseShare = 1f - pulse * 0.5f * (1f + Mathf.Sin(2f * Mathf.PI * look.PulseRate * time));
            Vector4 edge = paintColor.linear;
            DrawPlume(mainPlume, plumeLength, plumeWidth, plumeBrightness * pulseShare, plumeFlicker, edge);
            for (int i = 0; i < flamePlumes.Length; i++)
                DrawPlume(flamePlumes[i], retroLength, 1f, retroBrightness, 0.6f, edge);
            for (int i = 0; i < puffPlumes.Length; i++)
            {
                float puff = puffStrength * PuffEnvelope(i, time);
                DrawPlume(puffPlumes[i], look.PuffLength * (0.4f + 0.6f * puff) * (puff > 0f ? 1f : 0f), 1f,
                    look.PuffBrightness * puff, 0.3f, edge);
            }

            Vector4 engineGlow = engineGlowAtFull * (nozzleGlow * pulseShare);
            Vector4 retroGlow = engineGlowAtFull * Mathf.Min(retroBrightness, 1f);
            for (int i = 0; i < slotRenderers.Count; i++)
            {
                SlotKind kind = slotKinds[i];
                if (kind != SlotKind.EngineGlow && kind != SlotKind.RetroGlow) continue;

                Renderer target = slotRenderers[i];
                target.GetPropertyBlock(block, slotIndices[i]);
                block.SetVector(EmissionColorId, kind == SlotKind.EngineGlow ? engineGlow : retroGlow);
                target.SetPropertyBlock(block, slotIndices[i]);
            }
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
