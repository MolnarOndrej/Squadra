using System.Collections.Generic;
using Squadra.Visuals;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The stage 1 draft of the Dart (<c>Models/DartStandIn</c>, exported by <c>Art/Darts/build_drafts.py</c>),
    /// standing in for the Dart's close-up model in the Showcase until stage 2's Dart look replaces it. It
    /// offers the Dart's controls with what the draft has: the owner's paint, the bank, the guns' charge glow
    /// on their copper bands, and the mount and muzzle points. It takes an engine state and keeps it, but the
    /// draft has no plume or retro jets firing to show it. Missions and the Sandbox never use it.
    ///
    /// The paint and the charge are set per renderer, so the shared materials never change. The bank rolls
    /// the body around its length, nose along +X; in Play Mode it eases toward a new bank over a moment, as
    /// the Dart look will, so that a bank following the Dart's turns does not jump.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DartStandIn : MonoBehaviour, IPaintControl, IEngineControl, IBankControl, IChargeControl, INamedPoints
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [Tooltip("Rolls with the bank, around its +X: the draft under it.")]
        [SerializeField] Transform body;

        [Tooltip("The material the owner's color is painted on.")]
        [SerializeField] Material paint;

        [Tooltip("The material of the guns' charge glow areas, their copper bands.")]
        [SerializeField] Material chargeGlow;

        [Tooltip("The color the charge glows in. A placeholder until shots have a look of their own.")]
        [SerializeField] Color chargeColor = new Color(1f, 0.235f, 0.627f);

        [Tooltip("How bright the charge glows when full.")]
        [Min(0f)]
        [SerializeField] float fullChargeIntensity = 6f;

        [Tooltip("The largest bank to either side, in degrees.")]
        [Range(0f, 90f)]
        [SerializeField] float largestBank = 60f;

        [Tooltip("In Play Mode, about how long the body takes to reach a new bank, in seconds.")]
        [Min(0f)]
        [SerializeField] float bankEaseSeconds = 0.2f;

        [Tooltip("The mount points, named by their objects.")]
        [SerializeField] Transform[] mountPoints = new Transform[0];

        [Tooltip("The muzzle points, named by their objects; each fires along its gun's +X.")]
        [SerializeField] Transform[] muzzlePoints = new Transform[0];

        readonly List<Renderer> renderers = new List<Renderer>();
        MaterialPropertyBlock block;
        Color paintColor = Palette.Blue;
        EngineState engine = EngineState.Cruising;
        float bank;
        float shownBank;
        float charge;

        public Color Paint
        {
            get => paintColor;
            set
            {
                paintColor = value;
                ApplyBlocks();
            }
        }

        public EngineState Engine
        {
            get => engine;
            set => engine = value;
        }

        public float LargestBank => largestBank;

        public float Bank
        {
            get => bank;
            set
            {
                bank = Mathf.Clamp(value, -largestBank, largestBank);
                if (!Application.isPlaying || bankEaseSeconds <= 0f) Roll(bank);
            }
        }

        public float Charge
        {
            get => charge;
            set
            {
                charge = Mathf.Clamp01(value);
                ApplyBlocks();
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
            Transform gun = point.parent != null ? point.parent : point;
            direction = gun.TransformDirection(Vector3.right).normalized;
            return true;
        }

        Transform Point(int index)
        {
            if (index < 0) return null;
            if (index < mountPoints.Length) return mountPoints[index];
            index -= mountPoints.Length;
            return index < muzzlePoints.Length ? muzzlePoints[index] : null;
        }

        void Awake()
        {
            ApplyBlocks();
            Roll(bank);
        }

        void Update()
        {
            if (Mathf.Approximately(shownBank, bank)) return;

            // Eases most of the way in the ease time, on real time: the Showcase's flight runs on it too.
            float step = 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime / Mathf.Max(bankEaseSeconds, 0.0001f));
            Roll(Mathf.Abs(bank - shownBank) < 0.01f ? bank : Mathf.Lerp(shownBank, bank, step));
        }

        // A bank to the right lowers the right wing, which lies along -Y, away from the camera above (+Z).
        void Roll(float degrees)
        {
            shownBank = degrees;
            if (body != null) body.localRotation = Quaternion.AngleAxis(-degrees, Vector3.right);
        }

        // Per renderer and material slot, so the shared materials are never changed.
        void ApplyBlocks()
        {
            if (body == null) return;
            if (renderers.Count == 0) body.GetComponentsInChildren(true, renderers);
            block ??= new MaterialPropertyBlock();

            Color glow = chargeColor * (fullChargeIntensity * charge);
            foreach (Renderer target in renderers)
            {
                Material[] slots = target.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    if (slots[i] == null || (slots[i] != paint && slots[i] != chargeGlow)) continue;

                    target.GetPropertyBlock(block, i);
                    if (slots[i] == paint) block.SetColor(BaseColorId, paintColor);
                    else block.SetColor(EmissionColorId, glow);
                    target.SetPropertyBlock(block, i);
                }
            }
        }
    }
}
