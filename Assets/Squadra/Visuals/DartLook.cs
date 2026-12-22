using Squadra.Simulation;
using Squadra.Visuals;
using UnityEngine;
using UnityEngine.Serialization;

namespace Squadra
{
    /// <summary>
    /// One whole look of a Dart, self-contained, so a faction can later get a look of its own that behaves the
    /// same: the close-up model (shown one or a few at a time, lit by the scene, with <see cref="DartCloseUp"/>
    /// on it), a slot for the battlefield model (filled in stage 3), the materials, the hull's paint for each
    /// owner's color, the engine's four states,
    /// how far and how fast it banks, the guns' charge glow, how its positioning thrusters fire, how its engine's flame
    /// surges as it is opened up and the exhaust's particles. Every look provides the same named mount
    /// points (<see cref="MountNames"/>) and muzzle points (<see cref="MuzzleNames"/>), so effects and upgrades
    /// ask the look where a part sits or a gun fires from instead of guessing an offset per look.
    ///
    /// The shipped look is <c>Visuals/Models/Dart/DartLook.asset</c>, built from <c>Art/Darts/build_dart.py</c>'s
    /// export; <c>Squadra &gt; Build Showcase Scene</c> makes its materials, prefab and this asset when they are
    /// missing and otherwise leaves them as edited.
    /// </summary>
    [CreateAssetMenu(menuName = "Squadra/Dart Look", fileName = "DartLook")]
    public sealed class DartLook : ScriptableObject
    {
        /// <summary>
        /// The mount points every Dart look provides, by name: the engine, the guns and the retro jets at the
        /// nose, the shield emitter on the dorsal spine, the wings or armor, and the positioning thrusters in the
        /// wings and on the spine, each at its port's centre with its +Z along the Dart's top.
        /// </summary>
        public static readonly string[] MountNames =
        {
            "Mount.Engine", "Mount.Gun.L", "Mount.Gun.R", "Mount.RetroJet.L", "Mount.RetroJet.R", "Mount.Shield",
            "Mount.Wing.L", "Mount.Wing.R", "Mount.Thruster.Wing.L", "Mount.Thruster.Wing.R", "Mount.Thruster.Spine",
        };

        /// <summary>The muzzle points every Dart look provides, one at each gun's barrel tip.</summary>
        public static readonly string[] MuzzleNames = { "Muzzle.Gun.L", "Muzzle.Gun.R" };

        [Header("Flight (seconds and world units)")]
        [SerializeField, Min(0.01f)] float burnAcceleration = 12f;
        [FormerlySerializedAs("rcsAcceleration")]
        [SerializeField, Min(0.01f)] float thrusterAcceleration = 2f;
        [SerializeField, Min(0.01f)] float burnSeconds = 0.48f;
        [Tooltip("Seconds to turn through 180 degrees before launch.")]
        [SerializeField, Min(0.01f)] float turnSeconds = 1.15f;
        [SerializeField, Min(0.01f)] float flipSeconds = 1f;
        [SerializeField, Range(0f, 0.99f)] float coastShare = 0.7f;
        [Tooltip("Extra time for the continuous arrival turn. Also the preferred length of a hop pulse.")]
        [SerializeField, Min(0.01f)] float settleSeconds = 0.25f;
        [Tooltip("Prefer a hop if the average speed covers this distance or less in half the arrival turn.")]
        [SerializeField, Min(0.001f)] float settleDistance = 0.035f;
        [SerializeField, Range(0f, 0.99f)] float stagger = 0.12f;
        [SerializeField, Min(0.01f)] float heatSeconds = 2.5f;
        [SerializeField, Min(0f)] float burnReach = 0.55f;
        [FormerlySerializedAs("rcsReach")]
        [SerializeField, Min(0f)] float maneuverReach = 0.125f;
        [FormerlySerializedAs("rcsBrightness")]
        [SerializeField, Min(0f)] float maneuverBrightness = 4f;
        [SerializeField, Min(0f)] float battlefieldPuffScale = 2f;

        public FlightSettings Flight => new FlightSettings(burnAcceleration, thrusterAcceleration, burnSeconds,
            turnSeconds, flipSeconds, coastShare, settleSeconds, settleDistance, stagger);
        public float HeatSeconds => heatSeconds;
        public float BurnReach => burnReach;
        public float ManeuverReach => maneuverReach;
        public float ManeuverBrightness => maneuverBrightness;
        public float BattlefieldPuffScale => battlefieldPuffScale;

