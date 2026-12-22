using Squadra.DodgePractice;
using Squadra.Visuals;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The bolts, bars, salvos and Orbs on their way in Dodge Practice, with the targeting lasers that warn of them.
    ///
    /// Each bolt of a threat flies along its lane through the spots it covers (<see cref="DodgeLanes"/>), so a bolt
    /// from the side passes along the middle row and one from below up the middle column, and a salvo is the
    /// parallel bolts through every spot but its gap: what is drawn is what the rules decide. A bar from ahead is
    /// one tall shot standing across the middle column. A threat reaches the Dart where it meets its shield: one that
    /// hits bursts there, and the shot that struck stops; everything else flies on past the Dart, faster, until it is
    /// well off screen, so what has gone by clears the view quickly and never reads as something still to come. A
    /// caught Orb shrinks into the Dart.
    ///
    /// From the moment a threat appears, a thin laser runs down its lane along each line one of its shots will
    /// fly, ending just past the spot it covers nearest the Dart, so the lasers from ahead and from below, which the
    /// camera sees along one line, point in from opposite ends; a salvo's gap has none. A laser brightens as the threat comes, flares
    /// through its last call, when a move that escapes it earns an Orb, and goes out as the threat arrives. A
    /// threat from the side or below is seen only over the end of its lane, so its lasers are its cue. With training
    /// drones (<see cref="TrainingDrones"/>), a threat or an Orb is seen only from the drone that fires it on, out of
    /// its gun, and its lasers run from there.
    ///
    /// The lasers are beams of soft red light, hottest along their middle (<c>Squadra/DodgeBeam</c>), with pulses
    /// racing down them toward the Dart, so each says which way its threat comes and that it is on its way. A bolt
    /// is a white-hot core in a soft orange glow, with a fading tail behind it, shedding embers along its way, and a
    /// light that glints on the hull as it passes; an Orb, a small cut amber crystal (<see cref="OrbModel"/>),
    /// carries a golden light. A hit bursts into a soft ball of light.
    ///
    /// They sit on the stage (<see cref="DodgeStage"/>), in whose space they fly, in a pool made when the run starts;
    /// nothing is made or found per frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DodgeShots : MonoBehaviour
    {
        const int Slots = 10;
        const int MaxBolts = 4;
        const float CatchSeconds = 0.15f;
        static readonly Quaternion AlongZ = Quaternion.Euler(90f, 0f, 0f);
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        // How long, in seconds, a shot takes to go out once it is called off.
        const float CallOffSeconds = 0.3f;

        // How many times between two frames a bar's way along the shield is looked at, so a slow frame misses none of it.
        const int CutSteps = 4;

        // What is left of a bar on one side of the shield that took its middle: the shot itself, its glow, and the end
        // the shield burned off, still glowing.
        sealed class BarTip
        {
            public Transform Body;
            public Renderer BodyRenderer;
            public Transform Halo;
            public Renderer HaloRenderer;
            public Transform End;
            public Renderer EndRenderer;
        }

        // One threat or Orb on screen; it outlives its place in the run until it has faded.
        sealed class Slot
        {
            public Transform Root;
            public readonly Transform[] Bolts = new Transform[MaxBolts];
            public readonly Renderer[] BoltRenderers = new Renderer[MaxBolts];
            public readonly Vector3[] Lines = new Vector3[MaxBolts];
            public readonly Transform[] Tails = new Transform[MaxBolts];
            public readonly Renderer[] TailRenderers = new Renderer[MaxBolts];
            public readonly Transform[] Halos = new Transform[MaxBolts];
            public readonly Renderer[] HaloRenderers = new Renderer[MaxBolts];
            public readonly Vector3[] EmberFrom = new Vector3[MaxBolts];
            public readonly float[] EmberDue = new float[MaxBolts];
            public bool EmberStarted;
            public readonly Transform[] Lasers = new Transform[MaxBolts];
            public readonly Renderer[] LaserRenderers = new Renderer[MaxBolts];
            public float LaserLength;
            public int LaserCount;
            public int BoltCount;
            public int StruckBolt;
            public Transform Bar;
            public Renderer BarRenderer;
            public Transform BarHalo;
            public Renderer BarHaloRenderer;
            public bool IsBar;
            public readonly BarTip[] Tips = new BarTip[2];
            public float CutFrom;
            public float CutTo;
            public float CutAt;
            public double CalledOff;
            public Transform Burst;
            public Renderer BurstRenderer;
            public Transform Orb;
            public OrbModel OrbModel;
            public Light Glow;
            public Incoming Incoming;
            public float From;
            public float Pace;
            public float Reach;
            public Vector3 Contact;
            public DodgeResult Result;
            public bool Resolved;
        }

        [SerializeField] Material boltMaterial;
        [Tooltip("The Orb's cut crystal (Squadra/OrbCrystal).")]
        [SerializeField] Material orbMaterial;
        [Tooltip("The lasers' beams, with pulses running down them (Squadra/DodgeBeam).")]
        [SerializeField] Material laserMaterial;
        [Tooltip("A soft glow without pulses (Squadra/DodgeBeam): round the bolts and in a hit's burst.")]
        [SerializeField] Material haloMaterial;
        [Tooltip("An additive material, tinted by vertex color: the bolts' tails.")]
        [SerializeField] Material glowMaterial;

        [Header("Lanes")]
        [Tooltip("How much of its flight a shot or an Orb from the side or below spends in view, from its drone's "
            + "barrel to the Dart: it moves slower on screen to stay in view that long, and reaches the Dart on time. "
            + "Those lanes run only a short way into the view; 0 shows such a shot at its own speed, over the last of "
            + "its lane only.")]
        [SerializeField, Range(0f, 0.9f)] float sideSeen = 0.5f;
        [Tooltip("How many times its own speed a shot or a missed Orb flies on at once past the Dart, to clear the view.")]
        [SerializeField] float flyOnSpeedUp = 2.5f;
        [Tooltip("How far past the Dart a shot or a missed Orb flies on, well off screen, before it is gone.")]
        [SerializeField] float flyOnDistance = 14f;
        [Tooltip("How far past the Dart a laser reaches. Keep it short: the lasers from ahead and from below run "
            + "along the same line on screen and are told apart by the end they come from.")]
        [SerializeField] float laserPast = 0.25f;

        [Header("Look")]
        [SerializeField] float laserWidth = 0.02f;
        [Tooltip("How bright the pulses running down a laser are, as its threat nears.")]
        [SerializeField] float laserPulse = 0.8f;
        [Tooltip("How many times its threat's speed a laser's pulses race toward the Dart.")]
        [SerializeField] float laserPulseSpeedUp = 1.8f;
        [Tooltip("How much wider a laser grows through its threat's last call; a flared laser stays thinner than a bolt, so the shot stands out from its line.")]
        [SerializeField] float lastCallWidening = 1.4f;
        [Tooltip("A bolt's radius, the Dart being 1 long; a bolt stays wider than its laser, even through the last call.")]
        [SerializeField] float boltRadius = 0.015f;
        [Tooltip("A bolt's length, the Dart being 1 long: about a quarter of the Dart's span reads at a glance without crowding it.")]
        [SerializeField] float boltLength = 0.17f;
        [Tooltip("How much thicker than a bolt a bar is.")]
        [SerializeField] float barThickness = 1.3f;
        [Tooltip("How far round its girdle an Orb's crystal reaches from its middle, the Dart being 1 long.")]
        [SerializeField] float orbRadius = 0.065f;
        [Tooltip("How long a bolt's tail is, in seconds of its flight.")]
        [SerializeField] float tailSeconds = 0.2f;
        [Tooltip("How wide a bolt's tail starts, against the bolt.")]
        [SerializeField] float tailWidth = 1.6f;
        [Tooltip("How much wider than a bolt or a bar its glow is; much wider and, with the bloom, the glow swells into a cloud that hides the shot's shape.")]
        [SerializeField] float haloWidth = 2.6f;
        [Tooltip("How much longer than a bolt its glow is.")]
        [SerializeField] float haloLength = 1.35f;
        [Tooltip("How fast a bolt's glow flickers, in flickers a second.")]
        [SerializeField] float haloFlicker = 23f;
        [Tooltip("How far the light of a bolt or an Orb reaches.")]
        [SerializeField] float lightRange = 1.6f;
        [SerializeField] float lightIntensity = 1.6f;
        [Tooltip("Seconds a hit's burst lasts.")]
        [SerializeField] float burstSeconds = 0.1f;
        [Tooltip("How far a bolt's burst of light spreads as it hits, a bar's farther; much farther and it hides where the "
            + "shot struck the shield.")]
        [SerializeField] float burstRadius = 0.045f;
        [Tooltip("A laser as its threat appears.")]
        [SerializeField, ColorUsage(false, true)] Color laserFaint = new Color(0.35f, 0.02f, 0.02f);
        [Tooltip("A laser just before its threat's last call.")]
        [SerializeField, ColorUsage(false, true)] Color laserCue = new Color(1.6f, 0.08f, 0.06f);
        [Tooltip("A laser through its threat's last call.")]
        [SerializeField, ColorUsage(false, true)] Color laserLastCall = new Color(3.6f, 0.45f, 0.3f);
        [SerializeField, ColorUsage(false, true)] Color boltColor = new Color(2.6f, 1.7f, 0.8f);
        [SerializeField, ColorUsage(false, true)] Color tailColor = new Color(1.8f, 0.32f, 0.07f);
        [SerializeField, ColorUsage(false, true)] Color haloColor = new Color(1.1f, 0.3f, 0.06f);
        [SerializeField] Color boltLight = new Color(1f, 0.5f, 0.2f);
        [SerializeField] Color orbLight = new Color(1f, 0.78f, 0.3f);
        [SerializeField, ColorUsage(false, true)] Color hitColor = new Color(6f, 1.4f, 0.6f);

        readonly Slot[] slots = new Slot[Slots];
        MaterialPropertyBlock block;
        BeamTint beams;
        DodgeTuning tuning;
        DodgeLanes lanes;
        DodgeCamera chase;
        DodgeEffects effects;
        EnergyShield shield;
        double now;

        /// <summary>
        /// Makes the pool of bolts, lasers and Orbs for a run with <paramref name="rules"/>, flying down
        /// <paramref name="stageLanes"/>, seen by <paramref name="camera"/>, shedding embers through
        /// <paramref name="passing"/>, if any, and striking the Dart's shield, <paramref name="dartShield"/>.
        /// </summary>
        public void Build(DodgeTuning rules, DodgeLanes stageLanes, DodgeCamera camera, DodgeEffects passing, EnergyShield dartShield)
        {
            shield = dartShield;
            tuning = rules;
            lanes = stageLanes;
            chase = camera;
            effects = passing;
            block = new MaterialPropertyBlock();
            beams = new BeamTint();

            Mesh tail = BoltTailShape.Make();
            Mesh crystal = OrbModel.BuildCrystal();
            for (int i = 0; i < slots.Length; i++)
                slots[i] = BuildSlot(i, tail, crystal);
        }

        /// <summary>
        /// How fast <paramref name="incoming"/> moves on screen before it reaches the Dart, against its own speed, if
        /// it is seen from <paramref name="from"/> along its lane on: 1 from ahead, where it is in view all its flight,
        /// and slower from the side or below, so it stays in view for the share of its flight kept for those lanes.
        /// It is seen leaving <paramref name="from"/> once the rules have it that far divided by this.
        /// </summary>
        public float ShownPace(Incoming incoming, float from)
        {
            float far = (float)incoming.SpawnDistance;
            if (incoming.Lane == DodgeLane.Front || sideSeen <= 0f || far <= 0f) return 1f;

            return Mathf.Clamp(from / (sideSeen * far), 0.05f, 1f);
        }

        /// <summary>
        /// A threat or an Orb is launched, to be seen from <paramref name="from"/> along its lane on, where the drone
        /// that fires it sits, and its lasers run from there.
        /// </summary>
        public void Launch(Incoming incoming, float from)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                Slot slot = slots[i];
                if (slot.Incoming != null) continue;

                slot.Incoming = incoming;
                slot.From = Mathf.Clamp(from, 0f, (float)incoming.SpawnDistance);
                slot.Pace = ShownPace(incoming, slot.From);
                slot.Resolved = false;
                slot.CalledOff = double.PositiveInfinity;
                slot.StruckBolt = -1;
                Vector3 direction = DodgeLanes.Direction(incoming.Lane);
                slot.Reach = 0f;
                Quaternion facing = DodgeLanes.Facing(incoming.Lane);
                slot.Root.localRotation = facing;
                slot.Root.localScale = Vector3.one;

                slot.BoltCount = incoming.IsThreat ? lanes.LinesOf(incoming, slot.Lines) : 0;
                slot.IsBar = incoming.Kind == IncomingKind.Bar;
                Quaternion toRoot = Quaternion.Inverse(facing);
                block.SetColor(BaseColorId, boltColor);
                slot.Bar.gameObject.SetActive(slot.IsBar);
                slot.Bar.localScale = BarScale(1f);
                slot.BarRenderer.SetPropertyBlock(block);
                slot.BarHalo.gameObject.SetActive(slot.IsBar);
                slot.BarHalo.localScale = BarHaloScale(1f);
                HideTips(slot);
                slot.EmberStarted = false;
                for (int b = 0; b < MaxBolts; b++)
                {
                    bool shown = b < slot.BoltCount && !slot.IsBar;
                    slot.Bolts[b].gameObject.SetActive(shown);
                    slot.Halos[b].gameObject.SetActive(shown);
                    slot.EmberDue[b] = 0f;
                    if (!shown) continue;

                    slot.Bolts[b].localPosition = toRoot * slot.Lines[b];
                    slot.Bolts[b].localScale = BoltScale(1f);
                    slot.BoltRenderers[b].SetPropertyBlock(block);
                    slot.Halos[b].localPosition = toRoot * slot.Lines[b];
                    slot.Halos[b].localScale = HaloScale(1f);
                }

                // A bar has no tails: behind it they would stretch it into a tall column on screen.
                block.SetColor(BaseColorId, tailColor);
                Vector3 middle = Vector3.zero;
                for (int b = 0; b < MaxBolts; b++)
                {
                    if (b < slot.BoltCount) middle += toRoot * slot.Lines[b];
                    bool shown = b < slot.BoltCount && !slot.IsBar;
                    slot.Tails[b].gameObject.SetActive(shown);
                    if (!shown) continue;

                    slot.Tails[b].localPosition = toRoot * slot.Lines[b];
                    slot.Tails[b].localScale = TailScale(incoming, 1f);
                    slot.TailRenderers[b].SetPropertyBlock(block);
                }

                // One light for the threat, among its shots; an Orb's is golden.
                slot.Glow.transform.localPosition = slot.BoltCount > 0 ? middle / slot.BoltCount : Vector3.zero;
                slot.Glow.color = incoming.IsThreat ? boltLight : orbLight;
                slot.Glow.intensity = 0f;

                // Each laser runs from where the threat comes into sight, through its line's spot, on past the Dart. A
                // bar has one, through its middle: from the chase camera three stacked ones would make one bright pillar.
                float far = slot.From;
                slot.LaserLength = far + laserPast;
                slot.LaserCount = slot.IsBar ? 1 : slot.BoltCount;
                Vector3 barLine = Vector3.zero;
                for (int b = 0; b < slot.BoltCount; b++) barLine += slot.Lines[b] / slot.BoltCount;
                for (int b = 0; b < MaxBolts; b++)
                {
                    bool shown = b < slot.LaserCount;
                    slot.Lasers[b].gameObject.SetActive(shown);
                    if (!shown) continue;

                    Vector3 line = slot.IsBar ? barLine : slot.Lines[b];
                    slot.Lasers[b].SetLocalPositionAndRotation(line + direction * ((far - laserPast) * 0.5f), facing * AlongZ);
                    slot.Lasers[b].localScale = LaserScale(slot.LaserLength, 1f);
                }

                slot.Orb.gameObject.SetActive(!incoming.IsThreat);
                slot.Orb.localScale = Vector3.one;
                slot.Burst.gameObject.SetActive(false);
                slot.Root.gameObject.SetActive(true);
                return;
            }

            Debug.LogWarning("Squadra: Dodge Practice has more on its way than it can show; one launch is not drawn.", this);
        }

        /// <summary>
        /// How hard a threat strikes the Dart's shield (<see cref="ShieldStrength"/>): a bar is a wide ray, a bolt or
        /// one of a salvo's an ordinary bolt.
        /// </summary>
        public static float StrengthOf(Incoming incoming)
        {
            return incoming.Kind == IncomingKind.Bar ? ShieldStrength.Ray : ShieldStrength.Bolt;
        }

        /// <summary>
        /// Something reached the Dart, drawn at <paramref name="dart"/> in the stage's space: a hit bursts on its
        /// shield, at <paramref name="contact"/> in the same space, a caught Orb shrinks into the Dart, the rest fly
        /// on. False if it was never drawn.
        /// </summary>
        public bool Resolve(DodgeOutcome outcome, Vector3 dart, out Vector3 contact)
        {
            contact = Vector3.zero;
            for (int i = 0; i < slots.Length; i++)
            {
                Slot slot = slots[i];
                if (slot.Incoming != outcome.Incoming) continue;

                slot.Resolved = true;
                slot.Result = outcome.Result;

                // Its lasers go out as it passes, a last-call dodge's too, so nothing lingers over the lines of
                // the threats still coming.
                for (int b = 0; b < MaxBolts; b++)
                    slot.Lasers[b].gameObject.SetActive(false);

                if (outcome.Result == DodgeResult.Hit)
                {
                    // The shot along the line the Dart was on stops there and bursts. It strikes where its own line
                    // meets the shield, off to a side if the Dart was on the move. Of a bar the shield takes only what
                    // runs into it: the ends above and below fly on.
                    Vector3 direction = DodgeLanes.Direction(outcome.Incoming.Lane);
                    Vector3 on = DodgeLanes.Across(direction, dart);
                    slot.StruckBolt = Nearest(slot, on);
                    contact = shield.Contact(slot.StruckBolt >= 0 ? slot.Lines[slot.StruckBolt] : on, direction);
                    // Kept on the shield, which the hit is about to knock and roll.
                    slot.Contact = Quaternion.Inverse(shield.Root.localRotation) * (contact - shield.Root.localPosition);
                    if (slot.IsBar)
                    {
                        slot.Bar.gameObject.SetActive(false);
                        slot.BarHalo.gameObject.SetActive(false);
                        slot.CutFrom = slot.CutTo = contact.y;
                        slot.CutAt = slot.Reach;
                        slot.EmberStarted = false;
                    }
                    else if (slot.StruckBolt >= 0)
                    {
                        slot.Bolts[slot.StruckBolt].gameObject.SetActive(false);
                        slot.Tails[slot.StruckBolt].gameObject.SetActive(false);
                        slot.Halos[slot.StruckBolt].gameObject.SetActive(false);
                    }

                    slot.Burst.gameObject.SetActive(true);
                }

                return true;
            }

            return false;
        }

        /// <summary>
        /// Whatever is still on its way is called off at the moment <paramref name="at"/>: it stops where it is, its
        /// lasers go dark and it goes out. What has reached the Dart already plays out as it would.
        /// </summary>
        public void CallOff(double at)
        {
            foreach (Slot slot in slots)
            {
                if (slot.Incoming == null || slot.Resolved) continue;

                slot.CalledOff = at;
                for (int b = 0; b < MaxBolts; b++) slot.Lasers[b].gameObject.SetActive(false);
            }
        }

        /// <summary>Draws what is on its way at the moment <paramref name="time"/>, the Dart drawn at <paramref name="dart"/>.</summary>
        public void Show(double time, Vector3 dart)
        {
            now = time;
            for (int i = 0; i < slots.Length; i++)
                if (slots[i].Incoming != null)
                    ShowSlot(slots[i], dart);
        }

        void ShowSlot(Slot slot, Vector3 dart)
        {
            Incoming incoming = slot.Incoming;
            bool calledOff = now >= slot.CalledOff;
            float distance = (float)incoming.DistanceAt(calledOff ? slot.CalledOff : now);
            // The ends of a bar whose middle the shield took fly on at the bar's own speed, to be seen passing.
            bool cut = slot.IsBar && slot.Resolved && slot.Result == DodgeResult.Hit;

            // Past the Dart, whatever flies on speeds up and keeps going until it is well off screen, shrinking
            // away over the last of the way.
            // A shot from ahead or from below flies on toward the camera behind and above the Dart, so it is gone
            // before it gets near, where it would fill the view.
            // Before it, a shot from the side or below moves slower on screen than it flies, so it is in view longer;
            // it reaches the Dart on time all the same.
            float boost = slot.Pace;
            float fade = 1f;
            // Its way ends with its nose on the shield, wherever the Dart's move has taken it and however it is turned,
            // stretching or shortening with the move as it comes. An Orb comes through to the Dart itself.
            Vector3 direction = DodgeLanes.Direction(incoming.Lane);
            if (incoming.IsThreat && !slot.Resolved)
                slot.Reach = Mathf.Min(Vector3.Dot(shield.Contact(dart, direction), direction) + boltLength * 0.5f, slot.From);
            if (distance >= 0f) distance = slot.Reach + distance * slot.Pace * (1f - slot.Reach / Mathf.Max(0.01f, slot.From));
            else
            {
                boost = cut ? 1f : flyOnSpeedUp;
                distance = slot.Reach + distance * boost;
                float reach = incoming.Lane == DodgeLane.Below ? Mathf.Min(flyOnDistance, chase.Offset.y * 0.75f)
                    : incoming.Lane == DodgeLane.Front ? Mathf.Min(flyOnDistance, -chase.Offset.z * 0.75f)
                    : flyOnDistance;
                float shrink = Mathf.Max(0.01f, reach * 0.3f);
                fade = Mathf.Clamp01((reach + distance) / shrink);
            }

            slot.Root.localPosition = direction * distance;
            // An Orb meets the Dart wherever a move along its line has taken it, as a move along its line still
            // catches it: its way stretches or shortens with the Dart's own move, so it never flies through the
            // Dart to the middle and jumps back once caught.
            if (!incoming.IsThreat)
                slot.Root.localPosition += direction * Vector3.Dot(dart, direction);
            if (calledOff) fade = 1f - Mathf.Clamp01((float)(now - slot.CalledOff) / CallOffSeconds);
            bool done = fade <= 0f;

            // Not out of its drone's gun yet: unseen, and shedding nothing.
            bool unseen = distance > slot.From;
            if (unseen) fade = 0f;

            if (slot.Resolved && slot.Result == DodgeResult.Caught)
            {
                float t = (float)((now - incoming.CrossingTime) / CatchSeconds);
                slot.Root.localPosition = dart;
                slot.Orb.localScale = Vector3.one * Mathf.Max(0f, 1f - t);
                slot.OrbModel.Show(now, transform.rotation);
                done = t >= 1f;
            }
            else if (!incoming.IsThreat)
            {
                slot.Orb.localScale = Vector3.one * fade;
                slot.OrbModel.Show(now, transform.rotation);
            }
            else
            {
                Vector3 scale = BoltScale(fade);
                Vector3 tail = TailScale(incoming, fade, boost);
                Vector3 halo = HaloScale(fade);
                for (int b = 0; b < slot.BoltCount; b++)
                {
                    slot.Bolts[b].localScale = scale;
                    slot.Tails[b].localScale = tail;
                    slot.Halos[b].localScale = halo;
                }

                slot.Bar.localScale = BarScale(fade);
                slot.BarHalo.localScale = BarHaloScale(fade);
                if (cut) ShowTips(slot, direction, distance, fade);
                ShowHalos(slot);
                if (unseen) slot.EmberStarted = false;
                else ShedEmbers(slot);
                if (!slot.Resolved && !calledOff) ShowLasers(slot);
            }

            // The light brightens as the threat nears, so it glints on the hull as it passes, and fades with it.
            float near = Mathf.Clamp01(1f - Mathf.Abs(distance) / Mathf.Max(0.01f, (float)incoming.SpawnDistance));
            slot.Glow.intensity = lightIntensity * fade * (0.25f + 0.75f * near * near);

            if (slot.Resolved && slot.Result == DodgeResult.Hit)
            {
                // The shield took the shot, and lights the hull from where it struck: its light goes no farther.
                slot.Glow.intensity = 0f;

                // A soft ball of light, white-hot at first, swelling and cooling as it fades.
                float t = (float)((now - incoming.CrossingTime) / burstSeconds);
                slot.Burst.localPosition = shield.Root.localPosition + shield.Root.localRotation * slot.Contact;
                slot.Burst.localScale = Vector3.one * (burstRadius * 2f * ShieldStrength.Size(StrengthOf(incoming)) * (0.35f + 0.65f * Mathf.Sqrt(Mathf.Clamp01(t))));
                float left = Mathf.Clamp01(1f - t);
                beams.ShowGlow(slot.BurstRenderer, Color.Lerp(hitColor, boltColor * 1.5f, left * left) * (left * left));
                if (t >= 1f) slot.Burst.gameObject.SetActive(false);
                done = done && t >= 1f;
            }

            if (!done) return;

            slot.Incoming = null;
            slot.Root.gameObject.SetActive(false);
            slot.Burst.gameObject.SetActive(false);
        }

        // The glow round a threat's bolts or bar flickers, as plasma does; each threat flickers out of step.
        void ShowHalos(Slot slot)
        {
            Color color = haloColor * Flicker(slot);
            if (slot.IsBar)
            {
                beams.ShowGlow(slot.BarHaloRenderer, color);
                return;
            }

            for (int b = 0; b < slot.BoltCount; b++)
                if (slot.Halos[b].gameObject.activeSelf)
                    beams.ShowGlow(slot.HaloRenderers[b], color);
        }

        float Flicker(Slot slot)
        {
            float phase = (float)(slot.Incoming.LaunchTime * 7.3d);
            return 0.82f + 0.12f * Mathf.Sin((float)(now * haloFlicker * Mathf.PI * 2d) + phase)
                + 0.06f * Mathf.Sin((float)(now * haloFlicker * 4.7d) + phase * 2f);
        }

        // Each shot sheds embers along the way it flew since the last frame; the one that struck sheds no more.
        void ShedEmbers(Slot slot)
        {
            if (effects == null) return;

            bool struck = slot.Resolved && slot.Result == DodgeResult.Hit;
            if (struck && slot.IsBar)
            {
                ShedTipEmbers(slot);
                return;
            }

            Quaternion toRoot = Quaternion.Inverse(slot.Root.localRotation);
            for (int b = 0; b < slot.BoltCount; b++)
            {
                Vector3 at = slot.Root.TransformPoint(toRoot * slot.Lines[b]);
                bool gone = struck && b == slot.StruckBolt;
                if (slot.EmberStarted && !gone) effects.Embers(slot.EmberFrom[b], at, ref slot.EmberDue[b]);
                slot.EmberFrom[b] = at;
            }

            slot.EmberStarted = true;
        }

        // ------------------------------------------------------------------ a bar's ends

        // A bar that ran into the shield: the shield takes what runs into it, a gap that opens as the bar slides along
        // it from its nose to its widest and never closes again, and the ends above and below fly on.
        void ShowTips(Slot slot, Vector3 direction, float distance, float fade)
        {
            for (int i = 1; i <= CutSteps; i++)
            {
                Vector3 at = direction * Mathf.Lerp(slot.CutAt, distance, (float)i / CutSteps);
                if (!shield.Span(at, Vector3.up, out float from, out float to)) continue;
                slot.CutFrom = Mathf.Min(slot.CutFrom, from);
                slot.CutTo = Mathf.Max(slot.CutTo, to);
            }

            slot.CutAt = distance;
            // They thin out once past the Dart, so what flies on between it and the camera doesn't hide it.
            float thin = Mathf.Lerp(1f, 0.22f, Mathf.Clamp01(-distance / 1.1f));
            float half = (float)tuning.LiftTravel + boltRadius * barThickness;
            float hot = Mathf.Exp(-(float)(now - slot.Incoming.CrossingTime) / 0.25f);
            ShowTip(slot, slot.Tips[0], slot.CutTo, half, slot.CutTo, fade, thin, hot);
            ShowTip(slot, slot.Tips[1], -half, slot.CutFrom, slot.CutFrom, fade, thin, hot);
        }

        // The piece from one height to another, burned off at <paramref name="end"/>; gone when nothing is left of it.
        void ShowTip(Slot slot, BarTip tip, float from, float to, float end, float fade, float thin, float hot)
        {
            float half = (to - from) * 0.5f;
            bool shown = half > boltRadius && fade > 0f;
            tip.Body.gameObject.SetActive(shown);
            tip.Halo.gameObject.SetActive(shown);
            tip.End.gameObject.SetActive(shown);
            if (!shown) return;

            var middle = new Vector3(0f, (from + to) * 0.5f, 0f);
            float diameter = boltRadius * 2f * barThickness * fade * thin;
            tip.Body.localPosition = middle;
            tip.Body.localScale = new Vector3(diameter, half * fade, diameter);
            float glow = diameter * haloWidth * 0.6f;
            tip.Halo.localPosition = middle;
            tip.Halo.localScale = new Vector3(glow, half * fade, glow);
            beams.ShowGlow(tip.HaloRenderer, haloColor * Flicker(slot));

            // The burned end glows white-hot and cools into the bar.
            tip.End.localPosition = new Vector3(0f, middle.y + (end - middle.y) * fade, 0f);
            tip.End.localScale = Vector3.one * (boltRadius * (2.2f + 3f * hot) * fade * thin);
            beams.ShowGlow(tip.EndRenderer, Color.Lerp(haloColor * 1.5f, hitColor, hot));
        }

        void HideTips(Slot slot)
        {
            foreach (BarTip tip in slot.Tips)
            {
                tip.Body.gameObject.SetActive(false);
                tip.Halo.gameObject.SetActive(false);
                tip.End.gameObject.SetActive(false);
            }
        }

        // The burned ends shed embers as they fly on.
        void ShedTipEmbers(Slot slot)
        {
            for (int t = 0; t < slot.Tips.Length; t++)
            {
                Vector3 at = slot.Tips[t].End.position;
                if (slot.EmberStarted && slot.Tips[t].End.gameObject.activeSelf)
                    effects.Embers(slot.EmberFrom[t], at, ref slot.EmberDue[t]);
                slot.EmberFrom[t] = at;
            }

            slot.EmberStarted = true;
        }

        // A threat's lasers brighten from faint to the cue as it comes, flare through its last call, and stay
        // lit, dimmer, once a move would be too late.
        void ShowLasers(Slot slot)
        {
            Incoming incoming = slot.Incoming;
            Color color;
            float widening = 1f;
            float pulse = laserPulse;
            if (now < incoming.LastCallOpens)
            {
                float t = Mathf.Clamp01((float)((now - incoming.LaunchTime) / (incoming.LastCallOpens - incoming.LaunchTime)));
                float flicker = 0.85f + 0.15f * Mathf.Sin((float)(now * 70d));
                color = Color.Lerp(laserFaint, laserCue, t * t) * flicker;
                pulse *= 0.3f + 0.7f * t;
            }
            else if (now <= incoming.LastCallCloses)
            {
                color = laserLastCall;
                widening = lastCallWidening;
            }
            else
            {
                color = laserCue;
            }

            // The pulses race down the lane toward the Dart, faster than the threat behind them.
            float offset = (float)((now - incoming.LaunchTime) * incoming.Speed * laserPulseSpeedUp);
            Vector3 scale = LaserScale(slot.LaserLength, widening);
            for (int b = 0; b < slot.LaserCount; b++)
            {
                slot.Lasers[b].localScale = scale;
                beams.ShowBeam(slot.LaserRenderers[b], color, pulse, offset, slot.LaserLength);
            }
        }

        // A bolt's glow: wider than the bolt and a little longer, so it reads as plasma rather than a solid.
        Vector3 HaloScale(float fade)
        {
            float diameter = boltRadius * 2f * haloWidth * fade;
            return new Vector3(diameter, boltLength * 0.5f * haloLength * fade, diameter);
        }

        // A bar's glow: round the whole bar, a little taller.
        Vector3 BarHaloScale(float fade)
        {
            float diameter = boltRadius * 2f * barThickness * haloWidth * 0.6f * fade;
            float half = ((float)tuning.LiftTravel + boltRadius * barThickness) * 1.12f + diameter * 0.25f;
            return new Vector3(diameter, half * fade, diameter);
        }

        // A tail as long as the bolt flies in its tail's time, behind the bolt; longer as it speeds away.
        Vector3 TailScale(Incoming incoming, float fade, float boost = 1f)
        {
            float width = boltRadius * tailWidth * fade;
            return new Vector3(width, width, (float)incoming.Speed * boost * tailSeconds * fade);
        }

        // A bar stands up across the middle column, from just below the lowered spot to just above the lifted
        // one; the capsule stands two units tall along its Y, which the slot's root keeps upright for the lane ahead.
        Vector3 BarScale(float fade)
        {
            float diameter = boltRadius * 2f * barThickness * fade;
            return new Vector3(diameter, ((float)tuning.LiftTravel + boltRadius * barThickness) * fade, diameter);
        }

        Vector3 BoltScale(float fade)
        {
            float diameter = boltRadius * 2f * fade;
            return new Vector3(diameter, boltLength * 0.5f * fade, diameter);
        }

        // A laser of the given length, widened by the given factor; the cylinder stands two units tall.
        Vector3 LaserScale(float length, float widening)
        {
            float width = laserWidth * widening;
            return new Vector3(width, length * 0.5f, width);
        }

        static int Nearest(Slot slot, Vector3 across)
        {
            int nearest = -1;
            float best = float.PositiveInfinity;
            for (int b = 0; b < slot.BoltCount; b++)
            {
                float d = (slot.Lines[b] - across).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                nearest = b;
            }

            return nearest;
        }

        Slot BuildSlot(int index, Mesh tail, Mesh crystal)
        {
            var root = new GameObject("Incoming " + index).transform;
            root.SetParent(transform, false);

            // The capsule stands along its Y; the slot's root faces down the lane.
            Mesh capsule = Resources.GetBuiltinResource<Mesh>("Capsule.fbx");
            Mesh sphere = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            var slot = new Slot { Root = root };
            for (int b = 0; b < MaxBolts; b++)
            {
                Renderer bolt = Part("Bolt " + b, root, capsule, boltMaterial, Vector3.zero, AlongZ, BoltScale(1f));
                slot.Bolts[b] = bolt.transform;
                slot.BoltRenderers[b] = bolt;
                Renderer trail = Part("Tail " + b, root, tail, glowMaterial, Vector3.zero, Quaternion.identity, Vector3.one);
                slot.Tails[b] = trail.transform;
                slot.TailRenderers[b] = trail;
                Renderer halo = Part("Glow " + b, root, capsule, haloMaterial, Vector3.zero, AlongZ, HaloScale(1f));
                slot.Halos[b] = halo.transform;
                slot.HaloRenderers[b] = halo;
            }

            slot.BarRenderer = Part("Bar", root, capsule, boltMaterial, Vector3.zero, Quaternion.identity, Vector3.one);
            slot.Bar = slot.BarRenderer.transform;
            slot.Bar.gameObject.SetActive(false);
            slot.BarHaloRenderer = Part("Bar Glow", root, capsule, haloMaterial, Vector3.zero, Quaternion.identity, Vector3.one);
            slot.BarHalo = slot.BarHaloRenderer.transform;
            slot.BarHalo.gameObject.SetActive(false);
            for (int t = 0; t < slot.Tips.Length; t++)
                slot.Tips[t] = BuildTip(t, root, capsule, sphere);
            HideTips(slot);

            var glow = new GameObject("Light").AddComponent<Light>();
            glow.transform.SetParent(root, false);
            glow.type = LightType.Point;
            glow.range = lightRange;
            glow.shadows = LightShadows.None;
            glow.intensity = 0f;
            slot.Glow = glow;

            slot.OrbModel = new OrbModel(root, crystal, orbMaterial, orbRadius);
            slot.Orb = slot.OrbModel.Root;

            // The lasers and the burst stay put on the stage, not with the threat flying on.
            Mesh cylinder = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
            for (int b = 0; b < MaxBolts; b++)
            {
                Renderer laser = Part("Laser " + index + "." + b, transform, cylinder, laserMaterial, Vector3.zero, Quaternion.identity, Vector3.one);
                laser.gameObject.SetActive(false);
                slot.Lasers[b] = laser.transform;
                slot.LaserRenderers[b] = laser;
            }

            slot.BurstRenderer = Part("Burst " + index, transform, sphere, haloMaterial, Vector3.zero, Quaternion.identity, Vector3.one);
            slot.Burst = slot.BurstRenderer.transform;
            slot.Burst.gameObject.SetActive(false);
            root.gameObject.SetActive(false);
            return slot;
        }

        BarTip BuildTip(int index, Transform root, Mesh capsule, Mesh sphere)
        {
            var tip = new BarTip
            {
                BodyRenderer = Part("Bar Tip " + index, root, capsule, boltMaterial, Vector3.zero, Quaternion.identity, Vector3.one),
                HaloRenderer = Part("Bar Tip Glow " + index, root, capsule, haloMaterial, Vector3.zero, Quaternion.identity, Vector3.one),
                EndRenderer = Part("Bar Tip End " + index, root, sphere, haloMaterial, Vector3.zero, Quaternion.identity, Vector3.one),
            };
            tip.Body = tip.BodyRenderer.transform;
            tip.Halo = tip.HaloRenderer.transform;
            tip.End = tip.EndRenderer.transform;
            block.SetColor(BaseColorId, boltColor);
            tip.BodyRenderer.SetPropertyBlock(block);
            return tip;
        }

        static Renderer Part(string name, Transform parent, Mesh mesh, Material material, Vector3 position,
            Quaternion rotation, Vector3 scale)
        {
            Renderer part = Shapes.CreatePart(name, parent, mesh, material);
            part.transform.SetLocalPositionAndRotation(position, rotation);
            part.transform.localScale = scale;
            return part;
        }
    }
}
