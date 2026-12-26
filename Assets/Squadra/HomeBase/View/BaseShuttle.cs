using Squadra.HomeBase;
using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// A shuttle that keeps coming to the pad it is placed on: it glides in from far away, slows, sinks onto the pad,
    /// stands a while, rises, turns and leaves. Gently all the way, since nothing in orbit has a reason to hurry. It comes
    /// and goes high over the decks, where people and drones work, and lights its engines only once it is clear of them;
    /// then it coasts on dark. Until then short puffs from its tail push it off, as others from its nose brake it, and jets
    /// in its belly and on its back lift it, stop it and catch it. While it comes in, the lamps of its pad run round. Runs
    /// on real time. Its front is Z.
    /// </summary>
    // After HomeBaseScreen, which stands the places up: the pad's mark may be in the model of one.
    [DefaultExecutionOrder(10)]
    public sealed class BaseShuttle : MonoBehaviour
    {
        [Tooltip("What its pad belongs to, such as the dock of a place. Empty: its pad is where it stands in the scene.")]
        [SerializeField] Transform padOf;
        [Tooltip("The pad's mark in there.")]
        [SerializeField] string padMark = "Pad.0";
        [Tooltip("The dock whose free platform it lands on: the part of the name after \"Dock.\". Once a place stands there, it no "
            + "longer comes. Empty for a pad that is a part of a place.")]
        [SerializeField] string freeDock = "";
        [Tooltip("The list that tells whether one does.")]
        [SerializeField] HomePlaces places;

        [Header("Its ways, seen from the pad, in the scene's directions")]
        [SerializeField] Vector3 comesFrom = new Vector3(-40f, 9f, 12f);
        [SerializeField] Vector3 leavesTo = new Vector3(-34f, 14f, 34f);
        [Tooltip("How high over the pad it stops, and starts off from: over all it passes.")]
        [Min(0.1f)]
        [SerializeField] float hoverHeight = 3.2f;

        [Header("Its round, in seconds")]
        [Min(0f)]
        [SerializeField] float away = 34f;
        [Min(1f)]
        [SerializeField] float flight = 17f;
        [Min(1f)]
        [SerializeField] float hover = 6f;
        [Min(0f)]
        [SerializeField] float stand = 16f;
        [Tooltip("How far into its round it is as the base opens.")]
        [Min(0f)]
        [SerializeField] float startsAt;

        [Tooltip("Degrees it leans into a turn, for every degree it turns a second.")]
        [SerializeField] float lean = 1.2f;

        [Header("Its engines and jets")]
        [Tooltip("How far from its pad it lights its engines: clear of every deck.")]
        [Min(0f)]
        [SerializeField] float lightsAt = 8f;
        [ColorUsage(false, true)]
        [SerializeField] Color engineGlow = new Color(1.6f, 3.6f, 7f);
        [Tooltip("The gas of its jets: the Dart's.")]
        [SerializeField] Material jet;
        [Tooltip("Seconds between two puffs of the jets it brakes with.")]
        [Min(0.3f)]
        [SerializeField] float puffsApart = 1.1f;

        static readonly int AccentGlowId = Shader.PropertyToID("_AccentGlow");
        static readonly int EdgeColorId = Shader.PropertyToID("_EdgeColor");
        static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        static readonly int SeedId = Shader.PropertyToID("_Seed");

        // It has its full size after an eighth of its way in.
        const float SpeckUntil = 8f;

        // The lamps of its pad run for this long before it is over the pad, and until it stands.
        const float CallSeconds = 6f;

        // A jet's length and width, the width against that of the Dart's close-up, and how brightly it burns.
        const float JetLength = 0.36f;
        const float JetWidth = 2.6f;
        const float JetBrightness = 5f;

        // Its engines swell over the first of these units of its way, burn for the second, and die down over the third.
        const float Swells = 2f;
        const float Burns = 14f;
        const float DiesDown = 8f;

        // A puff is this long; the jets are at the sides of the nose, and between the engines (Art/HomeBase/traffic.py).
        const float PuffSeconds = 0.2f;
        static readonly Vector3 Nose = new Vector3(0.062f, 0.105f, 0.205f);
        static readonly Vector3 Brakes = new Vector3(0.6f, 0.2f, 0.77f);
        static readonly Vector3 Tail = new Vector3(0.05f, 0.105f, -0.175f);
        static readonly Vector3 PushesOff = new Vector3(0.25f, 0f, -0.97f);

        // Up and down it is pushed for longer, by four jets in its belly and four on its back: at the start of the lift
        // twice from below, before its end once from above, and once more from below right before it touches down.
        const float PushSeconds = 0.4f;
        const float PushAgain = 0.85f;
        const float StopsRising = 1.3f;
        const float StopsSinking = 0.9f;
        static readonly Vector3 Corner = new Vector3(0.07f, 0f, 0.1f);
        const float Belly = 0.045f;
        const float Back = 0.185f;
        const float MiddleAlong = -0.02f;

        ShuttleRound round;
        Renderer[] parts;
        Vector3 pad;
        Quaternion landed;
        double clock;
        MaterialPropertyBlock block;
        MaterialPropertyBlock gas;
        Mesh box;
        float burning = -1f;
        int call = -1;
        bool shown = true;

        /// <summary>True when a place stands where it would land, so that it never comes.</summary>
        public bool StaysAway => places != null && places.Takes(freeDock);

        /// <summary>Its timetable.</summary>
        public ShuttleRound Round => round;

        /// <summary>How far it is into its round, in seconds.</summary>
        public double Seconds => clock;

        void Awake()
        {
            round = new ShuttleRound(away, flight, hover, stand);
            clock = startsAt;
            if (StaysAway) gameObject.SetActive(false);
        }

        void Start()
        {
            parts = GetComponentsInChildren<Renderer>();
            block = new MaterialPropertyBlock();
            box = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            gas = new MaterialPropertyBlock();
            if (jet == null) Debug.LogError("Squadra: the shuttle " + name + " has no material for its jets. Wire the Dart's jet.", this);
            pad = padOf != null ? FindPad() : transform.position;
            // It stands on the pad the way it came in.
            landed = Quaternion.LookRotation(Flat(-comesFrom));
            Fly();
        }

        Vector3 FindPad()
        {
            foreach (Transform mark in padOf.GetComponentsInChildren<Transform>())
                if (mark.name == padMark) return mark.position;

            Debug.LogError("Squadra: the shuttle " + name + " finds no pad \"" + padMark + "\" under " + padOf.name + ".", this);
            return transform.position;
        }

        void Update()
        {
            clock = (clock + Time.unscaledDeltaTime) % round.Length;
            Fly();
        }

        void Fly()
        {
            ShuttleState state = round.At(clock, out float share);
            Show(state != ShuttleState.Away);
            Call(state, share);
            Quaternion off = Quaternion.LookRotation(Flat(leavesTo));
            float eased = Mathf.SmoothStep(0f, 1f, share);
            switch (state)
            {
                case ShuttleState.Coming:
                    // Fast far out, and slower the nearer it is.
                    Along(comesFrom, Mathf.Pow(1f - share, 2.4f), -1f);
                    // Far out nobody would see its jets.
                    if (share > 0.45f) Puff(share * flight, Nose, Brakes);
                    break;
                case ShuttleState.Landing:
                    transform.SetPositionAndRotation(pad + Vector3.up * (hoverHeight * (1f - eased)), landed);
                    Push(false, share * hover - (hover - StopsSinking));
                    break;
                case ShuttleState.Standing:
                    transform.localScale = Vector3.one;
                    transform.SetPositionAndRotation(pad, landed);
                    break;
                case ShuttleState.Lifting:
                    transform.SetPositionAndRotation(pad + Vector3.up * (hoverHeight * eased), Quaternion.Slerp(landed, off, Mathf.SmoothStep(0f, 1f, share * 1.6f - 0.6f)));
                    Push(false, share * hover);
                    Push(false, share * hover - PushAgain);
                    Push(true, share * hover - (hover - StopsRising));
                    break;
                case ShuttleState.Leaving:
                    Along(leavesTo, Mathf.Pow(share, 2.4f), 1f);
                    if (Clear < 0f) Puff(share * flight, Tail, PushesOff);
                    break;
            }

            Burn(state == ShuttleState.Leaving ? Clear : -1f);
        }

        // On its way between the point over the pad (0) and far away (1): level near the pad, then a long climb.
        void Along(Vector3 far, float share, float way)
        {
            Vector3 over = pad + Vector3.up * hoverHeight;
            transform.position = On(over, far, share);
            // Where it comes and goes in sight of the camera it grows out of a speck instead of popping up.
            transform.localScale = Vector3.one * Mathf.Clamp01((1f - share) * SpeckUntil);
            Vector3 heading = Way(far, share) * way;
            Vector3 ahead = Way(far, Mathf.Min(share + 0.02f, 1f)) * way;
            float turn = Vector3.SignedAngle(Flat(heading), Flat(ahead), Vector3.up) * way;
            // The nose stays closer to level than its way does.
            heading.y *= 0.4f;
            transform.rotation = Quaternion.LookRotation(heading) * Quaternion.Euler(0f, 0f, Mathf.Clamp(-turn * lean * 6f, -20f, 20f));
        }

        // How far it is past the point from which it may burn.
        float Clear => Vector3.Distance(transform.position, pad) - lightsAt;

        void Burn(float clear)
        {
            float burns = Mathf.SmoothStep(0f, 1f, clear / Swells) * (1f - Mathf.SmoothStep(0f, 1f, (clear - Burns) / DiesDown));
            if (Mathf.Approximately(burns, burning)) return;

            burning = burns;
            block.SetColor(AccentGlowId, engineGlow * (0.02f + burns));
            for (int i = 0; i < parts.Length; i++) parts[i].SetPropertyBlock(block);
        }

        void Call(ShuttleState state, float share)
        {
            float calls = state == ShuttleState.Coming ? Mathf.SmoothStep(0f, 1f, 1f - ((1f - share) * flight - CallSeconds + 1f))
                : state == ShuttleState.Landing ? 1f - Mathf.SmoothStep(0f, 1f, share * 4f - 3f) : 0f;
            if (calls > 0f || call >= 0) call = PadCalls.Show(call, pad, calls);
        }

        // From jets on either side; the port and the way of the gas are those of the right one.
        void Puff(float seconds, Vector3 port, Vector3 way)
        {
            float gone = Mathf.Repeat(seconds, puffsApart) / PuffSeconds;
            if (gone >= 1f) return;

            // Every other one of three is from one side only, as if it corrected its way.
            int number = (int)(seconds / puffsApart);
            float burns = 0.7f * Mathf.Sin(gone * Mathf.PI);
            for (int side = -1; side <= 1; side += 2)
            {
                if (number % 3 == 1 && side > 0) continue;

                Fire(new Vector3(port.x * side, port.y, port.z), new Vector3(way.x * side, way.y, way.z), burns, side);
            }
        }

        // The jets on its back or in its belly, this long after they lit up.
        void Push(bool fromAbove, float seconds)
        {
            if (seconds <= 0f || seconds >= PushSeconds) return;

            float burns = Mathf.Sin(seconds / PushSeconds * Mathf.PI);
            for (int i = 0; i < 4; i++)
            {
                var at = new Vector3(i % 2 == 0 ? Corner.x : -Corner.x, fromAbove ? Back : Belly, MiddleAlong + (i < 2 ? Corner.z : -Corner.z));
                Fire(at, fromAbove ? Vector3.up : Vector3.down, burns, i);
            }
        }

        // The gas fills a box from its port along the box's own X (DartJet.shader).
        void Fire(Vector3 port, Vector3 way, float burns, int number)
        {
            if (jet == null) return;

            gas.SetVector(EdgeColorId, engineGlow / engineGlow.maxColorComponent);
            gas.SetFloat(IntensityId, JetBrightness * burns);
            gas.SetFloat(SeedId, number * 0.71f);
            var how = new RenderParams(jet) { matProps = gas, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false };
            var size = new Vector3(JetLength * Mathf.Sqrt(burns), JetWidth, JetWidth);
            Graphics.RenderMesh(how, box, 0, transform.localToWorldMatrix * Matrix4x4.TRS(port, Quaternion.FromToRotation(Vector3.right, way), size));
        }

        void OnDestroy()
        {
            if (call >= 0) PadCalls.Show(call, pad, 0f);
        }

        static Vector3 On(Vector3 over, Vector3 far, float t)
        {
            return over + Flat(far) * (2f * t * (1f - t) * far.magnitude * 0.5f) + far * (t * t);
        }

        static Vector3 Way(Vector3 far, float t)
        {
            return (Flat(far) * ((1f - 2f * t) * far.magnitude) + far * (2f * t)).normalized;
        }

        static Vector3 Flat(Vector3 way) => new Vector3(way.x, 0f, way.z).normalized;

        void Show(bool show)
        {
            if (show == shown) return;

            shown = show;
            foreach (Renderer part in parts) part.enabled = show;
        }
    }
}