        [Header("Models")]
        [Tooltip("The close-up model: a prefab with DartCloseUp on its root, one unit long, nose along +X and top "
            + "toward the camera.")]
        [SerializeField] GameObject closeUpModel;

        [Tooltip("The battlefield model, at most 256 vertices, drawn in batches by the thousand. Empty until stage 3 "
            + "of the Dart look fills it.")]
        [SerializeField] Mesh battlefieldModel;

        [Header("Materials")]
        [Tooltip("The hull and its parts, reading the baked maps; the owner's paint is laid on where the base map's "
            + "alpha marks it.")]
        [SerializeField] Material hull;

        [Tooltip("The sensor eye at the nose.")]
        [SerializeField] Material sensorEye;

        [Tooltip("The glow inside the engine's and the retro jets' nozzles. Its own emission is the glow at full; "
            + "each engine state sets a share of it.")]
        [SerializeField] Material engineGlow;

        [Tooltip("The guns' charge glow areas, the copper bands at the front of their receivers.")]
        [SerializeField] Material chargeGlow;

        [Tooltip("The plumes: the retro jets' flames, the side thrusters' puffs and the positioning thrusters' jets.")]
        [SerializeField] Material plume;

        [Tooltip("The main engine's flame, a volume of glowing gas (Squadra/DartFlame): its shape, strands, core and "
            + "shock diamonds.")]
        [SerializeField] Material engineFlame;

        [Tooltip("The positioning thrusters' light rings on top. Their own emission is their faint glow at rest; "
            + "firing, they burn in the owner's color.")]
        [SerializeField] Material thrusterGlowTop;

        [Tooltip("The positioning thrusters' light rings underneath, as on top: each side lights only as it fires.")]
        [SerializeField] Material thrusterGlowUnder;

        [Tooltip("The positioning thrusters' vanes on top: machined metal, glowing from within in the owner's color "
            + "as they fire.")]
        [SerializeField] Material thrusterVanesTop;

        [Tooltip("The positioning thrusters' vanes underneath, as on top.")]
        [SerializeField] Material thrusterVanesUnder;

        [Tooltip("The exhaust's particles, the thrusters' streaks and the engine's stream: an additive "
            + "particle material, which each part tints.")]
        [SerializeField] Material exhaust;

        [Header("Paint")]
        [Tooltip("The hull's paint for each player's palette color. Any other color is deepened by PaintShade, "
            + "which leaves grays as they are.")]
        [SerializeField]
        DartPaintShade[] paintShades =
        {
            // The concept's royal blue as the Showcase shows it: the concept's own 0x185EE4, painted as it is,
            // came out duller (median 27,94,205 against the concept's 24,93,227) once the game's tonemapping
            // eased its blue down. The others are PaintShade's deeper shades of the palette's colors.
            new DartPaintShade(Faction.Blue, Hex(0x1A5CFF)),
            new DartPaintShade(Faction.Red, Hex(0xE31F32)),
            new DartPaintShade(Faction.Green, Hex(0x20BE4C)),
            new DartPaintShade(Faction.Yellow, Hex(0xD7C61E)),
            new DartPaintShade(Faction.Purple, Hex(0x7D32E3)),
            new DartPaintShade(Faction.Orange, Hex(0xE3711A)),
            new DartPaintShade(Faction.Neutral, Hex(0x9AA3B5)),
        };

        [Header("Engine states")]
        [SerializeField] DartEngineLook pushing = new DartEngineLook(1.15f, 1.05f, 4f, 1f, 0f, 1.4f, 0f, 0f, 0f);
        [SerializeField] DartEngineLook cruising = new DartEngineLook(0.8f, 0.9f, 2.4f, 0.25f, 0f, 1f, 0f, 0f, 0f);
        [SerializeField] DartEngineLook holdingStill = new DartEngineLook(0.17f, 0.8f, 1.3f, 0.1f, 0.6f, 0.35f, 0f, 0f, 1f);
        [SerializeField] DartEngineLook braking = new DartEngineLook(0f, 0.5f, 0f, 0f, 0f, 0.12f, 0.16f, 3f, 0f);

        [Tooltip("About how long the engine takes to ease from one state to the next, in seconds.")]
        [Min(0f)]
        [SerializeField] float engineEaseSeconds = 0.35f;

