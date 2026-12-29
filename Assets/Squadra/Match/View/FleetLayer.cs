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
    /// or a front is worked out by <see cref="DartFormations"/>. In a battle, and on the way into one, out of it
    /// or into an orbit, dots fly in flights: the <see cref="WorldFlights"/> of a world decide where each flight
    /// goes and who flies in it, and fly them there. A dot is in a lane of the orbit or in a flight, never in both. A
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

        // Hulls that are too many go beyond their world, where nobody sees it, this far apart. Where none gets there for so
        // long, as on a steep orbit, they fade out.
        const float ThinsEvery = 0.3f;
        const float ThinsWithin = 12f;

        // Since when a Dart burns that has not been shot down.
        const float Intact = float.PositiveInfinity;

        // How many fading wakes there is room for beside those of the Darts themselves.
        const int LeftWakes = 64;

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
            public LaneEntry Entry;   // its way over into its lane, while it is on it
            public bool Carrying;
            public Vector2 Crowded;   // how far it would have to move then to be clear of the others
            public float Laid;        // 1 in the plane of the orbit, 0 flat on the map as in battle and in transit
            public float LaidSpeed;
            public float Heading;     // the way it faces on the map, in radians
            public float Turning;     // how fast that turns with its way, and how fast it catches up with its way, in degrees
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
            public int Wake;          // the number of its wake, or 0 while its main drive has yet to push
            public float HitAt = Intact; // when a shot destroyed it. Its hull burns for a moment longer
            public float Tumble;      // how fast the shot turns it then, in radians a second

            /// <summary>In a flight, on its own way over the map instead of in a lane.</summary>
            public bool Flying => Flown.Flight != null;
            public readonly FlownDart Flown = new FlownDart();
            public bool Joins;        // has just been given a place in a lane, and curves in from where it is
            public int Fleet;         // the fleet it still belongs to, if that has yet to arrive
            public Color Tint;      // kept by a dot that is fading out
        }

        /// <summary>The dots at one world: its stationed fleet and, during a battle, the force that arrived.</summary>
        sealed class Garrison
        {
            public readonly WorldFlights Flights = new WorldFlights();

            /// <summary>Those whose fleets are about to arrive, and fly in flights already.</summary>
            public readonly List<Dot> Coming = new List<Dot>();
            public List<Dot> Stationed = new List<Dot>();
            public List<Dot> Arriving = new List<Dot>();
            public readonly List<Dot> Leaving = new List<Dot>();
            public Faction ArrivingFaction;
            public int Defenders;
            public float Clearance;
            public float FrontAngle;      // where the two fronts meet, seen from the world
            public float Returning;
            public float Apart;           // how firmly Darts coming in keep clear of each other; eased
            public bool Formed;
            public bool Rerank;
            public int Lanes;             // how many lanes the stationed fleet is parked in
            public float CountBelow;      // how far below the world its count is shown; eased
            public float ApproachIn;      // seconds until a hostile fleet is here that the defenders gather for
            public float ApproachAngle;
            public int Attackers;         // how many dots that fleet has
            public int AttackingDarts;    // and how many Darts
            public Battle Battle;         // the last one here
            public BattleHulls Holding;   // how many dots the stationed side keeps during a battle
            public BattleHulls Attacking; // and how many the side that arrived does
            public int Reckoned;          // which reckoning of the battle that goes by, or 0
            public bool Recounts;         // other limits hold for that from now on
            public int Stands;            // how many dots there were in the last frame, and in the force that arrived
            public int Attacks;
            public int CalledFor;         // how many dots the Darts called for then
            public float Surplus;         // for how long there have been more than that and none has gone
            public float ThinsIn;
            public float LaidOutFor;      // the front angle the flights fight at
            public bool LaidOut;
            public bool Decided;          // the battle they were laid out for is over
            public FlownDart Charging;    // who fires next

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

            /// <summary>Its dots are at the world already, in flights, and only its count is still drawn from here.</summary>
            public bool Handed;
        }

        readonly Dictionary<int, Transit> transits = new Dictionary<int, Transit>();
        readonly Stack<TextMeshPro> labelPool = new Stack<TextMeshPro>();
        readonly Stack<Dot> dotPool = new Stack<Dot>(2 * DartDisplay.MostDotsAllowed);
        readonly DartContacts contacts = new DartContacts();
        readonly OrbitRing ring = new OrbitRing(DartDisplay.MostDotsAllowed);
        readonly OrbitLane[] lanes = new OrbitLane[DartFormations.MostLanes];
        readonly int[] room = new int[DartFormations.MostLanes];
        readonly DartEffects effects = new DartEffects();
        readonly List<FlownDart> crew = new List<FlownDart>(DartDisplay.MostDotsAllowed);
        readonly List<float> falls = new List<float>();
        readonly List<float> circling = new List<float>();

        DotBatch batch;
        DartPlanes bodies;
        DartWakes wakes;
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
                wakes = new DartWakes(transform, own.sortingOrder - 1, own.sortingLayerID);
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
                    foreach (Dot dot in garrison.Coming) Return(dot);
                    foreach (Dot dot in garrison.Leaving) Return(dot);
                }
            }

            garrisons = null;
            effects.Clear();
            wakes?.Clear();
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
            // A battle shows as many as it began with, until they are counted anew.
            if (display != null && garrisons != null
                && (next.MostStationedDots != display.MostStationedDots || next.OneDotPerDartUpTo != display.OneDotPerDartUpTo))
            {
                foreach (Garrison garrison in garrisons) garrison.Recounts = true;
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
            wakes.Reserve(count + LeftWakes);
        }

        void OnDestroy()
        {
            contacts.Dispose();
            batch?.Dispose();
            bodies?.Dispose();
            wakes?.Dispose();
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
            // All who are here set out, also those who are here beyond what their number calls for.
            if (launch) dots = Mathf.Max(dots, Mathf.Min(garrisons[fleet.SourceId].Stationed.Count, fleet.Darts, display.MostTravellingDots));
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
                // Who flies with whom, and in which place, is up to the fleet once it knows everyone.
                swarm.Depart(i, Underway(dot, worlds[fleet.SourceId]), dot.Heat, dot.Shown, dot.Low, dot.Wake);
                dot.Wake = 0;
            }
            // Different display limits can split one representative into several or merge some.
            for (int i = moving; i < dots; i++)
            {
                if (moving == 0)
                {
                    float course = Mathf.Atan2(swarm.Direction.y, swarm.Direction.x);
                    var here = new OrbitingDart { Angle = course, Radius = worlds[fleet.SourceId].OrbitRadius, Heading = course };
                    swarm.Depart(i, here, 0f, 0f, swarm.Lower(i), 0);
                }
                else
                {
                    Dot dot = source[i % moving];
                    swarm.Depart(i, Underway(dot, worlds[fleet.SourceId]), dot.Heat, 0f, dot.Low, 0);
                }
            }
            Retire(garrisons[fleet.SourceId], source, moving, Palette.Of(fleet.Faction));
            Drop(source, 0);
            swarm.Place(fleet, WorldState.Of(match.Nodes[fleet.TargetId]), display, style);
        }

        static OrbitingDart Underway(Dot dot, WorldView world)
        {
            // It is seen beside its place where it corrects itself, and where it gives way to another one.
            Vector2 beside = dot.Position - world.Position
                - DartFormations.Seen(world.Orbit, DartFormations.Polar(dot.Angle, dot.Radius), dot.Laid);
            return new OrbitingDart
            {
                Angle = dot.Angle,
                Radius = dot.Radius,
                Speed = dot.AngleSpeed,
                Laid = dot.Laid,
                Heading = dot.Heading,
                Roll = dot.Roll,
                Sway = ToPoint(beside),
                Free = dot.Flying && !dot.Flown.Flight.Circles,
                Position = dot.Flown.Pilot.Position,
                Velocity = dot.Flown.Pilot.Velocity,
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

            if (!transit.Handed) HandOver(transit);
            for (int i = garrison.Coming.Count - 1; i >= 0; i--)
            {
                Dot dot = garrison.Coming[i];
                if (dot.Fleet != report.FleetId) continue;
                dot.Fleet = 0;
                dot.Flown.Here = true;
                side.Add(dot);
                garrison.Coming.RemoveAt(i);
            }

            garrison.Rerank = true;
            if (!report.EnteredBattle) garrison.Returning = JoiningSeconds;
            // In a battle too: nobody may vanish there without a shot, and from here on they go in proportion to the losses.
            Retire(garrison, side, Mathf.Min(2 * display.MostStationedDots, DartDisplay.MostDotsAllowed), Palette.Of(report.Arriving));
            Node node = match.Nodes[report.NodeId];
            if (node.Battle != null) Reckon(garrison, node.Battle, 0, true);

            transit.Label.gameObject.SetActive(false);
            labelPool.Push(transit.Label);
        }

        // Takes the dots of a fleet out of its formation, from where they were last drawn and as fast as they are, and
        // has them fly in flights from now on.
        void HandOver(Transit transit)
        {
            transit.Handed = true;
            DartSwarm swarm = transit.Swarm;
            Fleet fleet = transit.Fleet;
            WorldView world = worlds[fleet.TargetId];
            Garrison garrison = garrisons[fleet.TargetId];
            Color tint = Palette.Of(fleet.Faction).linear;
            bool defends = Defends(fleet.Faction, match.Nodes[fleet.TargetId]);
            if (!defends && match.Nodes[fleet.TargetId].Battle != null)
            {
                garrison.FrontAngle = BattleGround.Front(garrison.FrontAngle, Attackers(garrison),
                    Mathf.Atan2(-swarm.Direction.y, -swarm.Direction.x), swarm.Count);
            }
            crew.Clear();
            Vector2 velocity = default;
            for (int i = 0; i < swarm.Count; i++)
            {
                Dot dot = RentDot();
                dot.Position = swarm.Position(i);
                dot.Velocity = swarm.Velocity(i);
                dot.Heading = swarm.Heading(i);
                dot.Turning = swarm.Turning(i);
                dot.Roll = swarm.Roll(i);
                dot.Thrust = swarm.Thrust(i);
                dot.Low = swarm.Lower(i);
                dot.Heat = swarm.Heat(i);
                dot.Shown = 1f;
                dot.Tint = tint;
                dot.Fleet = fleet.Id;
                dot.Wake = swarm.Wake(i);
                swarm.Wake(i) = 0;
                TakeOff(dot, world);
                velocity += dot.Velocity / swarm.Count;
                garrison.Coming.Add(dot);
                crew.Add(dot.Flown);
            }
            SetSpace(garrison, world, Mathf.Max(garrison.Stationed.Count, swarm.Count));
            Vector2 way = swarm.Direction;
            garrison.Flights.Enter(crew, defends, ToPoint(way),
                Mathf.Max(0.3f, Vector2.Dot(velocity, way)), Mathf.Max(0f, (float)fleet.Remaining), swarm.Flights);
            garrison.Rerank = true;
        }

        // How many attackers there are at a world, those included who are about to arrive.
        static int Attackers(Garrison garrison)
        {
            int attackers = garrison.Arriving.Count;
            foreach (Dot dot in garrison.Coming)
                if (!dot.Flown.Flight.Defends) attackers++;
            return attackers;
        }

        // Whether a fleet belongs to a world, or will once it has arrived, or comes to fight for it.
        static bool Defends(Faction faction, Node node)
        {
            if (node.Battle != null) return faction != node.Battle.Arriving;
            return node.Darts <= 0 || node.Occupant == faction;
        }

        // Tells the flights of a world how much room they have.
        void SetSpace(Garrison garrison, WorldView world, int dots)
        {
            float ring = 0f, pace = 0f;
            int used = DartFormations.Lanes(dots), count = 0;
            for (int l = 0; l < used; l++)
            {
                OrbitLane lane = LaneOf(world, l, dots, elapsed);
                ring += lane.Count * lane.Radius;
                pace += lane.Count * lane.Speed;
                count += lane.Count;
            }
            if (count == 0) return;
            garrison.Flights.Set(new FlightSpace
            {
                Orbit = world.Orbit,
                Ring = ring / count,
                Clear = world.BodyRadius + 0.8f * style.DartLength,
                Way = pace > 0f ? 1f : -1f,
                Pace = Mathf.Abs(pace / count) * ring / count
            });
            TellWhoCircles(garrison);
        }

        // Those who are on their way into the orbit leave room for the ones who circle there already.
        void TellWhoCircles(Garrison garrison)
        {
            circling.Clear();
            foreach (Dot dot in garrison.Stationed)
                if (!dot.Flying && dot.Lane >= 0) circling.Add(dot.Angle);
            garrison.Flights.Reside(circling);
        }

        // Has a dot go on from a place in the plane of the orbit, by angle and distance.
        static void Follow(Dot dot, Vector2 place, Vector2 velocity)
        {
            dot.Angle = Mathf.Atan2(place.y, place.x);
            dot.Radius = Mathf.Max(place.magnitude, 1e-3f);
            dot.AngleSpeed = (place.x * velocity.y - place.y * velocity.x) / (dot.Radius * dot.Radius);
            dot.RadiusSpeed = Vector2.Dot(place, velocity) / dot.Radius;
        }

        // Has a dot go by its place in the plane of the orbit from now on, where it is and as fast as it is: one that
        // flies in a flight, or one whose way into its orbit ends early.
        static void LetGo(Dot dot, WorldView world)
        {
            if (!dot.Flying && !dot.Carrying) return;
            dot.Carrying = false;
            WorldOrbit orbit = world.Orbit;
            Follow(dot, DartFormations.PlaceAt(orbit, dot.Position - world.Position, dot.Laid),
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
        /// Shows the casualties of one step of a battle. Each side loses dots until it has as many as its remaining Darts
        /// call for, each with an explosion, which may come a moment sooner or later than this, just as a shot gets there.
        /// A fleet too large to lose a dot now gets an explosion among its dots now and then instead.
        /// </summary>
        public void BattleCasualties(Battle battle, int pairs)
        {
            if (match == null || pairs <= 0) return;

            Garrison garrison = garrisons[battle.NodeId];
            if (!IsReckoned(garrison, battle)) Reckon(garrison, battle, pairs, true);
            if (garrison.Stationed.Count <= garrison.Holding.Of(battle.StationedDarts))
                Flash(garrison, garrison.Stationed, battle, true, ref garrison.StationedFlashIn);
            if (garrison.Arriving.Count <= garrison.Attacking.Of(battle.ArrivingDarts))
                Flash(garrison, garrison.Arriving, battle, false, ref garrison.ArrivingFlashIn);
        }

        // Whether it is settled how many dots each side is to lose, as the battle stands.
        static bool IsReckoned(Garrison garrison, Battle battle) => garrison.Battle == battle && garrison.Reckoned == battle.Reckonings;

        // Settles it, for as many Darts more than there are now.
        void Reckon(Garrison garrison, Battle battle, int more, bool asTheyAre)
        {
            garrison.Battle = battle;
            garrison.Reckoned = battle.Reckonings;
            garrison.Holding = Hulls(battle, battle.Stationed, more, asTheyAre ? garrison.Stationed.Count : 0);
            garrison.Attacking = Hulls(battle, battle.Arriving, more, asTheyAre ? garrison.Arriving.Count : 0);
        }

        BattleHulls Hulls(Battle battle, Faction side, int more, int dots)
        {
            int darts = battle.DartsOf(side) + more, left = battle.SurvivorsOf(side);
            if (dots == 0) dots = DartFormations.StationedDots(darts, display);
            return new BattleHulls(darts, left, dots, DartFormations.StationedDots(left, display));
        }

        /// <summary>
        /// Ends the battle formations at a world. Whoever is left is the stationed fleet from now on and
        /// drifts back into orbit from where it fought.
        /// </summary>
        public void BattleEnded(BattleReport report)
        {
            if (match == null) return;
            Garrison garrison = garrisons[report.NodeId];
            int stationed = report.Winner == report.Stationed ? report.Survivors : 0;
            int arriving = report.Winner == report.Arriving ? report.Survivors : 0;
            if (garrison.Battle != null && IsReckoned(garrison, garrison.Battle))
            {
                // Whoever has yet to fall can't wait for a shot any more.
                Fall(garrison, garrison.Stationed, garrison.Battle, true, garrison.Holding.Of(stationed), 0f, false);
                Fall(garrison, garrison.Arriving, garrison.Battle, false, garrison.Attacking.Of(arriving), 0f, false);
            }
            Cease(garrison);
            garrison.Rerank = garrison.Decided = true;
            garrison.Battle = null;
            garrison.Reckoned = 0;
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

        // Has everyone fall whose time has come: with the shot that was meant for them, or once it is too late for one.
        void Fall(Garrison garrison, List<Dot> dots, Battle battle, bool stationed, int target, float within, bool wait)
        {
            while (dots.Count > 0)
            {
                FlownDart fallen = garrison.Flights.Losses.Fallen(stationed, dots.Count - target,
                    effects.Bolts.LastStruck(battle, stationed), within, wait);
                if (fallen == null && (wait || dots.Count <= target)) return;
                int index = dots.Count - 1;
                while (index > 0 && fallen != null && dots[index].Flown != fallen) index--;
                Dot dot = dots[index];
                if (!effects.Bolts.TakeKill(dot.Id, out Vector2 direction))
                {
                    WorldView world = worlds[battle.NodeId];
                    // No shot gets at one behind its world, and nobody sees that one go.
                    if (dot.Behind && Vector2.Distance(dot.Position, world.Position) < world.BodyRadius)
                    {
                        garrison.Rerank = true;
                        Vanish(garrison, dots, index, Palette.Of(stationed ? battle.Stationed : battle.Arriving), world);
                        continue;
                    }
                    direction = Outward(garrison, stationed);
                }
                Color paint = Palette.Of(stationed ? battle.Stationed : battle.Arriving).linear;
                effects.Explode(dot.Position, dot.Velocity, direction, paint, true, style.DotRadius);
                BlastSound(garrison, dot.Position);
                garrison.Rerank = true;
                dots[index] = dots[dots.Count - 1];
                dots.RemoveAt(dots.Count - 1);
                Burn(garrison, dot, direction, paint);
            }
        }

        // Leaves the hull of one shot down to fly on, thrown round by the hit, until the fireball has swallowed it.
        void Burn(Garrison garrison, Dot dot, Vector2 push, Color tint)
        {
            Vector2 way = dot.Velocity.normalized;
            float across = way.x * push.y - way.y * push.x;
            dot.Tumble = Mathf.Sign(across) * (0.5f + 5f * Mathf.Abs(across));
            dot.HitAt = elapsed;
            dot.Tint = tint;
            dot.Thrust = default;
            dot.Guns.Cancel();
            dot.Flown.Leave();
            garrison.Leaving.Add(dot);
        }

        // Tears a little off a hull, but only where a shot has just struck.
        void Flash(Garrison garrison, List<Dot> dots, Battle battle, bool stationed, ref float flashIn)
        {
            if (flashIn > 0f) return;
            Dot dot = Find(dots, effects.Bolts.LastStruck(battle, stationed));
            if (dot == null) return;
            effects.Explode(dot.Position + Random.insideUnitCircle * 0.05f, dot.Velocity, Outward(garrison, stationed), default,
                false, style.DotRadius);
            BlastSound(garrison, dot.Position);
            flashIn = Random.Range(0.1f, 0.2f);
        }

        // Away from the enemy.
        static Vector2 Outward(Garrison garrison, bool stationed) => DartFormations.Polar(garrison.FrontAngle, stationed ? -1f : 1f);

        static Dot Find(List<Dot> dots, int id)
        {
            if (id == 0) return null;
            foreach (Dot dot in dots)
                if (dot.Id == id) return dot;
            return null;
        }

        void BlastSound(Garrison garrison, Vector2 position)
        {
            if (sounds == null || garrison.BlastSoundIn > 0f) return;

            sounds.DartDestroyed(position, Random.Range(0.65f, 1f));
            garrison.BlastSoundIn = Random.Range(0.8f, 1.3f) / Mathf.Max(0.5f, maxBlastSounds);
        }

        // Shots go both ways across the gap while both sides have dots to fire and to be fired at. They
        // decide nothing: the match removes the Darts, a pair at a time.
        void Fight(Garrison garrison, Battle battle, WorldOrbit orbit, float deltaTime)
        {
            garrison.ShotSoundIn -= deltaTime;
            garrison.BlastSoundIn -= deltaTime;
            garrison.StationedFlashIn -= deltaTime;
            garrison.ArrivingFlashIn -= deltaTime;

            int stationedLeft = garrison.Holding.Of(battle.StationedDarts), arrivingLeft = garrison.Attacking.Of(battle.ArrivingDarts);
            Fall(garrison, garrison.Stationed, battle, true, stationedLeft, 0.5f * deltaTime, true);
            Fall(garrison, garrison.Arriving, battle, false, arrivingLeft, 0.5f * deltaTime, true);
            int stationed = garrison.Stationed.Count;
            int arriving = garrison.Arriving.Count;
            if (stationed == 0 || arriving == 0) return;

            BattleLosses losses = garrison.Flights.Losses;
            Foresee(battle, battle.Stationed, garrison.Holding);
            losses.Expect(true, stationed - stationedLeft, falls);
            Foresee(battle, battle.Arriving, garrison.Attacking);
            losses.Expect(false, arriving - arrivingLeft, falls);

            float rate = Mathf.Min(maxShotsPerSecond, 3f + 1.9f * Mathf.Sqrt(stationed + arriving));
            garrison.ShotIn -= deltaTime;
            while (losses.Fires(0.5f * deltaTime, out BattleShot kill))
            {
                // The others hold their fire for it a little.
                garrison.ShotIn += Random.Range(0.25f, 0.75f) / rate;
                Shoot(garrison, battle, orbit, kill);
            }
            BattleGuns guns = garrison.Flights.Guns;
            for (int guard = 0; garrison.ShotIn <= 0f && guard < 8; guard++)
            {
                garrison.ShotIn += Random.Range(0.5f, 1.5f) / rate;
                float speed = Random.Range(4.5f, 6.5f);
                FlownDart gun = garrison.Charging;
                garrison.Charging = guns.Next();
                if (gun == null) continue;
                Dot shooter = Find(gun.Flight != null && gun.Flight.Defends ? garrison.Stationed : garrison.Arriving, gun.Id);
                // It may have turned away in the meantime.
                if (shooter == null || !guns.Bears(gun, shooter.Guns.Barrel == 0 ? 1f : -1f, speed, out BattleShot shot)) continue;
                Shoot(garrison, battle, orbit, shot);
            }

            garrison.ShotIn = Mathf.Clamp(garrison.ShotIn, 0f, 0.3f); // a long frame is not made up with a volley
            Charge(garrison, garrison.Stationed);
            Charge(garrison, garrison.Arriving);
        }

        // In how many seconds the next dots of a side are to fall, one after another.
        void Foresee(Battle battle, Faction side, in BattleHulls hulls)
        {
            falls.Clear();
            int darts = battle.DartsOf(side);
            for (int fewer = 1; ; fewer++)
            {
                int losses = hulls.LossesUntil(darts, fewer);
                if (losses == 0) return;
                double due = battle.TimeToLoss(side, losses);
                if (!BattleLosses.Foresee((float)due, falls.Count)) return;
                falls.Add((float)due);
            }
        }

        void Shoot(Garrison garrison, Battle battle, WorldOrbit orbit, in BattleShot shot)
        {
            Dot shooter = Find(shot.Defends ? garrison.Stationed : garrison.Arriving, shot.Gun.Id);
            if (shooter == null) return;
            Vector2 world = worlds[battle.NodeId].Position;
            effects.Bolts.Shoot(battle, shot.Defends, shooter.Position, shooter.Velocity, shooter.Pose(orbit), Size(shooter),
                shooter.Guns.Barrel, world, world + ToVector(shot.Aim), shot.Takes, shot.Kills ? shot.Target : null);
            shooter.Guns.Fire();
            if (sounds == null || garrison.ShotSoundIn > 0f) return;
            sounds.Shot(shooter.Position, Random.Range(0.55f, 0.95f));
            garrison.ShotSoundIn = Random.Range(0.75f, 1.35f) / Mathf.Max(0.5f, maxShotSounds);
        }

        // Has the guns that are about to fire glow.
        static void Charge(Garrison garrison, List<Dot> dots)
        {
            foreach (Dot dot in dots)
                dot.Guns.Prepare(dot.Flown == garrison.Charging ? garrison.ShotIn : garrison.Flights.Losses.FiresIn(dot.Flown));
        }

        // Nobody fires any more.
        static void Cease(Garrison garrison)
        {
            garrison.Charging = null;
            garrison.Flights.Losses.Clear();
            garrison.Flights.Guns.Clear();
            foreach (Dot dot in garrison.Stationed) dot.Guns.Cancel();
            foreach (Dot dot in garrison.Arriving) dot.Guns.Cancel();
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
            wakes.Begin(style.Look, deltaTime);
            FindApproaches();
            if (deltaTime > 0f) HandOverFleets();
            for (int n = 0; n < garrisons.Length; n++)
                DrawGarrison(n, elapsed, deltaTime, playing);
            DrawTransits();
            effects.Draw(batch, style.DotRadius);
            bodies.End();
            wakes.End();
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
                garrison.Attackers = transit.Swarm.Count;
                garrison.AttackingDarts = fleet.Darts;
                garrison.ApproachAngle = Mathf.Atan2(-transit.Swarm.Direction.y, -transit.Swarm.Direction.x);
            }
        }

        // A fleet about to arrive forms its flights once it flies level, so that they come in lined up.
        void HandOverFleets()
        {
            foreach (Transit transit in transits.Values)
            {
                if (transit.Handed || transit.Fleet.Remaining > transit.Swarm.LevelSeconds) continue;
                Garrison garrison = garrisons[transit.Fleet.TargetId];
                Node node = match.Nodes[transit.Fleet.TargetId];
                // One that has no part in the battle there waits outside until it is over.
                if (node.Battle != null && !node.Battle.Involves(transit.Fleet.Faction)) continue;
                // No more fly in at once than there is room for. The others follow as they arrive.
                if (garrison.Coming.Count + transit.Swarm.Count > DartDisplay.MostDotsAllowed) continue;
                // Only the first of several hostile fleets knows whom it meets.
                if (!Defends(transit.Fleet.Faction, node) && node.Battle == null
                    && garrison.ApproachIn != (float)transit.Fleet.Remaining) continue;
                HandOver(transit);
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
            bool frozen = deltaTime <= 0f;
            int stationedDots = fighting ? 0 : DartFormations.StationedDots(node.Darts, display);
            int arrivingDots = 0;
            // In a battle only shots make them fewer, unless the Sandbox changes how many there are.
            bool recount = !fighting;
            if (fighting)
            {
                recount = garrison.Recounts || !IsReckoned(garrison, battle);
                if (recount) Reckon(garrison, battle, 0, false);
                stationedDots = garrison.Holding.Of(battle.StationedDarts);
                arrivingDots = garrison.Attacking.Of(battle.ArrivingDarts);
            }
            garrison.Recounts = false;
            garrison.Defenders = stationedDots;
            if (recount)
            {
                bool exact = fighting || frozen && stationedDots != garrison.CalledFor;
                if (exact || garrison.Stationed.Count < stationedDots)
                    Resize(garrison, garrison.Stationed, stationedDots, stationedColor, world, formed, true, frozen);
                else if (!formed) Thin(garrison, stationedDots, stationedColor, world, deltaTime);
                Resize(garrison, garrison.Arriving, arrivingDots, arrivingColor, world, true, false, frozen);
            }
            garrison.CalledFor = stationedDots;
            garrison.Rerank |= formed != garrison.Formed || garrison.Stationed.Count != garrison.Stands
                || garrison.Arriving.Count != garrison.Attacks;
            garrison.Stands = garrison.Stationed.Count;
            garrison.Attacks = garrison.Arriving.Count;
            if (garrison.Formed && !formed) garrison.Returning = JoiningSeconds;
            garrison.Returning = Mathf.Max(0f, garrison.Returning - deltaTime);
            garrison.Apart = Mathf.MoveTowards(garrison.Apart, garrison.Returning > 0f ? 1f : 0f, deltaTime / 0.8f);
            garrison.Formed = formed;
            garrison.Clearance = 0f;

            if (garrison.Rerank) GiveOrders(garrison, node, world, formed);
            if (formed) TellWhoCircles(garrison);
            garrison.Flights.Fly(deltaTime);
            if (formed)
            {
                FlySide(garrison.Stationed, world, deltaTime, true, battle);
                garrison.Clearance = Mathf.Max(garrison.Clearance, garrison.Flights.ReachBelow(0.95f) + 0.48f);
            }
            else OrbitSide(garrison, garrison.Stationed, world, time, deltaTime);
            FlySide(garrison.Arriving, world, deltaTime, false, battle);
            FlySide(garrison.Coming, world, deltaTime, false, null);
            garrison.Rerank = false;
            // The count gives way to a formation smoothly, and stands still over a fleet that comes and goes.
            garrison.CountBelow = frozen || garrison.CountBelow == 0f ? garrison.Clearance
                : Mathf.Lerp(garrison.Clearance, garrison.CountBelow, Mathf.Exp(-7f * deltaTime));
            world.PlaceCount(garrison.CountBelow);
            if (fighting && playing && deltaTime > 0f) Fight(garrison, battle, world.Orbit, deltaTime);
            if (!playing) Cease(garrison);

            if (world.GlobeRadius > 0f) bodies.HideBehind(world.Position, world.GlobeRadius);
            DrawSide(garrison.Stationed, world.Orbit, deltaTime, stationedColor.linear);
            DrawSide(garrison.Arriving, world.Orbit, deltaTime, arrivingColor.linear);
            for (int i = 0; i < garrison.Coming.Count; i++) DrawBody(garrison.Coming[i], world.Orbit, deltaTime, garrison.Coming[i].Tint);
            DrawLeaving(garrison, world.Orbit, deltaTime);
        }

        // Has those who are more than their Darts call for, as after two fleets have come together, go one at a time beyond
        // their world, where nobody sees it.
        void Thin(Garrison garrison, int target, Color color, WorldView world, float deltaTime)
        {
            List<Dot> dots = garrison.Stationed;
            garrison.Surplus = dots.Count > target ? garrison.Surplus + deltaTime : 0f;
            garrison.ThinsIn = Mathf.Max(0f, garrison.ThinsIn - deltaTime);
            if (dots.Count <= target) return;
            if (garrison.Surplus > ThinsWithin)
            {
                Retire(garrison, dots, target, color);
                return;
            }
            if (garrison.ThinsIn > 0f) return;
            int hidden = -1;
            bool globe = world.GlobeRadius > 0f;
            float least = globe ? world.GlobeRadius - 0.6f * style.DartLength : world.BodyRadius;
            for (int i = 0; i < dots.Count; i++)
            {
                Dot dot = dots[i];
                float off = Vector2.Distance(dot.Position, world.Position);
                if (!dot.Behind || dot.Flying || off >= least) continue;
                least = off;
                hidden = i;
            }
            if (hidden < 0) return;
            Vanish(garrison, dots, hidden, color, world);
            garrison.ThinsIn = ThinsEvery;
            garrison.Surplus = 0f;
        }

        // Has one go that is beyond its world: at once behind a globe, and fading out behind an asteroid, which hides less.
        void Vanish(Garrison garrison, List<Dot> dots, int index, Color color, WorldView world)
        {
            if (world.GlobeRadius > 0f)
            {
                Return(dots[index]);
                dots.RemoveAt(index);
            }
            else Fade(garrison, dots, index, color.linear, 0f);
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
            for (int faded = 0; dots.Count > target; faded++) Fade(garrison, dots, dots.Count - 1, tint, 0.03f * faded);
        }

        // Has one fade out where it is, a moment later than now.
        static void Fade(Garrison garrison, List<Dot> dots, int index, Color tint, float later)
        {
            Dot dot = dots[index];
            dots.RemoveAt(index);
            dot.Guns.Cancel();
            dot.Tint = tint;
            dot.Flown.Leave();
            dot.Thrust = default;
            dot.Shown = Mathf.Min(dot.Shown, 1f) + later;
            garrison.Leaving.Add(dot);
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
            garrison.Rerank |= Park(dots, world);
            if (garrison.Rerank) ShareLanes(garrison, dots, world, deltaTime);
            if (deltaTime <= 0f) return;

            float settle = 2f * settleSeconds;
            bool separate = garrison.Apart > 0f;
            float decay = Mathf.Exp(-10f * deltaTime);
            for (int i = 0; i < dots.Count; i++)
            {
                Dot dot = dots[i];
                if (dot.Flying)
                {
                    Copy(dot, center, deltaTime);
                    if (separate) contacts.Set(i, center + DartFormations.PlaceAt(orbit, dot.Position - center, dot.Laid), default, dot.Low);
                    continue;
                }
                dot.Shown = Mathf.MoveTowards(dot.Shown, 1f, deltaTime * 7f);
                if (dot.Carrying)
                {
                    Join(dot, world, dots.Count, deltaTime);
                    if (separate) contacts.Set(i, center + DartFormations.PlaceAt(orbit, dot.Position - center, 1f), default, dot.Low);
                    continue;
                }
                float previous = dot.Angle;
                float bend = Bend(orbit, dot, out _);
                dot.Radius = Mathf.SmoothDamp(dot.Radius, Circle(dot, lanes[dot.Lane], dots.Count, deltaTime),
                    ref dot.RadiusSpeed, settle, Mathf.Infinity, deltaTime);
                Lay(dot, 1f, settle, deltaTime);
                // Turning with the path is not a turn to catch up with.
                float turned = dot.Angle - previous + Bend(orbit, dot, out float heading) - bend;
                dot.Heading += turned;
                dot.Turning = turned / deltaTime;
                dot.Previous = dot.Position;
                // Ships keep their distance in the plane they share, where neighbouring lanes
                // are as far apart in front of the world as beside it.
                dot.Separation *= decay;
                dot.Position = center + DartFormations.Polar(dot.Angle, dot.Radius) + dot.Separation;
                Correct(dot, orbit, time, deltaTime);
                dot.Wanted = heading;
                if (separate) contacts.Set(i, dot.Position, dot.Separation, dot.Low);
            }

            // Coming into an orbit there is time to give way gently.
            float firmness = 8f * garrison.Apart;
            if (separate) contacts.Separate(dots.Count, style.DartLength, firmness, deltaTime);
            for (int i = 0; i < dots.Count; i++)
            {
                Dot dot = dots[i];
                if (dot.Flying)
                {
                    dot.Flown.Push = default;
                    if (!separate) continue;
                    contacts.Read(i, out _, out Vector2 shift);
                    // They are kept apart in the plane of the orbit, but it flies on the map.
                    shift = DartFormations.Seen(orbit, shift, dot.Laid);
                    dot.Flown.Push = Pushed(shift / (1f - Mathf.Exp(-firmness * deltaTime)));
                    continue;
                }
                if (dot.Carrying)
                {
                    // It gives way by the way it flies, so that is all it has to know.
                    dot.Crowded = default;
                    if (separate) contacts.Read(i, out _, out dot.Crowded);
                    dot.Crowded /= Mathf.Max(1e-3f, 1f - Mathf.Exp(-firmness * deltaTime));
                    dot.Carrying = !dot.Entry.Done || dot.Pace.Joining || dot.Laid < 1f;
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
            }
        }

        // How hard those too close push a dot, from how far it would have to move to be clear of them. Its flight keeps
        // it clear of the others, so this is only for those who cross.
        static Point Pushed(Vector2 apart) => ToPoint(Vector2.ClampMagnitude(apart * 30f, 2f));

        // Shows a dot as it flies in its flight, on the map instead of in the plane of the orbit.
        void Copy(Dot dot, Vector2 center, float deltaTime)
        {
            ref DartPilot pilot = ref dot.Flown.Pilot;
            dot.Previous = dot.Position;
            // It corrects its place in the orbit gradually again once it is back there.
            dot.Sway = default;
            dot.Settled = 0f;
            // Only the hull leans as it does in the orbit.
            Lay(dot, dot.Flown.Flight.Circles ? 1f : 0f, settleSeconds, deltaTime);
            dot.Position = center + ToVector(pilot.Position);
            dot.Behind = dot.Flown.Beyond;
            dot.Velocity = ToVector(pilot.Velocity);
            dot.Heading = pilot.Heading;
            dot.Turning = pilot.Turn;
            dot.HeadingSpeed = 0f;
            dot.Roll = pilot.Roll;
            dot.Thrust = dot.Flown.Thrust;
            dot.Heat = Mathf.Max(dot.Heat, (float)dot.Thrust.Main);
            dot.Shown = Mathf.MoveTowards(dot.Shown, 1f, deltaTime * 7f);
        }

        // Has the flights that circle their world with the rest break up, to take places in its lanes.
        bool Park(List<Dot> dots, WorldView world)
        {
            bool parks = false;
            foreach (Dot dot in dots)
            {
                if (!dot.Flying || !WorldFlights.Parked(dot.Flown.Flight)) continue;
                dot.Joins = parks = true;
            }
            if (!parks) return false;
            foreach (Dot dot in dots)
            {
                if (!dot.Joins) continue;
                dot.Flown.Leave();
                Enter(dot, world, dot.Velocity);
            }
            return true;
        }

        // Puts a dot where its place in the plane of the orbit is seen.
        static void Show(Dot dot, WorldView world, Vector2 place, float deltaTime)
        {
            WorldOrbit orbit = world.Orbit;
            dot.Position = world.Position + DartFormations.Seen(orbit, place, dot.Laid) + dot.Sway;
            dot.Behind = DartFormations.Behind(orbit, place, dot.Laid);
            dot.Velocity = Vector2.ClampMagnitude((dot.Position - dot.Previous) / deltaTime, 6f);
        }

        // Shows a side of a battle, or a fleet that gets ready for one or is about to land, as its flights fly.
        void FlySide(List<Dot> dots, WorldView world, float deltaTime, bool stationed, Battle battle)
        {
            if (deltaTime <= 0f) return;
            Vector2 center = world.Position;
            for (int i = 0; i < dots.Count; i++)
            {
                Dot dot = dots[i];
                if (dot.Flying) Copy(dot, center, deltaTime);
                contacts.Set(i, dot.Position, default, dot.Low);
            }

            // They push each other aside instead of being moved apart, so that nobody jolts.
            contacts.Separate(dots.Count, style.DartLength * 0.8f, float.PositiveInfinity, deltaTime);
            bool trace = battle != null && ShotsInFlight > 0;
            for (int i = 0; i < dots.Count; i++)
            {
                Dot dot = dots[i];
                contacts.Read(i, out _, out Vector2 apart);
                dot.Flown.Push = Pushed(apart);
                if (trace) effects.Bolts.Track(i, dot.Id, dot.Previous, dot.Position, dot.Heading, dot.Roll, Size(dot));
            }
            if (trace) effects.Bolts.Trace(battle, stationed, dots.Count, deltaTime);
        }

        // Tells the flights at a world what to do, after a fleet has come in sight, arrived or left or a battle has
        // begun or ended. Whoever is on the way there already flies on.
        void GiveOrders(Garrison garrison, Node node, WorldView world, bool formed)
        {
            WorldFlights flights = garrison.Flights;
            SetSpace(garrison, world, Mathf.Max(garrison.Stationed.Count, garrison.Coming.Count));
            foreach (Dot dot in garrison.Stationed) flights.Side(dot.Flown, true);
            foreach (Dot dot in garrison.Arriving) flights.Side(dot.Flown, false);
            foreach (Dot dot in garrison.Coming) flights.Side(dot.Flown, Defends(transits[dot.Fleet].Fleet.Faction, node));
            if (!formed)
            {
                garrison.LaidOut = garrison.Decided = false;
                flights.GoHome(true);
                flights.Land(true);
                return;
            }

            int attackers = Attackers(garrison);
            int defenders = garrison.Stationed.Count + garrison.Arriving.Count + garrison.Coming.Count - attackers;
            if (node.Battle == null) attackers = Mathf.Max(attackers, garrison.Attackers);

            // The next battle gets a place of its own, also at the same front, and so does one that has grown too large
            // for the place it has.
            bool again = false;
            if (!garrison.LaidOut || garrison.Decided || Mathf.Abs(Turn(garrison.LaidOutFor, garrison.FrontAngle)) > 0.3f
                || !flights.HasRoomFor(defenders, attackers))
            {
                again = garrison.LaidOut;
                garrison.LaidOut = true;
                garrison.Decided = false;
                garrison.LaidOutFor = garrison.FrontAngle;
                flights.Prepare(garrison.FrontAngle, world.BodyRadius, defenders, attackers,
                    node.Battle != null ? 0f : garrison.ApproachIn);
            }

            int stationed = node.Battle != null ? node.Battle.StationedDarts : node.Darts;
            int arriving = node.Battle != null ? node.Battle.ArrivingDarts : garrison.AttackingDarts;
            double ends = node.Battle != null ? node.Battle.Remaining
                : garrison.ApproachIn + match.BattleTiming.Duration(stationed, arriving);
            flights.Expect((float)ends, DartFormations.StationedDots(Battle.Survivors(stationed, arriving), display),
                DartFormations.StationedDots(Battle.Survivors(arriving, stationed), display));

            // Those in orbit set out from it. New ones have been stood in front of the enemy.
            crew.Clear();
            foreach (Dot dot in garrison.Stationed)
            {
                if (dot.Flying || dot.Lane < 0 && !dot.Joins) continue;
                TakeOff(dot, world);
                crew.Add(dot.Flown);
            }
            flights.Scramble(crew);
            Muster(garrison, garrison.Stationed, world, true);
            Muster(garrison, garrison.Arriving, world, false);
            flights.Engage(true, again);
            flights.Engage(false, again);
        }

        // Has those who stand in a formation fly from there.
        void Muster(Garrison garrison, List<Dot> dots, WorldView world, bool stationed)
        {
            crew.Clear();
            Vector2 way = DartFormations.Polar(garrison.FrontAngle, stationed ? 1f : -1f);
            foreach (Dot dot in dots)
            {
                if (dot.Flying) continue;
                dot.Velocity = 1.5f * way;
                dot.Heading = Mathf.Atan2(way.y, way.x);
                TakeOff(dot, world);
                crew.Add(dot.Flown);
            }
            garrison.Flights.Enter(crew, stationed, ToPoint(way), 1.5f);
        }

        // Has a dot fly freely over the map from now on, from where it is and as fast as it is.
        static void TakeOff(Dot dot, WorldView world)
        {
            FlownDart flown = dot.Flown;
            flown.Id = dot.Id;
            flown.Here = dot.Fleet == 0;
            flown.Beyond = dot.Behind;
            flown.Pilot = new DartPilot
            {
                Position = ToPoint(dot.Position - world.Position),
                Velocity = ToPoint(dot.Velocity),
                Heading = dot.Heading,
                Turn = dot.Turning + dot.HeadingSpeed * Mathf.Deg2Rad,
                Roll = dot.Roll,
                Burn = (float)dot.Thrust.Main
            };
            dot.Lane = -1;
            dot.Joins = dot.Fresh = false;
            dot.Carrying = false;
            dot.LaidSpeed = 0f;
            dot.Separation = dot.Giving = dot.Sway = default;
        }

        static Point ToPoint(Vector2 v) => new Point(v.x, v.y);
        static Vector2 ToVector(Point p) => new Vector2(p.X, p.Y);

        // Gives everyone stationed here a place in orbit, after the fleet has grown, shrunk or come together. Those in
        // orbit already keep their lane and their order in it, and move over. So do those who have just flown in, from
        // where they are: nobody passes anybody. New Darts appear in the gaps, where there is a choice beyond the
        // world. Places are kept free for those who are still on their way.
        void ShareLanes(Garrison garrison, List<Dot> dots, WorldView world, float deltaTime)
        {
            int count = dots.Count;
            int used = DartFormations.Lanes(count);
            bool relaid = garrison.Lanes != used;
            garrison.Lanes = used;
            for (int l = 0; l < used; l++) room[l] = lanes[l].Count;
            const int Displaced = DartFormations.MostLanes;
            for (int i = 0; i < count; i++)
            {
                Dot dot = dots[i];
                if (dot.Joins) dot.Lane = Displaced;
                if (dot.Lane < 0) continue;
                if (relaid || dot.Lane == Displaced || room[dot.Lane] == 0) dot.Lane = Displaced;
                else room[dot.Lane]--;
            }
            for (int i = 0; i < count; i++)
            {
                Dot dot = dots[i];
                if (dot.Lane != Displaced) continue;
                dot.Lane = Nearest(dot.Radius, used);
                room[dot.Lane]--;
                // One parked here changes lanes as those do who fly in. One that still flies in just makes for another one.
                if (!dot.Joins && !dot.Carrying) Enter(dot, world, Passing(dot, world.Orbit));
            }

            float beyond = world.Orbit.Lean + 0.5f * Mathf.PI;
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
                    if (dots[i].Lane == l) ring.Keep(i, dots[i].Angle - turn - lane.Spread * dots[i].Along);
                }
                while (ring.Count < lane.Count) ring.Open(rather - turn);
                ring.Space(Mathf.Sign(lane.Speed));
                for (int p = 0; p < ring.Count; p++)
                {
                    if (ring.Dart(p) == OrbitRing.Nobody) continue;
                    Dot dot = dots[ring.Dart(p)];
                    if (dot.Joins) dot.Pace = new OrbitPace { Joining = true };
                    dot.Joins = false;
                    Rehome(dot, lane, turn, ring.Home(p));
                }
                Admit(dots, l, turn, world);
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

        // Has new Darts appear in the places just opened in a lane.
        void Admit(List<Dot> dots, int number, float turn, WorldView world)
        {
            OrbitLane lane = lanes[number];
            float way = lane.Speed < 0f ? -1f : 1f;
            int next = 0;
            for (int p = 0; p < ring.Count; p++)
            {
                if (ring.Dart(p) != OrbitRing.Nobody) continue;
                while (next < dots.Count && !(dots[next].Fresh && dots[next].Lane < 0)) next++;
                if (next == dots.Count) return;
                Dot taker = dots[next];
                ring.Give(p, next);
                taker.Lane = number;
                taker.Fresh = false;
                taker.Home = ring.Home(p) + lane.Spread * taker.Along;
                taker.Pace = new OrbitPace { Ahead = way * (ring.Angle(p) - taker.Home) };
                taker.Angle = ring.Angle(p) + turn;
                Park(taker, lane, dots.Count);
                Settle(taker, world, true, false);
            }
        }

        // Has a Dart make its way into its lane from wherever it is and however it flies, to go on along it. Which one that
        // is may not be settled yet, but the lanes of a world go round the same way.
        void Enter(Dot dot, WorldView world, Vector2 velocity)
        {
            dot.Entry = new LaneEntry(world.Orbit, ToPoint(dot.Position - world.Position), ToPoint(velocity), dot.Heading,
                dot.Turning + dot.HeadingSpeed * Mathf.Deg2Rad, dot.Roll, lanes[0].Speed);
            dot.Carrying = true;
            dot.Angle = dot.Entry.Angle;
            dot.Radius = dot.Entry.Radius;
            dot.AngleSpeed = dot.Entry.AngleSpeed;
            dot.RadiusSpeed = dot.Entry.RadiusSpeed;
            dot.HeadingSpeed = 0f;
            dot.Settled = 0f;
            dot.Crowded = dot.Separation = dot.Giving = dot.Sway = default;
        }

        // How fast one parked in orbit moves over the map.
        static Vector2 Passing(Dot dot, in WorldOrbit orbit)
        {
            return DartFormations.Seen(orbit, dot.Radius * dot.AngleSpeed * DartFormations.Polar(dot.Angle + 0.5f * Mathf.PI, 1f)
                + DartFormations.Polar(dot.Angle, dot.RadiusSpeed), 1f);
        }

        // Flies a dot on towards its lane. It gives way to others by flying a little faster or slower and a little
        // further in or out, never by moving sideways.
        void Join(Dot dot, WorldView world, int count, float deltaTime)
        {
            WorldOrbit orbit = world.Orbit;
            OrbitLane lane = lanes[dot.Lane];
            Vector2 outward = DartFormations.Polar(dot.Angle, 1f);
            float ahead = (lane.Speed < 0f ? -1f : 1f) * (outward.x * dot.Crowded.y - outward.y * dot.Crowded.x);
            dot.Pace.Speed += Mathf.Clamp(30f * ahead, -1f, 1f) * deltaTime / dot.Radius;
            dot.Entry.Calm(orbit, ref dot.Pace, lane.Speed, deltaTime);
            float radius = Circle(dot, lane, count, deltaTime);
            float aside = 6f * Vector2.Dot(dot.Crowded, outward) * DartFormations.Seen(orbit, outward, 1f).magnitude;
            dot.Entry.Fly(orbit, dot.Angle, dot.AngleSpeed, lane.Speed, radius, Mathf.Clamp(aside, -0.3f, 0.3f), deltaTime);
            dot.Radius = dot.Entry.Radius;
            dot.RadiusSpeed = dot.Entry.RadiusSpeed;
            // Only the hull has yet to lean as it does in the orbit.
            Lay(dot, 1f, settleSeconds, deltaTime);
            dot.Previous = dot.Position;
            dot.Position = world.Position + ToVector(dot.Entry.Position);
            dot.Velocity = ToVector(dot.Entry.Velocity);
            dot.Behind = DartFormations.Behind(orbit, DartFormations.PlaceAt(orbit, dot.Position - world.Position, 1f), 1f);
            dot.Heading = dot.Wanted = dot.Entry.Heading;
            dot.Turning = dot.Entry.Turn;
            dot.Roll = dot.Entry.Bank;
            dot.Thrust = new DartThrust(0f, 0f, 0f, Mathf.MoveTowards((float)dot.Thrust.Main, Drive(dot), 2f * deltaTime));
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

        // How much the main drive glows while a dot has to catch up with its place.
        static float Drive(Dot dot) => Mathf.Clamp01(dot.Pace.Push) * (dot.Pace.Joining ? 0.22f : 0.07f);

        // Now and then a Dart parked in orbit corrects itself: a puff of the thrusters lifts it a little out of its
        // lane, rolling, and another catches it. The main drive glows while it has to catch up with its place.
        void Correct(Dot dot, in WorldOrbit orbit, float time, float deltaTime)
        {
            bool home = !dot.Pace.Joining;
            dot.Settled = Mathf.MoveTowards(dot.Settled, home ? 1f : 0f, deltaTime / (home ? 1.2f : 0.3f));
            dot.Sway = default;
            dot.Roll = 0f;
            dot.Thrust = default;
            float main = Drive(dot);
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
            dot.Pace.Step(speed, deltaTime);
            dot.Angle = dot.Home + lane.Turn + way * dot.Pace.Ahead;
            dot.AngleSpeed = way * (speed + dot.Pace.Speed);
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
            dot.Pace.Speed = way * dot.AngleSpeed - Mathf.Abs(lane.Speed);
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
            float light = dot.HitAt < Intact ? DartEffects.HullLight(elapsed - dot.HitAt) : effects.Illumination(dot.Position);
            Vector4 weapon = effects.Bolts.Charge(dot.Guns, light);
            bodies.Add(dot.Position, pose, size, paint, dot.Low, dot.Behind, dot.Thrust, dot.Heat, weapon);
            wakes.Trail(ref dot.Wake, dot.Position, pose, size, paint, dot.Thrust.Main, dot.Behind);
            if (dot.Guns.Charge > 0f && !dot.Behind) effects.Bolts.DrawCharge(batch, dot.Position, pose, size, dot.Guns);
        }

        void DrawLeaving(Garrison garrison, WorldOrbit orbit, float deltaTime)
        {
            List<Dot> leaving = garrison.Leaving;
            for (int i = leaving.Count - 1; i >= 0; i--)
            {
                Dot dot = leaving[i];
                bool burns = dot.HitAt < Intact;
                float burnt = elapsed - dot.HitAt;
                if (!burns) dot.Shown -= deltaTime * 7f;
                if (dot.Shown <= 0f || burns && burnt >= DartEffects.HullSeconds)
                {
                    leaving[i] = leaving[leaving.Count - 1];
                    leaving.RemoveAt(leaving.Count - 1);
                    Return(dot);
                    continue;
                }

                // One shot down in this very frame has moved already.
                float step = burns ? Mathf.Min(deltaTime, burnt) : deltaTime;
                dot.Position += dot.Velocity * step;
                dot.Heading += dot.Tumble * step;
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
                if (!transit.Handed) swarm.Draw(bodies, fleet.Faction, style, wakes);
                transit.Label.transform.position = swarm.LabelPosition;
            }
        }

        // ------------------------------------------------------------------ helpers

        // Nobody flies with a dot any more once it is gone.
        void Return(Dot dot)
        {
            dot.Id = 0;
            dot.Flown.Leave();
            wakes.Release(ref dot.Wake);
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
            dot.Roll = 0f;
            dot.Thrust = default;
            dot.HitAt = Intact;
            dot.Tumble = 0f;
            dot.AngleSpeed = 0f;
            dot.RadiusSpeed = 0f;
            dot.HeadingSpeed = 0f;
            dot.Laid = 0f;
            dot.LaidSpeed = 0f;
            dot.Carrying = false;
            dot.Turning = 0f;
            dot.Joins = false;
            dot.Fleet = 0;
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
