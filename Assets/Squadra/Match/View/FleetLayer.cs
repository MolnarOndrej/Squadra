using System.Collections.Generic;
using Squadra.Simulation;
using Squadra.Visuals;
using TMPro;
using UnityEngine;
using Point = System.Numerics.Vector2;

namespace Squadra
{
    /// <summary>
    /// Draws every Dart in the scene: fleets orbiting their worlds, fleets in transit, the two sides of a
    /// battle with their shots and explosions, and sparks. What is drawn is presentation
    /// only. Counts and casualties come from the match, and large fleets are shown in aggregate: a Dart
    /// drawn, a shot or an explosion stands for several Darts there, up to the limits of
    /// <see cref="DartDisplay"/>. A Dart drawn keeps its place on screen when its fleet arrives, goes
    /// into battle or returns to orbit; it moves and turns to its new place instead of being replaced.
    ///
    /// This component keeps the dots of every world and of every fleet in transit, hands them from
    /// one to the other and decides when a battle fires and sounds. Where a dot belongs in an orbit
    /// or a front is worked out by <see cref="DartFormations"/>. In a battle, and on the way into one or out
    /// of it, a <see cref="DartSortie"/> decides where each dot flies and a <see cref="DartPilot"/> flies it. A
    /// fleet in transit is drawn as a <see cref="DartSwarm"/>, which the sandbox draws its samples with too;
    /// shots, explosions and sparks live in <see cref="DartEffects"/>. Garrisons and transits stay together
    /// here because a dot passes between them without leaving the screen.
    ///
    /// How the Darts look comes from the shared <see cref="FleetStyle"/>; how many are drawn for a
    /// fleet and how fast they orbit comes from
    /// <see cref="DartDisplay"/>. The Darts' bodies are drawn by a <see cref="DartPlanes"/> on a child made
    /// when the match is bound, with the style's mesh and material. Shots and sparks share this object's
    /// renderer, just in front of the bodies.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class FleetLayer : MonoBehaviour
    {
        [Tooltip("How the Darts look. Shared with every mission.")]
        [SerializeField] FleetStyle style;
        [Tooltip("Inactive template cloned for the Dart count that travels with each fleet.")]
        [SerializeField] TextMeshPro fleetLabelTemplate;

        [Header("Battle")]
        [Tooltip("Seconds before a hostile fleet arrives that the defenders start gathering to face it. "
            + "Only what is drawn: the defenders can still be ordered away.")]
        [SerializeField] float gatherSeconds = 2.6f;
        [Tooltip("Seconds a dot takes to settle into the plane of an orbit, or out of it. Into a new lane it takes twice as long.")]
        [SerializeField] float settleSeconds = 0.32f;
        [Tooltip("Most shots drawn per second at one battle, however large the fleets.")]
        [SerializeField] float maxShotsPerSecond = 24f;
        [Tooltip("Most shot sounds per second at one battle.")]
        [SerializeField] float maxShotSounds = 8f;
        [Tooltip("Most explosion sounds per second at one battle.")]
        [SerializeField] float maxBlastSounds = 5f;

        // How long Darts on their way into an orbit keep clear of each other.
        const float JoiningSeconds = 3f;

        const float MostBank = 32f;

        // A fleet that lands parts in front of the world. The places from here on back round the orbit, up to the
        // other limit, are for those who fly round the other side. In degrees.
        const float Parting = -45f;
        const float FurthestBack = 200f;

        /// <summary>One Dart drawn at a world, placed by angle and distance around it in the plane of its orbit.</summary>
        sealed class Dot
        {
            public int Lane;          // the lane it orbits in, below zero while it has none
            public float Home;        // its place in the lane: an angle that turns with it
            public float Along;       // how far it keeps from an even spacing, along the lane and across it
            public float Across;
            public OrbitPace Pace;
            public float Settled;     // 1 once it is at home in orbit and only corrects itself now and then
            public Vector2 Sway;      // how far such a correction moves it on the map
            public bool Fresh;        // new here: it appears right in its place
            public float Angle;
            public float Radius;
            public float AngleSpeed;
            public float RadiusSpeed;
            public DartCarry Carry;   // what is left of the way it flew before it joined the orbit
            public float Carried;     // for how long it has been joining it
            public bool Carrying;
            public float LaidBefore;
            public float Bank;
            public float Laid;        // 1 in the plane of the orbit, 0 flat on the map as in battle and in transit
            public float LaidSpeed;
            public float Heading;     // the way it faces on the map, in radians
            public float HeadingSpeed;
            public float Wanted;
            public float Shown;       // 1 is fully drawn; below zero it has yet to appear
            public float Phase;
            public float Often;       // how many times a second it corrects itself in orbit
            public float Side;        // the way it rolls then, and the way it lifts
            public float Lift;
            public Vector2 Position;  // where it was last drawn
            public Vector2 Velocity;  // and how fast it moved there
            public Vector2 Separation;
            public Vector2 Giving;    // how fast it gives way in orbit
            public bool Low;
            public bool Behind;       // beyond its world, which hides it
            public float Heat;
            public int Id;
            public DartGuns Guns;
            public Vector2 Previous;
            public float Roll;
            public Quaternion Pose(in WorldOrbit orbit)
            {
                Quaternion pose = DartFormations.Pose(orbit, Heading, Laid);
                if (Roll != 0f) pose *= Quaternion.AngleAxis(Roll, Vector3.right);
                return pose;
            }

            public DartThrust Thrust;

            public bool Flying;       // off to a battle or in one, on its own way instead of in a lane
            public bool Posted;
            public float Late;        // the part of this frame it still flew with its fleet
            public float Eager;       // how long into a battle it holds back at first
            public DartPilot Pilot;
            public DartSortie Sortie;
            public Vector2 Push;      // away from those too close
            public Dot Foe;
            public int FoeId;
            public int Wing;          // those who fly together share it
            public int Seat;          // its place in the wing
            public bool Leads;
            public Dot Leader;
            public int LeaderId;
            public Color Tint;      // kept by a dot that is fading out
        }

        /// <summary>The dots at one world: its stationed fleet and, during a battle, the force that arrived.</summary>
        sealed class Garrison
        {
            public List<Dot> Stationed = new List<Dot>();
            public List<Dot> Arriving = new List<Dot>();
            public readonly List<Dot> Leaving = new List<Dot>();
            public Faction ArrivingFaction;
            public int Defenders;
            public float Clearance;
            public float Fought;          // for how long there has been a battle
            public float FrontAngle;      // where the two fronts meet, seen from the world
            public float Returning;
            public float Apart;           // how firmly Darts coming in keep clear of each other; eased
            public bool Formed;
            public bool Rerank;
            public int Lanes;             // how many lanes the stationed fleet is parked in
            public float CountBelow;      // how far below the world its count is shown; eased
            public float ApproachIn;      // seconds until a hostile fleet is here that the defenders gather for
            public float ApproachAngle;
            public Dot Charging;
            public bool FromStationed;

            public void CancelCharge()
            {
                if (Charging != null) Charging.Guns.Cancel();
                Charging = null;
            }

            public float ShotIn;
            public float ShotSoundIn;
            public float BlastSoundIn;
            public float StationedFlashIn;
            public float ArrivingFlashIn;
        }

        sealed class Transit
        {
            public Fleet Fleet;
            public DartSwarm Swarm;
            public TextMeshPro Label;
        }

        readonly Dictionary<int, Transit> transits = new Dictionary<int, Transit>();
        readonly Stack<TextMeshPro> labelPool = new Stack<TextMeshPro>();
        readonly Stack<Dot> dotPool = new Stack<Dot>(2 * DartDisplay.MostDotsAllowed);
        readonly DartRanks ranks = new DartRanks();
        readonly DartContacts contacts = new DartContacts();
        readonly OrbitRing ring = new OrbitRing(DartDisplay.MostDotsAllowed);
        readonly OrbitLane[] lanes = new OrbitLane[DartFormations.MostLanes];
        readonly int[] room = new int[DartFormations.MostLanes];
        readonly DartEffects effects = new DartEffects();

        DotBatch batch;
        DartPlanes bodies;
        Match match;
        IReadOnlyList<WorldView> worlds;
        DartDisplay display;
        float orbitShift;
        float elapsed;
        string reportedProblem;

        internal string DartProblem() => style != null ? style.DartProblem() : "The fleet layer has no fleet style.";
        SoundLayer sounds;
        Garrison[] garrisons;
        int paintedPalette;
        int lastId;

        /// <summary>Dots drawn for the fleet stationed at a world right now, the ones fading out aside.</summary>
        public int StationedDots(int world) => garrisons[world].Stationed.Count;

        /// <summary>Dots drawn for the force that arrived at a world and is fighting there.</summary>
        public int ArrivingDots(int world) => garrisons[world].Arriving.Count;

        /// <summary>Shots in flight across all battles.</summary>
        public int ShotsInFlight => effects.Bolts.ShotsInFlight;

        /// <summary>Sparks alive right now: explosions, landings and captures.</summary>
        public int SparkCount => effects.SparkCount;

        /// <summary>
        /// Starts drawing a match, in place of any match drawn before. Leave <paramref name="dartDisplay"/>
        /// out for the game's own Dart behavior; a sandbox may pass other values. A match can be bound with
        /// fleets already on their way and battles already being fought, as a sandbox starts: the fleets are
        /// shown where they are, and the two fronts of each battle stand formed up where
        /// <paramref name="battleFronts"/> says, in radians by world (0, to the right, when it says nothing).
        /// </summary>
        public void Bind(Match boundMatch, IReadOnlyList<WorldView> boundWorlds, SoundLayer battleSounds = null,
            DartDisplay dartDisplay = null, IReadOnlyList<float> battleFronts = null)
        {
            Unbind();
            match = null;
            string problem = DartProblem();
            if (problem != null)
            {
                if (problem != reportedProblem) Debug.LogError("Squadra: " + problem, this);
                reportedProblem = problem;
                bodies?.Clear();
                if (batch != null)
                {
                    batch.Begin();
                    batch.End();
                }
                return;
            }

            reportedProblem = null;
            effects.Bolts.Configure(style.Look);
            ranks.Prepare();
            contacts.Prepare();
            match = boundMatch;
            worlds = boundWorlds;
            display = dartDisplay ?? DartDisplay.Default;
            elapsed = orbitShift = 0f;
            sounds = battleSounds;

            garrisons = new Garrison[worlds.Count];
            for (int n = 0; n < garrisons.Length; n++)
            {
                var garrison = new Garrison();
                garrisons[n] = garrison;
                Node node = match.Nodes[n];
                garrison.Defenders = DartFormations.StationedDots(node.Darts, display);
                Battle battle = node.Battle;
                if (battle != null)
                {
                    garrison.ArrivingFaction = battle.Arriving;
                    garrison.FrontAngle = battleFronts != null && n < battleFronts.Count ? battleFronts[n] : 0f;
                    garrison.Formed = true;
                    garrison.Rerank = true; // everyone has yet to take off
                    garrison.ShotIn = 0.25f;
                }

                // The starting fleets are simply there: nothing fades in, and a battle is already formed up.
                AddStartingDots(garrison, n, garrison.Stationed, node.Darts, battle != null, true);
                if (battle != null) AddStartingDots(garrison, n, garrison.Arriving, battle.ArrivingDarts, true, false);
            }

            if (batch == null) batch = new DotBatch(GetComponent<MeshFilter>(), DartEffects.QuadCapacity);
            if (bodies == null)
            {
                var own = GetComponent<MeshRenderer>();
                bodies = new DartPlanes(transform, own.sortingOrder - 1, own.sortingLayerID);
            }

            ReserveBodies();
            paintedPalette = Palette.Version;
            foreach (Fleet fleet in match.Fleets)
                BeginTransit(fleet);
        }

        void AddStartingDots(Garrison garrison, int world, List<Dot> dots, int darts, bool formed, bool stationed)
        {
            int count = DartFormations.StationedDots(darts, display);
            for (int i = 0; i < count; i++)
            {
                Dot dot = RentDot();
                if (stationed && !formed)
                {
                    garrison.Lanes = DartFormations.Lanes(count);
                    DartFormations.StartingPlace(i, count, out dot.Lane, out int place);
                    OrbitLane lane = LaneOf(worlds[world], dot.Lane, count, 0f);
                    dot.Home = DartFormations.StartingAngle(lane, dot.Lane, place, count, out dot.Along, out dot.Across)
                        + lane.Spread * dot.Along;
                    dot.Angle = dot.Home;
                    Park(dot, lane, count);
                    Settle(dot, worlds[world], stationed, false);
                }
                else StandIn(garrison, dot, worlds[world], i, count, stationed);
                dot.Shown = 1f;
                dots.Add(dot);
            }
        }

        OrbitLane LaneOf(WorldView world, int number, int count, float time)
        {
            return DartFormations.Lane(world, number, count, time, time * display.OrbitSpeed + orbitShift,
                display.OrbitSpeed, style);
        }

        // Has a new dot fly along in its lane already, at the angle it was given.
        static void Park(Dot dot, in OrbitLane lane, int count)
        {
            dot.Radius = DartFormations.LaneRadius(lane, dot.Lane, count, dot.Angle, dot.Across);
            dot.AngleSpeed = lane.Speed;
            dot.Low = lane.Low;
            dot.Settled = 1f;
        }

        // Stands a new dot in the formation of its side.
        void StandIn(Garrison garrison, Dot dot, WorldView world, int index, int count, bool stationed)
        {
            DartFormations.FormationPlace(world, index, count, garrison.Defenders, garrison.FrontAngle, stationed, style,
                out dot.Angle, out dot.Radius, out dot.Low);
            Settle(dot, world, stationed, true);
        }

        // Stands a new dot at the place it was just given, in orbit or in a formation.
        static void Settle(Dot dot, WorldView world, bool stationed, bool formed)
        {
            WorldOrbit orbit = world.Orbit;
            dot.Laid = formed ? 0f : 1f;
            dot.Heading = orbit.Heading(DartFormations.Heading(dot.Angle, stationed, formed ? 1f : 0f, dot.AngleSpeed), dot.Laid);
            Vector2 place = DartFormations.Polar(dot.Angle, dot.Radius);
            dot.Position = world.Position + DartFormations.Seen(orbit, place, dot.Laid);
            dot.Behind = DartFormations.Behind(orbit, place, dot.Laid);
        }

        // Puts away everything drawn for the match bound before: its fleets in transit, its dots, shots
        // and sparks. Nothing of it fades out; the new battlefield takes its place at once.
        void Unbind()
        {
            foreach (Transit transit in transits.Values)
            {
                transit.Label.gameObject.SetActive(false);
                labelPool.Push(transit.Label);
            }

            transits.Clear();
            if (garrisons != null)
            {
                foreach (Garrison garrison in garrisons)
                {
                    foreach (Dot dot in garrison.Stationed) Return(dot);
                    foreach (Dot dot in garrison.Arriving) Return(dot);
                    foreach (Dot dot in garrison.Leaving) Return(dot);
                }
            }

            garrisons = null;
            effects.Clear();
        }

        /// <summary>
        /// Draws the Darts by other values from now on, as the sandbox tuning does: the dots at a world
        /// follow at once, a fleet already in transit keeps the dots it set out with.
        /// </summary>
        public void SetDisplay(DartDisplay dartDisplay)
        {
            UseDisplay(dartDisplay);
        }

        void UseDisplay(DartDisplay dartDisplay)
        {
            DartDisplay next = dartDisplay ?? DartDisplay.Default;

            // A new orbit speed carries on from where every Dart is now. Without the shift, the orbit would
            // jump to where the new speed would have put it by now, and the dots would swing back to it.
            if (display != null && next.OrbitSpeed != display.OrbitSpeed)
            {
                orbitShift += elapsed * (display.OrbitSpeed - next.OrbitSpeed);
                if (garrisons != null)
                {
                    foreach (Garrison garrison in garrisons) garrison.Rerank = true;
                }
            }
            display = next;
            if (match != null) ReserveBodies();
        }

        // Budget both sides at each world and the actual swarms already moving.
        // Their display limit may differ from the current Sandbox override.
        void ReserveBodies()
        {
            int count = 2 * worlds.Count * display.MostStationedDots;
            foreach (Transit transit in transits.Values) count += transit.Swarm.Count;
            bodies.Reserve(style.Look, count);
        }

        void OnDestroy()
        {
            ranks.Dispose();
            contacts.Dispose();
            batch?.Dispose();
            bodies?.Dispose();
        }

        // ------------------------------------------------------------------ transit

        // A placed Sandbox fleet has no departure. Only an order takes the actual
        // ships off their orbits, including defenders already gathering for a fight.
        public void BeginTransit(Fleet fleet) => BeginTransit(fleet, false);

        internal void Launch(Fleet fleet) => BeginTransit(fleet, true);

        void BeginTransit(Fleet fleet, bool launch)
        {
            if (match == null) return;
            int dots = DartFormations.TravellingDots(fleet.Darts, display);
            var transit = new Transit
            {
                Fleet = fleet,
                Swarm = new DartSwarm(fleet, dots, worlds[fleet.SourceId], worlds[fleet.TargetId],
                    WorldState.Of(match.Nodes[fleet.TargetId]), display, style, launch),
                Label = RentLabel(fleet),
            };
            transits[fleet.Id] = transit;
            ReserveBodies();
            if (!launch) return;

            List<Dot> source = garrisons[fleet.SourceId].Stationed;
            DartSwarm swarm = transit.Swarm;
            int moving = Mathf.Min(source.Count, dots);
            for (int i = 0; i < moving; i++)
            {
                Dot dot = source[i];
                LetGo(dot, worlds[fleet.SourceId]);
                ranks.Start(i, dot.Angle, dot.Radius, dot.Low);
                // Every Dart takes a place on its own side of the formation, so that their ways cross little.
                Vector2 slot = swarm.Slot(i);
                ranks.Target(i, Mathf.Atan2(slot.y, slot.x), slot.magnitude, swarm.Lower(i));
            }
            ranks.Assign(moving);
            for (int i = 0; i < moving; i++)
            {
                Dot dot = source[i];
                swarm.Depart(ranks.Slot(i), Underway(dot), dot.Heat, dot.Shown, dot.Low);
            }
            // Different display limits can split one representative into several or merge some.
            for (int i = moving; i < dots; i++)
            {
                if (moving == 0)
                {
                    float course = Mathf.Atan2(swarm.Direction.y, swarm.Direction.x);
                    var here = new OrbitingDart { Angle = course, Radius = worlds[fleet.SourceId].OrbitRadius, Heading = course };
                    swarm.Depart(i, here, 0f, 0f, swarm.Lower(i));
                }
                else
                {
                    Dot dot = source[i % moving];
                    swarm.Depart(i, Underway(dot), dot.Heat, 0f, dot.Low);
                }
            }
            Retire(garrisons[fleet.SourceId], source, moving, Palette.Of(fleet.Faction));
            Drop(source, 0);
            swarm.Place(fleet, WorldState.Of(match.Nodes[fleet.TargetId]), display, style);
        }

        static OrbitingDart Underway(Dot dot)
        {
            return new OrbitingDart
            {
                Angle = dot.Angle,
                Radius = dot.Radius,
                Speed = dot.AngleSpeed,
                Laid = dot.Laid,
                Heading = dot.Heading,
                Roll = dot.Roll,
                Sway = new Point(dot.Sway.x, dot.Sway.y),
                Free = dot.Flying && dot.Sortie.Phase != SortiePhase.Circle,
                Position = dot.Pilot.Position,
                Velocity = dot.Pilot.Velocity,
                Beyond = dot.Behind
            };
        }

        /// <summary>
        /// Takes a fleet that has reached its world out of transit. Its dots become part of what is stationed
        /// there, or of the force attacking it, and move on from where they are, as fast as they are.
        /// </summary>
        public void Arrive(ArrivalReport report)
        {
            if (!transits.TryGetValue(report.FleetId, out Transit transit)) return;

            transits.Remove(report.FleetId);
            Garrison garrison = garrisons[report.NodeId];
            WorldView world = worlds[report.NodeId];

            List<Dot> side = garrison.Stationed;
            if (report.Outcome == ArrivalOutcome.BattleStarted)
            {
                // The fronts meet where the attackers came in.
                Retire(garrison, garrison.Arriving, 0, Palette.Of(garrison.ArrivingFaction));
                garrison.ArrivingFaction = report.Arriving;
                garrison.FrontAngle = Mathf.Atan2(-transit.Swarm.Direction.y, -transit.Swarm.Direction.x);
                garrison.ShotIn = 0.05f;
                side = garrison.Arriving;
            }
            else if (report.Outcome == ArrivalOutcome.BattleJoined && report.Arriving == garrison.ArrivingFaction)
            {
                side = garrison.Arriving;
            }

            // This frame still has them fly the rest of the way.
            float late = Mathf.Clamp((float)(transit.Fleet.Duration - transit.Swarm.Placed), 0f, 0.1f);
            transit.Swarm.Place(transit.Fleet, WorldState.Of(match.Nodes[report.NodeId]), display, style);
            for (int i = 0; i < transit.Swarm.Count; i++)
            {
                Vector2 position = transit.Swarm.Position(i);
                Dot dot = RentDot();
                dot.Velocity = transit.Swarm.Velocity(i);
                Follow(dot, position - world.Position, dot.Velocity);
                dot.Carried = -late;
                dot.Late = late;
                dot.Heading = transit.Swarm.Heading(i);
                dot.Low = transit.Swarm.Lower(i);
                dot.Heat = transit.Swarm.Heat(i);
                dot.Shown = 1f;
                dot.Position = position;
                side.Add(dot);
            }

            garrison.Rerank = true;
            if (!report.EnteredBattle) garrison.Returning = JoiningSeconds;
            // Merge representatives before any casualty at this same instant. A surplus
            // from combining fleets must fade, never explode as an extra loss.
            Node node = match.Nodes[report.NodeId];
            int total = side == garrison.Arriving ? node.Battle.ArrivingDarts : node.Darts;
            Retire(garrison, side, DartFormations.StationedDots(total, display), Palette.Of(report.Arriving));

            transit.Label.gameObject.SetActive(false);
            labelPool.Push(transit.Label);
        }

        // Has a dot go on from a place in the plane of the orbit, by angle and distance.
        static void Follow(Dot dot, Vector2 place, Vector2 velocity)
        {
            dot.Angle = Mathf.Atan2(place.y, place.x);
            dot.Radius = Mathf.Max(place.magnitude, 1e-3f);
            dot.AngleSpeed = (place.x * velocity.y - place.y * velocity.x) / (dot.Radius * dot.Radius);
            dot.RadiusSpeed = Vector2.Dot(place, velocity) / dot.Radius;
        }

        // Ends a dot's way into its orbit early, where it is and as fast as it is.
        static void LetGo(Dot dot, WorldView world)
        {
            if (!dot.Carrying) return;
            dot.Carrying = false;
            WorldOrbit orbit = world.Orbit;
            Follow(dot, DartFormations.PlaceAt(orbit, dot.Position - dot.Sway - world.Position, dot.Laid) - dot.Separation,
                DartFormations.PlaceAt(orbit, dot.Velocity, dot.Laid));
        }

        TextMeshPro RentLabel(Fleet fleet)
        {
            TextMeshPro label = labelPool.Count > 0
                ? labelPool.Pop()
                : Instantiate(fleetLabelTemplate, transform);
            ShowCount(label, fleet.Faction, fleet.Darts);
            label.gameObject.SetActive(true);
            return label;
        }

        /// <summary>Writes the Dart count of a fleet in transit on its label, in its owner's color.</summary>
        internal static void ShowCount(TextMeshPro label, Faction faction, int darts)
        {
            label.SetText("{0}", darts);
            label.color = Palette.Bright(Palette.Of(faction), 0.35f);
        }

        // ------------------------------------------------------------------ battles

        /// <summary>
        /// Shows the casualties of one step of a battle. Each side loses dots until it has as many as
        /// its remaining Darts call for, each with an explosion; a fleet too large to lose a dot gets
        /// an explosion among its dots now and then instead.
        /// </summary>
        public void BattleCasualties(Battle battle, int pairs)
        {
            if (match == null || pairs <= 0) return;

            Garrison garrison = garrisons[battle.NodeId];
            LoseDots(garrison, garrison.Stationed, DartFormations.StationedDots(battle.StationedDarts, display),
                battle, true, ref garrison.StationedFlashIn);
            LoseDots(garrison, garrison.Arriving, DartFormations.StationedDots(battle.ArrivingDarts, display),
                battle, false, ref garrison.ArrivingFlashIn);
        }

        /// <summary>
        /// Ends the battle formations at a world. Whoever is left is the stationed fleet from now on and
        /// drifts back into orbit from where it fought.
        /// </summary>
        public void BattleEnded(BattleReport report)
        {
            if (match == null) return;
            Garrison garrison = garrisons[report.NodeId];
            garrison.CancelCharge();
            garrison.Rerank = true;
            if (report.Winner == report.Arriving && report.Winner != Faction.Neutral)
            {
                Retire(garrison, garrison.Stationed, 0, Palette.Of(report.Stationed));
                List<Dot> survivors = garrison.Arriving;
                garrison.Arriving = garrison.Stationed;
                garrison.Stationed = survivors;
            }
            else
            {
                Retire(garrison, garrison.Arriving, 0, Palette.Of(report.Arriving));
            }
        }

        void LoseDots(Garrison garrison, List<Dot> dots, int target, Battle battle, bool stationed, ref float flashIn)
        {
            float incoming = stationed ? -1f : 1f;
            if (dots.Count > target)
            {
                while (dots.Count > target)
                {
                    int index = Fallen(dots, stationed ? garrison.Arriving : garrison.Stationed, battle, stationed);
                    Dot dot = dots[index];
                    if (dot == garrison.Charging) garrison.CancelCharge();
                    Vector2 direction = effects.Bolts.LossDirection(dot.Id, DartFormations.Polar(dot.Angle, incoming));
                    effects.Explode(dot.Position, direction, true, style.DotRadius);
                    BlastSound(garrison, dot.Position);

                    // Reassign the remaining slots together after the whole casualty step.
                    garrison.Rerank = true;
                    dots[index] = dots[dots.Count - 1];
                    dots.RemoveAt(dots.Count - 1);
                    Return(dot);
                }
            }
            else if (dots.Count > 0 && flashIn <= 0f)
            {
                Dot dot = dots[Random.Range(0, dots.Count)];
                effects.Explode(dot.Position + Random.insideUnitCircle * 0.05f,
                    DartFormations.Polar(dot.Angle, incoming), false, style.DotRadius);
                BlastSound(garrison, dot.Position);
                flashIn = Random.Range(0.1f, 0.2f);
            }
        }

        // The match only says how many fall. Rather one that a bolt has just struck, or that has an enemy right on it,
        // and never one of those at the back while others fight.
        int Fallen(List<Dot> dots, List<Dot> foes, Battle battle, bool stationed)
        {
            int struck = effects.Bolts.LastStruck(battle, stationed);
            for (int k = 0; struck == 0 && k < 6 && foes.Count > 0; k++)
            {
                Dot foe = foes[Any(foes)];
                if (foe.Sortie.Bears && foe.Foe != null && foe.Foe.Id == foe.FoeId) struck = foe.FoeId;
            }
            for (int i = 0; struck != 0 && i < dots.Count; i++)
            {
                if (dots[i].Id == struck) return i;
            }

            int nearest = Any(dots);
            float least = float.PositiveInfinity;
            for (int k = 0; k < 16 && foes.Count > 0; k++)
            {
                int index = Any(dots);
                float apart = (foes[Any(foes)].Position - dots[index].Position).sqrMagnitude;
                if (apart >= least) continue;
                least = apart;
                nearest = index;
            }
            return nearest;
        }

        int Any(List<Dot> dots) => Mathf.Min(dots.Count - 1, (int)(Next() * dots.Count));

        void BlastSound(Garrison garrison, Vector2 position)
        {
            if (sounds == null || garrison.BlastSoundIn > 0f) return;

            sounds.DartDestroyed(position, Random.Range(0.65f, 1f));
            garrison.BlastSoundIn = Random.Range(0.8f, 1.3f) / Mathf.Max(0.5f, maxBlastSounds);
        }

        static Dot ChooseGun(Garrison garrison, out bool stationed)
        {
            stationed = Random.Range(0, garrison.Stationed.Count + garrison.Arriving.Count) < garrison.Stationed.Count;
            List<Dot> side = stationed ? garrison.Stationed : garrison.Arriving;
            int index = Random.Range(0, side.Count);
            for (int i = 0; i < side.Count; i++)
            {
                Dot dot = side[(index + i) % side.Count];
                if (dot.Shown > 0f && dot.Sortie.Bears && !dot.Behind) return dot;
            }
            return null;
        }

        // Shots go both ways across the gap while both sides have dots to fire and to be fired at. They
        // decide nothing: the match removes the Darts, a pair at a time.
        void Fight(Garrison garrison, Battle battle, WorldOrbit orbit, float deltaTime)
        {
            garrison.ShotSoundIn -= deltaTime;
            garrison.BlastSoundIn -= deltaTime;
            garrison.StationedFlashIn -= deltaTime;
            garrison.ArrivingFlashIn -= deltaTime;

            int stationed = garrison.Stationed.Count;
            int arriving = garrison.Arriving.Count;
            if (stationed == 0 || arriving == 0) return;

            if (garrison.Charging == null)
            {
                // Pick the first gun (or a replacement for a casualty) without advancing
                // the stream shared with formation motion, casualties and sound.
                Random.State state = Random.state;
                garrison.Charging = ChooseGun(garrison, out garrison.FromStationed);
                Random.state = state;
            }
            float rate = Mathf.Min(maxShotsPerSecond, 3f + 1.9f * Mathf.Sqrt(stationed + arriving));
            garrison.ShotIn -= deltaTime;
            for (int guard = 0; garrison.ShotIn <= 0f && guard < 8; guard++)
            {
                garrison.ShotIn += Random.Range(0.5f, 1.5f) / rate;

                // Use the ordinary shooter draw to reserve the next gun one interval early.
                Dot shooter = garrison.Charging;
                bool stationedGun = garrison.FromStationed;
                garrison.Charging = ChooseGun(garrison, out garrison.FromStationed);
                List<Dot> targets = stationedGun ? garrison.Arriving : garrison.Stationed;
                Vector2 sample = targets[Random.Range(0, targets.Count)].Position + Random.insideUnitCircle * 0.06f;
                if (shooter == null) continue;
                Vector2 from = shooter.Position;
                // The old random aim point now varies the distance a miss stays bright.
                // It can never turn the bolt or make it fade within the opposing ranks.
                float range = Vector2.Distance(from, sample);
                Vector2 forward = DartFormations.Polar(shooter.Heading, 1f);
                for (int i = 0; i < targets.Count; i++)
                    range = Mathf.Max(range, Vector2.Dot(targets[i].Position - from, forward));
                range += style.DartLength;
                effects.Bolts.Shoot(battle, stationedGun, from, shooter.Pose(orbit), Size(shooter), shooter.Guns.Barrel, range);
                shooter.Guns.Fire();

                if (sounds != null && garrison.ShotSoundIn <= 0f)
                {
                    sounds.Shot(from, Random.Range(0.55f, 0.95f));
                    garrison.ShotSoundIn = Random.Range(0.75f, 1.35f) / Mathf.Max(0.5f, maxShotSounds);
                }
            }

            if (garrison.ShotIn < 0f) garrison.ShotIn = 0f; // a long frame is not made up with a volley
            if (garrison.Charging != null) garrison.Charging.Guns.Prepare(garrison.ShotIn);
        }

        // ------------------------------------------------------------------ sparks

        /// <summary>Throws a ring of short-lived sparks outward from a circle around <paramref name="center"/>.</summary>
        public void Burst(Vector2 center, float spawnRadius, Color color, int count, float speed, float life = 0.55f)
        {
            if (match == null) return;
            effects.Burst(center, spawnRadius, color, count, speed, life, style.DotRadius);
        }

        // ------------------------------------------------------------------ drawing

        /// <summary>
        /// Moves and draws everything for one frame. With no time passing, as under the pause menu,
        /// the same picture is drawn again: no dot moves, no shot is fired and no spark ages. A count that
        /// changes with no time passing, as a sandbox edit while paused, is drawn at once: new dots stand in
        /// their places and surplus ones are gone, while every other dot stays where it was.
        /// </summary>
        public void Tick(float deltaTime)
        {
            if (match == null) return;

            elapsed += deltaTime;
            bool playing = match.Status == MatchStatus.InProgress;
            if (paintedPalette != Palette.Version) Repaint();
            batch.Begin();
            bodies.Begin(style);
            effects.Begin(deltaTime);
            FindApproaches();
            for (int n = 0; n < garrisons.Length; n++)
                DrawGarrison(n, elapsed, deltaTime, playing);
            DrawTransits();
            effects.Draw(batch, style.DotRadius);
            bodies.End();
            batch.End();
        }

        // The labels of fleets in transit keep the color they were given. When a sandbox shows a
        // player in another color, they are painted again.
        void Repaint()
        {
            paintedPalette = Palette.Version;
            foreach (Transit transit in transits.Values)
            {
                ShowCount(transit.Label, transit.Fleet.Faction, transit.Fleet.Darts);
            }
        }

        // Defenders turn toward a hostile fleet during the last part of its approach. It is read from
        // the match every frame, so a fleet that will find nobody there gathers nobody.
        void FindApproaches()
        {
            foreach (Garrison garrison in garrisons)
                garrison.ApproachIn = float.PositiveInfinity;

            foreach (Transit transit in transits.Values)
            {
                Fleet fleet = transit.Fleet;
                Node node = match.Nodes[fleet.TargetId];
                if (node.IsContested || node.Darts <= 0 || node.Occupant == fleet.Faction) continue;

                var left = (float)fleet.Remaining;
                Garrison garrison = garrisons[fleet.TargetId];
                if (left > gatherSeconds || left >= garrison.ApproachIn) continue;

                garrison.ApproachIn = left;
                garrison.ApproachAngle = Mathf.Atan2(-transit.Swarm.Direction.y, -transit.Swarm.Direction.x);
            }
        }

        void DrawGarrison(int n, float time, float deltaTime, bool playing)
        {
            Node node = match.Nodes[n];
            WorldView world = worlds[n];
            Garrison garrison = garrisons[n];
            Battle battle = node.Battle;
            bool fighting = battle != null;

            bool formed = fighting || garrison.ApproachIn < float.PositiveInfinity;
            if (formed && !fighting && garrison.FrontAngle != garrison.ApproachAngle)
            {
                garrison.FrontAngle = garrison.ApproachAngle;
                garrison.Rerank = true;
            }

            // The Sandbox can stage a fight directly without a fleet arrival.
            if (fighting) garrison.ArrivingFaction = battle.Arriving;
            Color stationedColor = Palette.Of(node.Occupant);
            Color arrivingColor = Palette.Of(garrison.ArrivingFaction);
            int stationedDots = DartFormations.StationedDots(node.Darts, display);
            int arrivingDots = fighting ? DartFormations.StationedDots(battle.ArrivingDarts, display) : 0;
            garrison.Rerank |= formed != garrison.Formed || stationedDots != garrison.Stationed.Count
                || arrivingDots != garrison.Arriving.Count;
            if (garrison.Formed && !formed) garrison.Returning = JoiningSeconds;
            garrison.Returning = Mathf.Max(0f, garrison.Returning - deltaTime);
            garrison.Apart = Mathf.MoveTowards(garrison.Apart, garrison.Returning > 0f ? 1f : 0f, deltaTime / 0.8f);
            garrison.Formed = formed;
            garrison.Defenders = stationedDots;
            garrison.Clearance = 0f;
            bool frozen = deltaTime <= 0f;
            Resize(garrison, garrison.Stationed, stationedDots, stationedColor, world, formed, true, frozen);
            Resize(garrison, garrison.Arriving, arrivingDots, arrivingColor, world, true, false, frozen);

            garrison.Fought = fighting ? garrison.Fought + deltaTime : 0f;
            if (formed) FlySide(garrison, garrison.Stationed, world, deltaTime, true, battle);
            else OrbitSide(garrison, garrison.Stationed, world, time, deltaTime);
            FlySide(garrison, garrison.Arriving, world, deltaTime, false, battle);
            garrison.Rerank = false;
            // The count gives way to a formation smoothly, and stands still over a fleet that comes and goes.
            garrison.CountBelow = frozen || garrison.CountBelow == 0f ? garrison.Clearance
                : Mathf.Lerp(garrison.Clearance, garrison.CountBelow, Mathf.Exp(-7f * deltaTime));
            world.PlaceCount(garrison.CountBelow);
            if (fighting && playing && deltaTime > 0f) Fight(garrison, battle, world.Orbit, deltaTime);
            if (!fighting || !playing) garrison.CancelCharge();

            if (world.GlobeRadius > 0f) bodies.HideBehind(world.Position, world.GlobeRadius);
            DrawSide(garrison.Stationed, world.Orbit, deltaTime, stationedColor.linear);
            DrawSide(garrison.Arriving, world.Orbit, deltaTime, arrivingColor.linear);
            DrawLeaving(garrison, world.Orbit, deltaTime);
        }

        // Brings a side to the number of dots its Darts call for. New dots appear in their places one
        // after another; surplus ones fade out. Dots destroyed in battle never get here: they explode.
        // Frozen, with no time to appear or fade in, new dots are drawn whole at once and surplus ones go.
        void Resize(Garrison garrison, List<Dot> dots, int target, Color color, WorldView world, bool formed,
            bool stationed, bool frozen)
        {
            if (dots.Count > target)
            {
                if (frozen)
                {
                    if (garrison.Charging != null && dots.IndexOf(garrison.Charging) >= target)
                        garrison.CancelCharge();
                    Drop(dots, target);
                }
                else Retire(garrison, dots, target, color);
                return;
            }

            for (int added = 0; dots.Count < target; added++)
            {
                Dot dot = RentDot();
                dots.Add(dot);
                dot.Shown = frozen ? 1f : -0.1f * added;
                if (!formed)
                {
                    dot.Fresh = true;
                    continue;
                }
                StandIn(garrison, dot, world, dots.Count - 1, target, stationed);
            }
        }

        void Retire(Garrison garrison, List<Dot> dots, int target, Color color)
        {
            Color tint = color.linear;
            for (int faded = 0; dots.Count > target; faded++)
            {
                Dot dot = dots[dots.Count - 1];
                dots.RemoveAt(dots.Count - 1);
                if (dot == garrison.Charging) garrison.CancelCharge();
                dot.Tint = tint;
                dot.Leads = false;
                dot.Thrust = default;
                dot.Shown = Mathf.Min(dot.Shown, 1f) + 0.03f * faded;
                garrison.Leaving.Add(dot);
            }
        }

        void Drop(List<Dot> dots, int target)
        {
            while (dots.Count > target)
            {
                Return(dots[dots.Count - 1]);
                dots.RemoveAt(dots.Count - 1);
            }
        }

        // Flies the parked fleet round its world.
        void OrbitSide(Garrison garrison, List<Dot> dots, WorldView world, float time, float deltaTime)
        {
            Vector2 center = world.Position;
            WorldOrbit orbit = world.Orbit;
            float outermost = 0f;
            for (int l = 0; l < DartFormations.Lanes(dots.Count); l++)
            {
                lanes[l] = LaneOf(world, l, dots.Count, time);
                if (lanes[l].Count > 0) outermost = Mathf.Max(outermost, lanes[l].Radius);
            }
            garrison.Clearance = Mathf.Max(garrison.Clearance,
                DartFormations.Clearance(orbit, new Vector2(outermost, 0f), 1f, true));
            if (garrison.Rerank) ShareLanes(garrison, dots, world, deltaTime);
            if (deltaTime <= 0f) return;

            float settle = 2f * settleSeconds;
            bool separate = garrison.Apart > 0f;
            float decay = Mathf.Exp(-10f * deltaTime);
            for (int i = 0; i < dots.Count; i++)
            {
                Dot dot = dots[i];
                if (dot.Flying && !HeadHome(dot, dots.Count, world, deltaTime))
                {
                    if (separate) contacts.Set(i, center + DartFormations.PlaceAt(orbit, dot.Position - center, dot.Laid), default, dot.Low);
                    continue;
                }
                float previous = dot.Angle;
                float bend = Bend(orbit, dot, out _);
                dot.Radius = Mathf.SmoothDamp(dot.Radius, Circle(dot, lanes[dot.Lane], dots.Count, deltaTime),
                    ref dot.RadiusSpeed, settle, Mathf.Infinity, deltaTime);
                Vector2 carried = default;
                float heading;
                if (dot.Carrying)
                {
                    carried = Join(dot, orbit, deltaTime, out heading);
                }
                else
                {
                    Lay(dot, 1f, settle, deltaTime);
                    // Turning with the path is not a turn to catch up with.
                    dot.Heading += dot.Angle - previous;
                    dot.Heading += Bend(orbit, dot, out heading) - bend;
                }
                dot.Previous = dot.Position;
                // Ships keep their distance in the plane they share, where neighbouring lanes
                // are as far apart in front of the world as beside it.
                dot.Separation *= decay;
                dot.Position = center + DartFormations.Polar(dot.Angle, dot.Radius) + carried + dot.Separation;
                Correct(dot, orbit, time, deltaTime);
                dot.Wanted = heading;
                if (separate) contacts.Set(i, dot.Position, dot.Separation, dot.Low);
                dot.Shown = Mathf.MoveTowards(dot.Shown, 1f, deltaTime * 7f);
            }

            // Coming into an orbit there is time to give way gently.
            float firmness = 8f * garrison.Apart;
            if (separate) contacts.Separate(dots.Count, style.DartLength, firmness, deltaTime);
            for (int i = 0; i < dots.Count; i++)
            {
                Dot dot = dots[i];
                if (dot.Flying)
                {
                    dot.Push = default;
                    if (!separate) continue;
                    contacts.Read(i, out _, out Vector2 shift);
                    dot.Push = Pushed(shift / (1f - Mathf.Exp(-firmness * deltaTime)));
                    continue;
                }
                dot.Heading = Mathf.SmoothDampAngle(dot.Heading * Mathf.Rad2Deg, dot.Wanted * Mathf.Rad2Deg,
                    ref dot.HeadingSpeed, settle, Mathf.Infinity, deltaTime) * Mathf.Deg2Rad;
                if (separate)
                {
                    // It starts to give way gradually, however suddenly another one is too close.
                    contacts.Read(i, out _, out Vector2 separation);
                    dot.Giving = Vector2.MoveTowards(dot.Giving, (separation - dot.Separation) / deltaTime, 8f * deltaTime);
                    dot.Position += dot.Giving * deltaTime;
                    dot.Separation += dot.Giving * deltaTime;
                }
                Show(dot, world, dot.Position - center, deltaTime);
                if (dot.Carrying) dot.Roll += dot.Bank;
            }
        }

        // How far ahead of its place, in radians, one that comes from there begins to swing round.
        const float NearPlace = 0.4f;

        // How hard those too close push a dot, from how far it would have to move to be clear of them.
        static Vector2 Pushed(Vector2 apart) => Vector2.ClampMagnitude(apart * 60f, 5f);

        // Flies a dot that fought, or came in against the others, on by itself until it goes round with them, and then
        // has it join its lane. True once it has.
        bool HeadHome(Dot dot, int count, WorldView world, float deltaTime)
        {
            OrbitLane lane = lanes[dot.Lane];
            float way = lane.Speed < 0f ? -1f : 1f;
            // Its place goes on round meanwhile.
            float turn = lane.Turn - lane.Speed * deltaTime;
            float ahead = dot.Pace.Ahead + Turn(dot.Pace.Ahead, way * (dot.Angle - turn - dot.Home));
            dot.Pace = new OrbitPace { Joining = true, Ahead = ahead };
            float clear = world.BodyRadius + 0.8f * style.DartLength;
            WorldOrbit orbit = world.Orbit;
            if (dot.Sortie.Ready)
            {
                // One that would vanish behind the world from in front of it flies on past the edge first.
                Vector2 at = dot.Position - world.Position;
                if (dot.Behind || at.sqrMagnitude > clear * clear
                    || !DartFormations.Behind(orbit, DartFormations.PlaceAt(orbit, at, dot.Laid), 1f))
                {
                    Curve(dot, lane, count, world);
                    return true;
                }
                dot.Sortie.Begin(SortiePhase.Home);
            }
            if (dot.Sortie.Phase == SortiePhase.Pass)
            {
                // Seen in front of the world, its lane is nearer to the middle than it flies. Otherwise it is beyond.
                Vector2 place = DartFormations.Polar(dot.Home + turn, lane.Radius);
                bool inward = !DartFormations.Behind(orbit, place, 1f)
                    && DartFormations.Seen(orbit, place, 1f).magnitude < dot.Pilot.Position.Length() - 0.4f;
                dot.Sortie.PassBy(dot.Pilot, clear + 0.1f + 0.12f * dot.Lane, way, ahead < NearPlace, inward, deltaTime);
            }
            else dot.Sortie.ComeHome(dot.Pilot, clear, lane.Radius, way, deltaTime);
            FlyFree(dot, world, clear, deltaTime);
            dot.Shown = Mathf.MoveTowards(dot.Shown, 1f, deltaTime * 7f);
            return false;
        }

        // Flies a dot the way it has decided to go, on the map instead of in the plane of the orbit.
        void FlyFree(Dot dot, WorldView world, float clear, float deltaTime)
        {
            WorldOrbit orbit = world.Orbit;
            dot.Pilot.Fly(dot.Sortie.Wanted, dot.Sortie.Face, ToPoint(dot.Push), deltaTime - dot.Late);
            dot.Late = 0f;
            dot.Previous = dot.Position;
            Vector2 place = ToVector(dot.Pilot.Position);
            if (dot.Sortie.Phase == SortiePhase.Circle)
            {
                Show(dot, world, place, deltaTime);
                Follow(dot, place, ToVector(dot.Pilot.Velocity));
                dot.Heading = orbit.Heading(dot.Pilot.Heading, dot.Laid);
            }
            else
            {
                // Only the hull still leans as it did in orbit. One from beyond the world comes out past its edge.
                Lay(dot, 0f, 1.5f * settleSeconds, deltaTime);
                dot.Position = world.Position + place;
                dot.Behind &= place.sqrMagnitude < clear * clear;
                dot.Velocity = ToVector(dot.Pilot.Velocity);
                Follow(dot, DartFormations.PlaceAt(orbit, place, dot.Laid), DartFormations.PlaceAt(orbit, dot.Velocity, dot.Laid));
                dot.Heading = dot.Pilot.Heading;
            }
            dot.HeadingSpeed = dot.Pilot.Turn * Mathf.Rad2Deg;
            dot.Roll = dot.Pilot.Roll;
            dot.Thrust = dot.Pilot.Thrust;
            dot.Heat = Mathf.Max(dot.Heat, dot.Pilot.Burn);
        }

        // Puts a dot where its place in the plane of the orbit is seen.
        static void Show(Dot dot, WorldView world, Vector2 place, float deltaTime)
        {
            WorldOrbit orbit = world.Orbit;
            dot.Position = world.Position + DartFormations.Seen(orbit, place, dot.Laid) + dot.Sway;
            dot.Behind = DartFormations.Behind(orbit, place, dot.Laid);
            dot.Velocity = Vector2.ClampMagnitude((dot.Position - dot.Previous) / deltaTime, 6f);
        }

        // Flies a side of a battle, or a fleet that gets ready for one, every Dart on its own way.
        void FlySide(Garrison garrison, List<Dot> dots, WorldView world, float deltaTime, bool stationed, Battle battle)
        {
            if (garrison.Rerank) Post(garrison, dots, world, stationed, battle != null);
            List<Dot> foes = stationed ? garrison.Arriving : garrison.Stationed;
            Vector2 center = world.Position;
            WorldOrbit orbit = world.Orbit;
            float clear = world.BodyRadius + 0.8f * style.DartLength;
            Vector2 front = DartFormations.Polar(garrison.FrontAngle, stationed ? 1f : -1f);
            for (int i = 0; i < dots.Count; i++)
            {
                Dot dot = dots[i];
                garrison.Clearance = Mathf.Max(garrison.Clearance, DartFormations.Clearance(orbit,
                    new Vector2(dot.Sortie.Post.X, dot.Sortie.Post.Y), 0f, false));
                if (deltaTime <= 0f) continue;

                Dot leader = battle != null ? LeaderOf(dot, dots) : dot;
                if (leader != dot && leader.Sortie.Phase > SortiePhase.Muster)
                {
                    if (dot.Sortie.Phase == SortiePhase.Circle) Unfold(dot, orbit);
                    dot.Sortie.Keep(dot.Pilot, leader.Pilot, leader.Sortie, ToPoint(Seats[dot.Seat]), clear);
                    dot.Foe = leader.Foe;
                    dot.FoeId = leader.FoeId;
                }
                else
                {
                    Dot next = battle != null && leader == dot && foes.Count > 0 ? NextFoe(garrison, dot, foes, center) : null;
                    if (next != null)
                    {
                        dot.Foe = next;
                        dot.FoeId = dot.Foe.Id;
                        dot.Sortie.Side = Next() < 0.5f ? -1f : 1f;
                        dot.Sortie.Begin(SortiePhase.Strike);
                    }
                    bool hasFoe = battle != null && dot.Foe != null && dot.Foe.Id == dot.FoeId;
                    Vector2 foe = hasFoe ? dot.Foe.Position - center : default;
                    Vector2 pace = hasFoe ? dot.Foe.Velocity : default;
                    bool circles = dot.Sortie.Phase == SortiePhase.Circle;
                    dot.Sortie.Decide(dot.Pilot, clear, ToPoint(front), hasFoe, ToPoint(foe), ToPoint(pace), deltaTime);
                    if (circles && dot.Sortie.Phase != SortiePhase.Circle) Unfold(dot, orbit);
                }
                FlyFree(dot, world, clear, deltaTime);
                contacts.Set(i, dot.Position, default, dot.Low);
                dot.Shown = Mathf.MoveTowards(dot.Shown, 1f, deltaTime * 7f);
            }
            if (deltaTime <= 0f) return;

            // They push each other aside instead of being moved apart, so that nobody jolts.
            contacts.Separate(dots.Count, style.DartLength * 1.3f, float.PositiveInfinity, deltaTime);
            bool trace = battle != null && ShotsInFlight > 0;
            for (int i = 0; i < dots.Count; i++)
            {
                Dot dot = dots[i];
                contacts.Read(i, out _, out Vector2 apart);
                dot.Push = Pushed(apart);
                if (trace) effects.Bolts.Track(i, dot.Id, dot.Previous, dot.Position, dot.Heading, dot.Roll, Size(dot));
            }
            if (trace) effects.Bolts.Trace(battle, stationed, dots.Count, deltaTime);
        }

        bool Ready(Garrison garrison, Dot dot)
        {
            return garrison.Fought >= dot.Eager && dot.Sortie.Ready;
        }

        // Whom a dot is to fly at from now on, if it is time for another enemy.
        Dot NextFoe(Garrison garrison, Dot dot, List<Dot> foes, Vector2 center)
        {
            if (Ready(garrison, dot)) return ChooseFoe(dot, foes, center);
            if (dot.Sortie.Phase < SortiePhase.Break) return null;
            Dot foe = foes[Any(foes)];
            return dot.Sortie.Tempts(dot.Pilot, ToPoint(foe.Position - center)) ? foe : null;
        }

        // One of a few it comes across: rather near, but with room to fly at it, and rather ahead.
        Dot ChooseFoe(Dot dot, List<Dot> foes, Vector2 center)
        {
            Dot best = null;
            float least = float.PositiveInfinity;
            Vector2 forward = DartFormations.Polar(dot.Heading, 1f);
            for (int k = Mathf.Min(foes.Count, 7); k > 0; k--)
            {
                Dot foe = foes[Any(foes)];
                Vector2 way = foe.Position - dot.Position;
                float distance = way.magnitude;
                float cost = Mathf.Abs(distance - 1.3f) + Vector2.Distance(foe.Position - center, ToVector(dot.Sortie.Post))
                    - 0.5f * Vector2.Dot(way, forward) / Mathf.Max(distance, 1e-3f);
                if (foe.Id == dot.FoeId) cost += 0.5f;
                if (cost >= least) continue;
                least = cost;
                best = foe;
            }
            return best;
        }

        // The battle's own chance, which leaves the draws for sounds alone.
        float Next()
        {
            chance ^= chance << 13;
            chance ^= chance >> 17;
            chance ^= chance << 5;
            return (chance >> 8) / 16777216f;
        }

        uint chance = 2463534242;

        // Gives everyone on a side a post to fight from. Defenders share out places in front of their world, and
        // set out so that they come through there, one after another, about when the enemy does. Whoever comes in
        // shares out the places opposite.
        void Post(Garrison garrison, List<Dot> dots, WorldView world, bool stationed, bool fighting)
        {
            int others = 0;
            Vector2 middle = default;
            for (int i = 0; i < dots.Count; i++)
            {
                Dot dot = dots[i];
                if (!dot.Flying || dot.Lane >= 0) TakeOff(dot, world);
                if (fighting && dot.Sortie.Phase == SortiePhase.Circle) dot.Sortie.Begin(SortiePhase.Circle);
                if (fighting && dot.Posted) continue;
                Vector2 seen = dot.Position - world.Position;
                middle += seen;
                ranks.Start(others++, Mathf.Atan2(seen.y, seen.x), seen.magnitude, dot.Low);
            }
            float axis = stationed ? garrison.FrontAngle : Mathf.Atan2(middle.y, middle.x);
            for (int i = 0; i < others; i++)
            {
                DartFormations.FormationPlace(world, i, others, garrison.Defenders, axis, stationed, style,
                    out float angle, out float radius, out bool low);
                ranks.Target(i, angle, radius, low);
            }
            ranks.Assign(others);
            int next = 0;
            for (int i = 0; i < dots.Count; i++)
            {
                Dot dot = dots[i];
                if (fighting && dot.Posted) continue;
                DartFormations.FormationPlace(world, ranks.Slot(next++), others, garrison.Defenders, axis, stationed, style,
                    out float angle, out float radius, out bool low);
                if (stationed) dot.Low = low;
                Vector2 post = DartFormations.Polar(angle, radius);
                dot.Sortie.Post = ToPoint(post);
                dot.Sortie.Due = fighting ? 0f : garrison.ApproachIn;
                dot.Posted = true;
                dot.Eager = 0.25f * Next();
                dot.Sortie.Nerve = 0.45f + 0.3f * Next();
                if (fighting || dot.Sortie.Phase != SortiePhase.Circle || dot.Sortie.Time != 0f) continue;
                // One with time to spare flies on in its orbit for a while.
                Vector2 from = dot.Position - world.Position;
                float way = Mathf.Abs(Turn(Mathf.Atan2(from.y, from.x), Mathf.Atan2(post.y, post.x))) * post.magnitude;
                way += Mathf.Max(0f, post.magnitude - from.magnitude);
                float spare = garrison.ApproachIn - way / DartSortie.MusterSpeed - 0.75f + 0.6f * Next();
                dot.Sortie.Begin(SortiePhase.Circle, Mathf.Max(0f, spare));
            }
            if (fighting) FormWings(dots);
        }

        // Has a dot fly on its own from where it is and however it flies.
        void TakeOff(Dot dot, WorldView world)
        {
            WorldOrbit orbit = world.Orbit;
            bool parked = dot.Lane >= 0 && !dot.Flying;
            if (!dot.Flying)
            {
                Vector2 place = DartFormations.PlaceAt(orbit, dot.Position - world.Position, dot.Laid);
                // Small corrections aside, it goes round its world.
                Vector2 velocity = parked && !dot.Carrying
                    ? DartFormations.Polar(dot.Angle, dot.RadiusSpeed) + DartFormations.Polar(dot.Angle + 0.5f * Mathf.PI, dot.AngleSpeed * dot.Radius)
                    : DartFormations.PlaceAt(orbit, dot.Velocity, dot.Laid);
                dot.Pilot = new DartPilot
                {
                    Position = ToPoint(place),
                    Velocity = ToPoint(velocity),
                    Heading = orbit.Direction(dot.Heading, dot.Laid),
                    Turn = parked ? dot.AngleSpeed : 0f,
                    Roll = dot.Roll
                };
                Follow(dot, place, velocity);
                if (!parked) Unfold(dot, orbit);
            }
            dot.Flying = true;
            dot.Carried = 0f;
            dot.Posted = false;
            dot.Carrying = false;
            dot.Lane = -1;
            dot.LaidSpeed = 0f;
            dot.Separation = dot.Giving = dot.Sway = dot.Push = default;
            dot.Foe = null;
            dot.Wing = 0;
            dot.Seat = 0;
            dot.Leads = false;
            dot.Leader = null;
            dot.Sortie = default;
            dot.Sortie.Begin(parked ? SortiePhase.Circle : SortiePhase.Muster);
            dot.Sortie.Round = dot.AngleSpeed;
        }

        // From the plane of the orbit onto the map, just as it is seen.
        static void Unfold(Dot dot, in WorldOrbit orbit)
        {
            dot.Pilot.Heading = orbit.Heading(dot.Pilot.Heading, dot.Laid);
            dot.Pilot.Position = orbit.Seen(dot.Pilot.Position, dot.Laid);
            dot.Pilot.Velocity = orbit.Seen(dot.Pilot.Velocity, dot.Laid);
        }

        // A wing flies abreast, the outer ones a little behind.
        static readonly Vector2[] Seats = { default, new Vector2(-0.17f, 0.25f), new Vector2(-0.17f, -0.25f), new Vector2(-0.34f, 0.5f) };

        // Whoever a dot flies with. When the leader falls, the next one takes over what it was doing.
        static Dot LeaderOf(Dot dot, List<Dot> dots)
        {
            if (dot.Leads) return dot;
            if (dot.Leader != null && dot.Leader.Id == dot.LeaderId && dot.Leader.Leads) return dot.Leader;
            foreach (Dot other in dots)
            {
                if (!other.Leads || other.Wing != dot.Wing) continue;
                dot.Leader = other;
                dot.LeaderId = other.Id;
                return other;
            }
            dot.Leads = true;
            return dot;
        }

        // Has those who have no wing yet form some, each with the nearest around it.
        void FormWings(List<Dot> dots)
        {
            int size = dots.Count > 40 ? 4 : dots.Count > 16 ? 3 : dots.Count > 6 ? 2 : 1;
            for (int i = 0; i < dots.Count; i++)
            {
                Dot leader = dots[i];
                if (leader.Wing != 0) continue;
                leader.Wing = leader.Id;
                leader.Leads = true;
                for (int seat = 1; seat < size; seat++)
                {
                    Dot nearest = null;
                    float least = 1f;
                    for (int j = i + 1; j < dots.Count; j++)
                    {
                        if (dots[j].Wing != 0) continue;
                        float apart = Point.DistanceSquared(dots[j].Sortie.Post, leader.Sortie.Post) + (dots[j].Low == leader.Low ? 0f : 0.2f);
                        if (apart >= least) continue;
                        least = apart;
                        nearest = dots[j];
                    }
                    if (nearest == null) break;
                    nearest.Wing = leader.Wing;
                    nearest.Seat = seat;
                    nearest.Leads = false;
                    nearest.Leader = leader;
                    nearest.LeaderId = leader.Id;
                }
            }
        }

        static Point ToPoint(Vector2 v) => new Point(v.x, v.y);
        static Vector2 ToVector(Point p) => new Vector2(p.X, p.Y);

        // Gives everyone stationed here a place in orbit, after the fleet has grown, shrunk or come together. Those in
        // orbit already keep their lane and their order in it, and move over. New Darts appear in the gaps, where
        // there is a choice beyond the world. A fleet that has just come in strings out along the free places.
        void ShareLanes(Garrison garrison, List<Dot> dots, WorldView world, float deltaTime)
        {
            int count = dots.Count;
            int used = DartFormations.Lanes(count);
            bool relaid = garrison.Lanes != used;
            garrison.Lanes = used;
            for (int l = 0; l < used; l++) room[l] = lanes[l].Count;
            const int Displaced = DartFormations.MostLanes;
            Vector2 entry = default;
            bool fought = false;
            bool lands = false;
            for (int i = 0; i < count; i++)
            {
                Dot dot = dots[i];
                if (dot.Lane < 0)
                {
                    if (!dot.Fresh) entry += DartFormations.Polar(dot.Angle, 1f);
                    fought |= dot.Flying && dot.Sortie.Phase != SortiePhase.Circle;
                    lands |= !dot.Flying && !dot.Fresh;
                    continue;
                }
                if (relaid || room[dot.Lane] == 0) dot.Lane = Displaced;
                else room[dot.Lane]--;
            }
            for (int i = 0; i < count; i++)
            {
                if (dots[i].Lane != Displaced) continue;
                // One that still curves in makes for its new lane from where it is.
                LetGo(dots[i], world);
                dots[i].Lane = Nearest(dots[i].Radius, used);
                room[dots[i].Lane]--;
            }

            float beyond = world.Orbit.Lean + 0.5f * Mathf.PI;
            float entered = Mathf.Atan2(entry.y, entry.x);
            // Whoever fought flies on a while before it joins, and passes the places near it.
            float wait = fought ? -30f : lands ? FurthestBack : 60f;
            for (int l = 0; l < used; l++)
            {
                OrbitLane lane = lanes[l];
                // The Darts still are where the last frame left them.
                float turn = lane.Turn - lane.Speed * deltaTime;
                // The first of a lane keeps away from the other lanes, or a small fleet would hide all at once.
                float rather = room[l] == lane.Count ? WidestGap(dots, beyond, deltaTime) : beyond;
                ring.Clear();
                for (int i = 0; i < count; i++)
                {
                    if (dots[i].Lane != l) continue;
                    // One that comes in the other way round is still far from its place.
                    bool passes = dots[i].Flying && dots[i].Sortie.Phase == SortiePhase.Pass;
                    ring.Keep(i, (passes ? dots[i].Home : dots[i].Angle - turn) - lane.Spread * dots[i].Along);
                }
                while (ring.Count < lane.Count) ring.Open(rather - turn);
                ring.Space();
                for (int p = 0; p < ring.Count; p++)
                {
                    if (ring.Dart(p) != OrbitRing.Nobody) Rehome(dots[ring.Dart(p)], lane, turn, ring.Home(p));
                }
                Admit(dots, l, turn, entered, wait, lands && !fought, world);
            }
        }

        // The middle of the widest gap between all who have a place, seen from the world.
        float WidestGap(List<Dot> dots, float rather, float deltaTime)
        {
            ring.Clear();
            for (int i = 0; i < dots.Count; i++)
            {
                if (dots[i].Lane < 0) continue;
                OrbitLane lane = lanes[dots[i].Lane];
                ring.Keep(i, dots[i].Home + lane.Turn - lane.Speed * deltaTime);
            }
            ring.Open(rather);
            int place = 0;
            while (ring.Dart(place) != OrbitRing.Nobody) place++;
            return ring.Angle(place);
        }

        int Nearest(float radius, int used)
        {
            int nearest = 0;
            float least = float.PositiveInfinity;
            for (int l = 0; l < used; l++)
            {
                float apart = Mathf.Abs(lanes[l].Radius - radius);
                if (room[l] <= 0 || apart >= least) continue;
                least = apart;
                nearest = l;
            }
            return nearest;
        }

        // Fills the places just opened in a lane. The foremost of the Darts coming in goes the furthest round. A fleet
        // that lands does so both ways, so that it closes round its world from either side.
        void Admit(List<Dot> dots, int number, float turn, float entered, float wait, bool parts, WorldView world)
        {
            OrbitLane lane = lanes[number];
            float way = lane.Speed < 0f ? -1f : 1f;
            while (true)
            {
                int place = -1;
                float furthest = float.NegativeInfinity;
                float round = 0f;
                for (int p = 0; p < ring.Count; p++)
                {
                    if (ring.Dart(p) != OrbitRing.Nobody) continue;
                    float ahead = RoundFrom(entered, ring.Home(p) + turn, way, wait);
                    if (Mathf.Abs(ahead) <= furthest) continue;
                    furthest = Mathf.Abs(ahead);
                    round = ahead;
                    place = p;
                }
                if (place < 0) return;
                bool against = parts && round < Parting * Mathf.Deg2Rad;
                float side = against ? -way : way;

                Dot taker = null;
                float lead = float.NegativeInfinity;
                for (int i = 0; i < dots.Count; i++)
                {
                    Dot dot = dots[i];
                    if (dot.Lane >= 0) continue;
                    // Those that only appear take what is left. Those further out get there later.
                    float at = dot.Fresh ? -10f
                        : side * Turn(entered, dot.Angle) - Mathf.Max(0f, dot.Radius - lane.Radius) / lane.Radius;
                    if (at <= lead) continue;
                    lead = at;
                    taker = dot;
                }

                ring.Give(place, 0);
                against &= !taker.Fresh && !taker.Flying;
                if (against) TakeOff(taker, world);
                taker.Lane = number;
                taker.Home = ring.Home(place) + lane.Spread * taker.Along;
                if (taker.Fresh)
                {
                    taker.Fresh = false;
                    taker.Pace = new OrbitPace { Ahead = way * (ring.Angle(place) - taker.Home) };
                    taker.Angle = ring.Angle(place) + turn;
                    Park(taker, lane, dots.Count);
                    Settle(taker, world, true, false);
                    continue;
                }
                taker.Pace = new OrbitPace
                {
                    Joining = true,
                    Ahead = way * Turn(entered, taker.Angle) - RoundFrom(entered, taker.Home + turn, way, wait)
                };
                if (against)
                {
                    taker.Low = lane.Low;
                    taker.Sortie.Begin(SortiePhase.Pass);
                    continue;
                }
                taker.Angle = taker.Home + turn + way * taker.Pace.Ahead;
                // One that fights is too fast, and flies the wrong way, to curve in right away.
                if (!taker.Flying || taker.Sortie.Phase == SortiePhase.Circle) Curve(taker, lane, dots.Count, world);
                else
                {
                    taker.Low = lane.Low;
                    taker.Sortie.Begin(SortiePhase.Home, 0.3f * Next());
                }
            }
        }

        // Has a Dart curve into its lane from wherever it is and however it flies, to go on along it.
        static void Curve(Dot dot, in OrbitLane lane, int count, WorldView world)
        {
            WorldOrbit orbit = world.Orbit;
            Vector2 seen = dot.Position - dot.Sway - world.Position;
            Vector2 from = DartFormations.PlaceAt(orbit, seen, dot.Laid) - dot.Separation;
            Vector2 velocity = DartFormations.PlaceAt(orbit, dot.Velocity, dot.Laid);
            dot.Radius = DartFormations.LaneRadius(lane, dot.Lane, count, dot.Angle, dot.Across);
            dot.RadiusSpeed = 0f;
            dot.AngleSpeed = lane.Speed;
            Vector2 place = DartFormations.Polar(dot.Angle, dot.Radius);
            Vector2 offset = from - place;
            Vector2 excess = velocity - lane.Speed * new Vector2(-place.y, place.x);
            float way = Vector2.Distance(seen, DartFormations.Seen(orbit, place, 1f));
            dot.Carry = new DartCarry(new Point(offset.x, offset.y), new Point(excess.x, excess.y),
                Mathf.Clamp(DartCarry.SecondsFor(way, Mathf.Max(velocity.magnitude, 1f)), 1f, 2.8f));
            dot.Carried = Mathf.Min(0f, dot.Carried);
            dot.Carrying = true;
            dot.LaidBefore = dot.Laid;
            dot.LaidSpeed = 0f;
            dot.Bank = dot.Roll;
            dot.Wanted = dot.Heading;
            dot.Flying = false;
        }

        // A dot's way beside its lane while it joins it, and the way it faces: along the curve it flies.
        static Vector2 Join(Dot dot, in WorldOrbit orbit, float deltaTime, out float heading)
        {
            bool first = dot.Carried <= 0f;
            dot.Carried += deltaTime;
            float share = dot.Carry.Share(dot.Carried);
            float laid = Mathf.Lerp(dot.LaidBefore, 1f, share);
            dot.LaidSpeed = (laid - dot.Laid) / deltaTime; // to go on from if its way ends early
            dot.Laid = laid;
            Point offset = dot.Carry.Offset(dot.Carried);
            Point excess = dot.Carry.Velocity(dot.Carried);
            Vector2 along = dot.AngleSpeed * dot.Radius * DartFormations.Polar(dot.Angle + 0.5f * Mathf.PI, 1f);
            float x = along.x + excess.X, y = along.y + excess.Y;
            heading = x * x + y * y > 0.01f ? orbit.Heading(Mathf.Atan2(y, x), dot.Laid) : dot.Wanted;

            // The nose follows the curve. What it is off by at first is all it has to catch up with.
            // Where it all but stops the curve may turn quicker than a Dart can.
            float turn = first ? 0f : Mathf.Clamp(Turn(dot.Wanted, heading), -DartPilot.TopTurn * deltaTime, DartPilot.TopTurn * deltaTime);
            if (!first) heading = dot.Wanted + turn;
            dot.Heading += turn;
            float bank = MostBank * Mathf.Clamp(turn / deltaTime + dot.HeadingSpeed * Mathf.Deg2Rad, -1f, 1f)
                * Mathf.Clamp01(4f * (1f - share));
            dot.Bank = Mathf.Lerp(bank, dot.Bank, Mathf.Exp(-6f * deltaTime));
            if (dot.Carried >= dot.Carry.Seconds)
            {
                dot.Carrying = false;
                dot.LaidSpeed = 0f;
            }
            return new Vector2(offset.X, offset.Y);
        }

        // How far along its way round a Dart coming in finds a place. It lets one catch up that is behind it by no
        // more than the degrees it may wait for.
        static float RoundFrom(float entered, float angle, float way, float wait)
        {
            return (Mathf.Repeat(way * (angle - entered) * Mathf.Rad2Deg + wait, 360f) - wait) * Mathf.Deg2Rad;
        }

        // Ease into the plane of the orbit or out of it, along with the way to the new place.
        static void Lay(Dot dot, float target, float settle, float deltaTime)
        {
            if (dot.Laid == target) return;
            dot.Laid = Mathf.SmoothDamp(dot.Laid, target, ref dot.LaidSpeed, settle, Mathf.Infinity, deltaTime);
            // The last sliver of tilt is out of sight, but would keep a ship in formation behind its world.
            if (Mathf.Abs(dot.Laid - target) > (target == 0f ? 0.02f : 0.001f)) return;
            dot.Laid = target;
            dot.LaidSpeed = 0f;
        }

        // How far the way a dot in orbit should face on the map is turned from its direction in the plane of the orbit.
        float Bend(in WorldOrbit orbit, Dot dot, out float heading)
        {
            float direction = DartFormations.Heading(dot.Angle, true, 0f, lanes[dot.Lane].Speed);
            heading = orbit.Heading(direction, dot.Laid);
            return heading - direction;
        }

        // Now and then a Dart parked in orbit corrects itself: a puff of the thrusters lifts it a little out of its
        // lane, rolling, and another catches it. The main drive glows while it has to catch up with its place.
        void Correct(Dot dot, in WorldOrbit orbit, float time, float deltaTime)
        {
            bool home = !dot.Pace.Joining;
            dot.Settled = Mathf.MoveTowards(dot.Settled, home ? 1f : 0f, deltaTime / (home ? 1.2f : 0.3f));
            dot.Sway = default;
            dot.Roll = 0f;
            dot.Thrust = default;
            float main = Mathf.Clamp01(dot.Pace.Push) * (dot.Pace.Joining ? 0.22f : 0.07f);
            var nudge = dot.Settled > 0f ? new DartNudge(time, dot.Often, dot.Phase, 0.2f) : default;
            if (nudge.Rests)
            {
                if (main > 0f) dot.Thrust = new DartThrust(0f, 0f, 0f, main);
                return;
            }

            Point rise = orbit.Rise(dot.Laid);
            float reach = dot.Lift * dot.Settled * 0.5f * style.StrayDistance * nudge.Amount;
            dot.Sway = new Vector2(reach * rise.X, reach * rise.Y);
            float roll = dot.Side * dot.Settled * 20f;
            dot.Roll += roll * nudge.Amount;
            dot.Thrust = new DartThrust(dot.Lift * dot.Settled * nudge.Lift,
                nudge.Torque(roll, style.Look.ThrusterRollAtFull), 0f, main);
        }

        // Flies a dot along its lane, at its own pace while it is on the way to its place there.
        float Circle(Dot dot, in OrbitLane lane, int count, float deltaTime)
        {
            float way = lane.Speed < 0f ? -1f : 1f;
            float speed = Mathf.Abs(lane.Speed);
            // One that has yet to curve in hurries round once it is in its lane.
            float share = dot.Carrying ? Mathf.Min(1f, 2f * dot.Carry.Share(dot.Carried)) : 1f;
            dot.Pace.Step(speed, deltaTime * share);
            dot.Angle = dot.Home + lane.Turn + way * dot.Pace.Ahead;
            dot.AngleSpeed = way * (speed + dot.Pace.Speed * share);
            dot.Low = lane.Low;
            // Darts that hurry to their place pass the others on the outside.
            float outside = dot.Pace.Joining ? 0.12f * Mathf.Clamp01(Mathf.Abs(dot.Pace.Speed)) : 0f;
            return DartFormations.LaneRadius(lane, dot.Lane, count, dot.Angle, dot.Across) + outside;
        }

        // Gives a dot in orbit another place in its lane, which it has yet to fly to.
        static void Rehome(Dot dot, in OrbitLane lane, float turn, float home)
        {
            float way = lane.Speed < 0f ? -1f : 1f;
            dot.Home = home + lane.Spread * dot.Along;
            // One that is still coming in may be more than half way round behind its place.
            dot.Pace.Ahead += Turn(dot.Pace.Ahead, way * (dot.Angle - turn - dot.Home));
            // One that still curves in has yet to get up to the pace it has.
            if (!dot.Carrying && !dot.Flying) dot.Pace.Speed = way * dot.AngleSpeed - Mathf.Abs(lane.Speed);
            dot.Angle = dot.Home + turn + way * dot.Pace.Ahead;
        }

        // The shorter way round from one angle to another.
        static float Turn(float from, float to)
        {
            return Mathf.DeltaAngle(from * Mathf.Rad2Deg, to * Mathf.Rad2Deg) * Mathf.Deg2Rad;
        }

        void DrawSide(List<Dot> dots, WorldOrbit orbit, float deltaTime, Color color)
        {
            for (int i = 0; i < dots.Count; i++) DrawBody(dots[i], orbit, deltaTime, color);
        }

        float Size(Dot dot) => style.DartLength * Mathf.Clamp01(dot.Shown);

        void DrawBody(Dot dot, WorldOrbit orbit, float deltaTime, Color paint)
        {
            dot.Heat = Mathf.Max(0f, dot.Heat - deltaTime / style.Look.HeatSeconds);
            Quaternion pose = dot.Pose(orbit);
            float size = Size(dot);
            Vector4 weapon = effects.Bolts.Charge(dot.Guns, effects.Illumination(dot.Position));
            bodies.Add(dot.Position, pose, size, paint, dot.Low, dot.Behind, dot.Thrust, dot.Heat, weapon);
            if (dot.Guns.Charge > 0f && !dot.Behind) effects.Bolts.DrawCharge(batch, dot.Position, pose, size, dot.Guns);
        }

        void DrawLeaving(Garrison garrison, WorldOrbit orbit, float deltaTime)
        {
            List<Dot> leaving = garrison.Leaving;
            for (int i = leaving.Count - 1; i >= 0; i--)
            {
                Dot dot = leaving[i];
                dot.Shown -= deltaTime * 7f;
                if (dot.Shown <= 0f)
                {
                    leaving[i] = leaving[leaving.Count - 1];
                    leaving.RemoveAt(leaving.Count - 1);
                    Return(dot);
                    continue;
                }

                dot.Position += dot.Velocity * deltaTime;
                DrawBody(dot, orbit, deltaTime, dot.Tint);
            }
        }

        void DrawTransits()
        {
            foreach (Transit transit in transits.Values)
            {
                Fleet fleet = transit.Fleet;
                DartSwarm swarm = transit.Swarm;
                swarm.Place(fleet, WorldState.Of(match.Nodes[fleet.TargetId]), display, style);
                swarm.Draw(bodies, fleet.Faction, style);
                transit.Label.transform.position = swarm.LabelPosition;
            }
        }

        // ------------------------------------------------------------------ helpers

        // Nobody flies at a dot any more once it is gone.
        void Return(Dot dot)
        {
            dot.Id = 0;
            dot.Foe = dot.Leader = null;
            dotPool.Push(dot);
        }

        Dot RentDot()
        {
            Dot dot = dotPool.Count > 0 ? dotPool.Pop() : new Dot();
            dot.Id = ++lastId;
            dot.Guns = default;
            dot.Heat = 0f;
            dot.Separation = default;
            dot.Giving = default;
            dot.Push = default;
            dot.Roll = 0f;
            dot.Thrust = default;
            dot.AngleSpeed = 0f;
            dot.RadiusSpeed = 0f;
            dot.HeadingSpeed = 0f;
            dot.Laid = 0f;
            dot.LaidSpeed = 0f;
            dot.Carrying = false;
            dot.Carried = 0f;
            dot.Late = 0f;
            dot.Flying = false;
            dot.Posted = false;
            dot.Foe = null;
            dot.Sortie = default;
            dot.Pilot = default;
            dot.Velocity = default;
            dot.Behind = false;
            dot.Lane = -1;
            dot.Fresh = false;
            dot.Pace = default;
            dot.Settled = 0f;
            dot.Sway = default;
            dot.Shown = 1f;
            dot.Phase = Random.value * Mathf.PI * 2f;
            dot.Often = 0.14f + 0.04f * Mathf.Sin(dot.Phase * 3f);
            dot.Side = Mathf.Sin(dot.Phase * 5f) < 0f ? -1f : 1f;
            dot.Lift = Mathf.Sin(dot.Phase * 7f) < 0f ? -1f : 1f;
            dot.Along = Mathf.Sin(dot.Phase * 9f);
            dot.Across = Mathf.Sin(dot.Phase * 13f);
            return dot;
        }
    }
}