        [Tooltip("How many times a second a pulsing engine dims and brightens.")]
        [Min(0f)]
        [SerializeField] float pulseRate = 1.2f;

        [Tooltip("About how often each side thruster puffs while the Dart holds still, in seconds.")]
        [Min(0.1f)]
        [SerializeField] float puffInterval = 1.7f;

        [Tooltip("How long one puff lasts, in seconds.")]
        [Min(0.01f)]
        [SerializeField] float puffSeconds = 0.2f;

        [Tooltip("How far a puff reaches at its fullest, in Dart lengths.")]
        [Min(0f)]
        [SerializeField] float puffLength = 0.05f;

        [Tooltip("How bright a puff burns at its fullest.")]
        [Min(0f)]
        [SerializeField] float puffBrightness = 1.6f;

        [Header("Engine surge")]
        [Tooltip("How much longer the flame leaps as the engine is opened from nothing to full, as a share of its "
            + "length; less for a smaller change.")]
        [Min(0f)]
        [SerializeField] float kickStretch = 0.7f;

        [Tooltip("How much brighter the flame burns at that moment, as a share of its brightness.")]
        [Min(0f)]
        [SerializeField] float kickBrightness = 0.8f;

        [Tooltip("How long the leap lasts: it fades to about a third in this many seconds.")]
        [Min(0.01f)]
        [SerializeField] float kickSeconds = 0.13f;

        [Tooltip("How fast the ignition's bright wave runs down the flame, in Dart lengths per second.")]
        [Min(0f)]
        [SerializeField] float waveSpeed = 4.5f;

        [Tooltip("How long the bell takes to heat up, in seconds.")]
        [Min(0.01f)]
        [SerializeField] float bellHeatSeconds = 0.15f;

        [Tooltip("How long the bell takes to cool: it glows on after the flame is cut.")]
        [Min(0.01f)]
        [SerializeField] float bellCoolSeconds = 0.9f;

        [Tooltip("How bright the metal at the bottom of the nozzle glows, as a share of the engine glow material's own: "
            + "the flame's core burns over it.")]
        [Min(0f)]
        [SerializeField] float throatGlow = 0.12f;

        [Tooltip("How fast the gas leaves, in Dart lengths per second, for how far the flame leans away from a Dart that "
            + "moves sideways: the faster, the less.")]
        [Min(0.1f)]
        [SerializeField] float gasSpeed = 9f;

        [Tooltip("About how long the flame takes to lean, in seconds.")]
        [Min(0f)]
        [SerializeField] float leanSeconds = 0.05f;

        [Header("Engine light")]
        [Tooltip("How bright a light the flame casts on the Dart's tail and what it passes while the engine pushes, for a "
            + "model asked to cast it; less as the flame burns dimmer.")]
        [Min(0f)]
        [SerializeField] float engineLight = 1.2f;

        [Tooltip("How far the engine light reaches, in Dart lengths.")]
        [Min(0f)]
        [SerializeField] float engineLightReach = 2.8f;

        // Nearer, it washes the Dart's tail pale and hides its finish: the tail and the wings' trailing edges should
        // only catch it.
        [Tooltip("How far behind the engine's nozzle the light stands, in the flame, in Dart lengths.")]
        [Min(0f)]
        [SerializeField] float engineLightBack = 0.7f;

        [Tooltip("How much the engine light flickers, as a share of its brightness.")]
        [Range(0f, 0.5f)]
        [SerializeField] float engineLightFlicker = 0.15f;

        [Header("Banking")]
        [Tooltip("The largest bank to either side, in degrees.")]
        [Range(0f, 90f)]
        [SerializeField] float largestBank = 60f;

        [Tooltip("About how long the Dart takes to reach a new bank, in seconds.")]
        [Min(0f)]
        [SerializeField] float bankEaseSeconds = 0.2f;

        [Header("Charge glow")]
        [Tooltip("The guns' charge glow's color: one of its own, apart from the owners', the sensor eye's cyan and the "
            + "engine's white. A placeholder until shots have a look of their own; the glow follows it.")]
        [ColorUsage(false)]
        [SerializeField] Color chargeGlowColor = new Color(1f, 0.235f, 0.627f, 1f);

        [Tooltip("How bright the charge glow burns at full charge; above 1 the game's bloom catches it.")]
        [Min(0f)]
        [SerializeField] float chargeGlowBrightness = 6f;

        [Header("Positioning thrusters")]
        [Tooltip("The change of speed along the Dart's top or underside, in Dart lengths per second, that fires the "
            + "thrusters at full as it comes at once. A steady acceleration of this much per burst length fires them "
            + "at full too.")]
        [Min(0.01f)]
        [SerializeField] float thrusterLiftAtFull = 4f;

        [Tooltip("The change of roll rate, in degrees per second, that fires the wing thrusters at full as it comes at "
            + "once.")]
        [Min(0.01f)]
        [SerializeField] float thrusterRollAtFull = 900f;

        [Tooltip("The change of pitch rate, in degrees per second, that fires the thrusters at full as it comes at once.")]
        [Min(0.01f)]
        [SerializeField] float thrusterPitchAtFull = 400f;

        [Tooltip("How long a burst lasts: a change of motion fires the thrusters at once, and they fade to about a "
            + "third in this many seconds.")]
        [Min(0.01f)]
        [SerializeField] float thrusterBurstSeconds = 0.08f;

        [Tooltip("How far a jet reaches at full, in Dart lengths.")]
        [Min(0f)]
        [SerializeField] float jetReach = 0.06f;

        [Tooltip("How bright a jet burns at full.")]
        [Min(0f)]
        [SerializeField] float jetBrightness = 3f;

        [Tooltip("How bright the light rings glow at rest, as a share of their material's own glow.")]
        [Min(0f)]
        [SerializeField] float ringGlowAtRest = 1f;

        [Tooltip("How bright a light ring burns, in the owner's color, while its side fires at full.")]
        [Min(0f)]
        [SerializeField] float ringGlowAtFull = 6f;

        [Tooltip("How bright the vanes glow at rest, in the owner's color.")]
        [Min(0f)]
        [SerializeField] float vaneGlowAtRest;

        [Tooltip("How bright the vanes glow, in the owner's color, while their side fires at full.")]
        [Min(0f)]
        [SerializeField] float vaneGlowAtFull = 3f;

        [Header("Exhaust")]
        [Tooltip("Hot streaks a positioning thruster's jet throws out a second while it fires at full; fewer as it "
            + "fires less.")]
        [Min(0f)]
        [SerializeField] float jetStreaksPerSecond = 900f;

        [Tooltip("Hot streaks a jet throws out at once as it lights.")]
        [Min(0)]
        [SerializeField] int jetStreaksAtLighting = 12;

        [Tooltip("How hard a jet must fire, from 0 to 1, to throw streaks: the faint tail of a burst throws none.")]
        [Range(0f, 1f)]
        [SerializeField] float jetStreaksFrom = 0.08f;

        [Tooltip("How hard a jet must fire, from 0 to 1, to light: rising past it throws the lighting "
            + "streaks.")]
        [Range(0f, 1f)]
        [SerializeField] float jetLightsAt = 0.15f;

        [Tooltip("How fast a jet's streaks leave the port, slowest and fastest, in Dart lengths per second.")]
        [SerializeField] Vector2 jetStreakSpeed = new Vector2(2.5f, 4.5f);

        [Tooltip("How long a jet's streaks last, shortest and longest, in seconds.")]
        [SerializeField] Vector2 jetStreakSeconds = new Vector2(0.04f, 0.08f);

        [Tooltip("How thick a jet's streaks leave, thinnest and thickest, in Dart lengths; they thin out as they go.")]
        [SerializeField] Vector2 jetStreakSize = new Vector2(0.009f, 0.014f);

        [Tooltip("How far a jet's streaks spread from its axis, in degrees.")]
        [Range(0f, 45f)]
        [SerializeField] float jetSpread = 7f;

        [Tooltip("How long a jet's streak is drawn for its speed: its speed times this many seconds.")]
        [Min(0f)]
        [SerializeField] float jetStreakStretch = 0.022f;

        [Tooltip("How bright a jet's streaks burn: white-hot as they leave, turning to the owner's color.")]
        [Min(0f)]
        [SerializeField] float jetStreakBrightness = 2.2f;

        [Tooltip("How much of the Dart's own motion a jet's streaks keep: the less, the more they trail.")]
        [Range(0f, 1f)]
        [SerializeField] float jetKeepsMotion = 0.5f;

        [Tooltip("How fast a jet's streaks drift back along the Dart, in Dart lengths per second.")]
        [Min(0f)]
        [SerializeField] float jetDrift = 1.5f;

        [Tooltip("Hot sparks the main engine throws out a second while it pushes; fewer as its flame is shorter.")]
        [Min(0f)]
        [SerializeField] float sparksPerSecond = 260f;

        [Tooltip("Sparks the engine throws out at once as it is opened from nothing to full.")]
        [Min(0)]
        [SerializeField] int sparksAtIgnition = 70;

        [Tooltip("How fast the engine's sparks leave the nozzle, slowest and fastest, in Dart lengths per second.")]
        [SerializeField] Vector2 sparkSpeed = new Vector2(5f, 10f);

        [Tooltip("How long the engine's sparks last while it pushes, shortest and longest, in seconds; less as its "
            + "flame is shorter.")]
        [SerializeField] Vector2 sparkSeconds = new Vector2(0.08f, 0.2f);

        [Tooltip("How thick the engine's sparks leave, thinnest and thickest, in Dart lengths; they thin out as they go.")]
        [SerializeField] Vector2 sparkSize = new Vector2(0.004f, 0.009f);

        [Tooltip("How far the engine's sparks spread from its axis, in degrees.")]
        [Range(0f, 45f)]
        [SerializeField] float sparkSpread = 6f;

        [Tooltip("How long the engine's spark is drawn for its speed: its speed times this many seconds.")]
        [Min(0f)]
        [SerializeField] float sparkStretch = 0.02f;

        [Tooltip("How bright the engine's sparks burn: white-hot as they leave, turning to the owner's color.")]
        [Min(0f)]
        [SerializeField] float sparkBrightness = 2.4f;

        [Tooltip("How much of the Dart's own motion the engine's sparks and motes keep: the less, the more they trail "
            + "behind a Dart that moves.")]
        [Range(0f, 1f)]
        [SerializeField] float sparksKeepMotion = 0.3f;

        [Tooltip("Glowing motes the engine leaves behind a second while it pushes: they slow down, drift apart and wink "
            + "out.")]
        [Min(0f)]
        [SerializeField] float motesPerSecond = 90f;

        [Tooltip("How fast the motes leave, slowest and fastest, in Dart lengths per second.")]
        [SerializeField] Vector2 moteSpeed = new Vector2(1.6f, 4.2f);

        [Tooltip("How long the motes last, shortest and longest, in seconds.")]
        [SerializeField] Vector2 moteSeconds = new Vector2(0.25f, 0.6f);

        [Tooltip("How big the motes are, smallest and largest, in Dart lengths.")]
        [SerializeField] Vector2 moteSize = new Vector2(0.006f, 0.016f);

        [Tooltip("How bright the motes glow.")]
        [Min(0f)]
        [SerializeField] float moteBrightness = 2.2f;

        public GameObject CloseUpModel => closeUpModel;

        public Mesh BattlefieldModel => battlefieldModel;

        public Material Hull => hull;

        public Material SensorEye => sensorEye;

        public Material EngineGlow => engineGlow;

        public Material ChargeGlow => chargeGlow;

        public Material Plume => plume;

        public Material EngineFlame => engineFlame;

        public Material ThrusterGlowTop => thrusterGlowTop;

        public Material ThrusterGlowUnder => thrusterGlowUnder;

        public Material ThrusterVanesTop => thrusterVanesTop;

        public Material ThrusterVanesUnder => thrusterVanesUnder;

        public Material Exhaust => exhaust;

        public float EngineEaseSeconds => engineEaseSeconds;

        public float PulseRate => pulseRate;

        public float PuffInterval => puffInterval;

        public float PuffSeconds => puffSeconds;

        public float PuffLength => puffLength;

        public float PuffBrightness => puffBrightness;

        public float KickStretch => kickStretch;

        public float KickBrightness => kickBrightness;

        public float KickSeconds => kickSeconds;

        public float WaveSpeed => waveSpeed;

        public float BellHeatSeconds => bellHeatSeconds;

        public float BellCoolSeconds => bellCoolSeconds;

        public float ThroatGlow => throatGlow;

        public float GasSpeed => gasSpeed;

        public float LeanSeconds => leanSeconds;

        public float EngineLight => engineLight;

        public float EngineLightReach => engineLightReach;

        public float EngineLightBack => engineLightBack;

        public float EngineLightFlicker => engineLightFlicker;

        public float LargestBank => largestBank;

        public float BankEaseSeconds => bankEaseSeconds;

        public Color ChargeGlowColor => chargeGlowColor;

        public float ChargeGlowBrightness => chargeGlowBrightness;

        public float ThrusterLiftAtFull => thrusterLiftAtFull;

        public float ThrusterRollAtFull => thrusterRollAtFull;

        public float ThrusterPitchAtFull => thrusterPitchAtFull;

        public float ThrusterBurstSeconds => thrusterBurstSeconds;

        public float JetReach => jetReach;

        public float JetBrightness => jetBrightness;

        public float RingGlowAtRest => ringGlowAtRest;

        public float RingGlowAtFull => ringGlowAtFull;

        public float VaneGlowAtRest => vaneGlowAtRest;

        public float VaneGlowAtFull => vaneGlowAtFull;

        public float JetStreaksPerSecond => jetStreaksPerSecond;

        public int JetStreaksAtLighting => jetStreaksAtLighting;

        public float JetStreaksFrom => jetStreaksFrom;

        public float JetLightsAt => jetLightsAt;

        public Vector2 JetStreakSpeed => jetStreakSpeed;

        public Vector2 JetStreakSeconds => jetStreakSeconds;

        public Vector2 JetStreakSize => jetStreakSize;

        public float JetSpread => jetSpread;

        public float JetStreakStretch => jetStreakStretch;

        public float JetStreakBrightness => jetStreakBrightness;

        public float JetKeepsMotion => jetKeepsMotion;

        public float JetDrift => jetDrift;

        public float SparksPerSecond => sparksPerSecond;

        public int SparksAtIgnition => sparksAtIgnition;

        public Vector2 SparkSpeed => sparkSpeed;

        public Vector2 SparkSeconds => sparkSeconds;

        public Vector2 SparkSize => sparkSize;

        public float SparkSpread => sparkSpread;

        public float SparkStretch => sparkStretch;

        public float SparkBrightness => sparkBrightness;

        public float SparksKeepMotion => sparksKeepMotion;

        public float MotesPerSecond => motesPerSecond;

        public Vector2 MoteSpeed => moteSpeed;

        public Vector2 MoteSeconds => moteSeconds;

        public Vector2 MoteSize => moteSize;

        public float MoteBrightness => moteBrightness;

        /// <summary>
        /// The hull's paint for an owner shown in <paramref name="color"/>: the shade chosen for a player's
        /// palette color, or for any other color a deeper shade of it (<see cref="PaintShade"/>).
        /// </summary>
        public Color PaintFor(Color color)
        {
            foreach (DartPaintShade shade in paintShades)
            {
                if (shade != null && Same(Palette.OwnColor(shade.Owner), color)) return shade.Paint;
            }

            (double red, double green, double blue) = PaintShade.Deepen(color.r, color.g, color.b);
            return new Color((float)red, (float)green, (float)blue, 1f);
        }

        // As the Showcase's swatches match a color to the palette's: within what an 8-bit color can show.
        static bool Same(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) < 0.002f && Mathf.Abs(a.g - b.g) < 0.002f && Mathf.Abs(a.b - b.b) < 0.002f;
        }

        static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
        }

        /// <summary>How the engine looks in <paramref name="state"/>.</summary>
        public DartEngineLook Engine(EngineState state)
        {
            switch (state)
            {
                case EngineState.Pushing: return pushing;
                case EngineState.HoldingStill: return holdingStill;
                case EngineState.Braking: return braking;
                default: return cruising;
            }
        }

        /// <summary>How many muzzle points the look provides.</summary>
        public int MuzzleCount => MuzzleNames.Length;

        /// <summary>
        /// Where the gun at <paramref name="index"/> fires from and which way, in the Dart's own space as the
        /// close-up model lies level (one unit long, nose along +X, top toward the camera), or false when the
        /// close-up model lacks that point.
        /// </summary>
        public bool TryGetMuzzle(int index, out Vector3 position, out Vector3 direction)
        {
            position = Vector3.zero;
            direction = Vector3.right;
            DartCloseUp model = closeUpModel != null ? closeUpModel.GetComponent<DartCloseUp>() : null;
            return model != null && model.TryGetLevelMuzzle(index, out position, out direction);
        }
    }
}
