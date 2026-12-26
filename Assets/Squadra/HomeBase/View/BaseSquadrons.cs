using System.Collections.Generic;
using Squadra.HomeBase;
using Squadra.Simulation;
using Squadra.Visuals;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The player's Darts at the base: a squadron that coasts past now and then, the pair on watch that flies out and comes
    /// home, the ones parked on the marks <c>Bay.*</c> of the places' models, and the commander's own on <c>Bay.Lead</c>.
    /// All of it follows one timetable from the time alone, on real time, whatever the game speed; so two never do something
    /// at once by chance. It allocates nothing as it runs. A place that opens later and brings bays gets its Darts by itself,
    /// and one that takes the platform of the pair on watch sends that pair off for good, with those who look after it.
    /// </summary>
    public sealed class BaseSquadrons : MonoBehaviour
    {
        const string DockPrefix = "Dock.";
        const string WalkPrefix = "Walk.";
        const string BayPrefix = "Bay.";
        // The lead's mark tells how high the cradle's four pads are, not the floor. A Dart's middle is this far above them.
        const float OverCradle = 0.015f;
        const string LeadBay = "Bay.Lead";
        const string EngineMount = "Mount.Engine";
        // The patrols' times repeat after this many rounds of the watch.
        const int RoundsInTimetable = 2;

        [Tooltip("The wheel, with the places on its docks.")]
        [SerializeField] Transform wheel;
        [Tooltip("The Dart's close-up model: front along +X, top along -Z.")]
        [SerializeField] GameObject dartModel;
        [Tooltip("The same Dart as one light mesh, front along +Z and top up, for all but the commander's.")]
        [SerializeField] Mesh farMesh;
        [Tooltip("What that and the hull of the commander's are made of; it has to allow GPU instancing.")]
        [SerializeField] Material farMaterial;
        [Tooltip("The position lights of those that fly or stand by; it has to allow GPU instancing.")]
        [SerializeField] Material lights;

        [Header("The patrols")]
        [Tooltip("Flown in turn.")]
        [SerializeField]
        PatrolRoute[] routes =
        {
            new PatrolRoute(new Vector3(-2.4f, -1.5f, 27.3f), new Vector3(-18.7f, -0.2f, 26.8f), new Vector3(-33.7f, 1.6f, 12.4f), 19f),
            new PatrolRoute(new Vector3(-1f, -2.3f, 11.1f), new Vector3(2.5f, 4.5f, 20f), new Vector3(17.4f, 4.9f, -4.4f), 13f),
        };
        [Tooltip("The seconds on the timetable at which one comes; it covers two rounds of the watch, which begin as the pair sets off.")]
        [SerializeField] float[] patrolsAt = { 20f, 95f, 176f };
        [Range(1, 9)]
        [SerializeField] int patrolDarts = 5;
        [Tooltip("Units a second. One unit is one Dart's length.")]
        [Min(0.1f)]
        [SerializeField] float patrolSpeed = 2f;
        [Tooltip("From each Dart to the next: beside it to the outside of the bend, above it, and behind it.")]
        [SerializeField] Vector3 patrolStep = new Vector3(0.62f, 0.28f, 1.15f);
        [Tooltip("Degrees they lean into the bend.")]
        [Range(0f, 80f)]
        [SerializeField] float patrolBank = 40f;
        [Tooltip("Seconds over which one leans into the bend, and those of each of the two bursts that do it.")]
        [SerializeField] Vector2 patrolLean = new Vector2(1.5f, 0.4f);
        [Tooltip("Each repeats what the one ahead does after this many seconds.")]
        [Min(0f)]
        [SerializeField] float cascade = 0.12f;

        [Header("The pair on watch")]
        [Tooltip("The free platform of the wheel they stand on. Once a place stands there, there is no pair on watch.")]
        [SerializeField] string watchDock = "Dock.Free.2";
        [Tooltip("The list that tells whether one does.")]
        [SerializeField] HomePlaces places;
        [Tooltip("Where the timetable stands as the base opens, in seconds before the pair sets off.")]
        [Min(0f)]
        [SerializeField] float setsOffAfter = 27f;
        [Tooltip("Seconds from the player's coming back to the pair's touching down.")]
        [Min(1f)]
        [SerializeField] float landsAfter = 10.8f;
        [Tooltip("The same when the squadron salutes the player: once it is gone.")]
        [Min(1f)]
        [SerializeField] float landsAfterSalute = 23f;
        [SerializeField] BaseSalute salute;
        [Tooltip("The two who look after them, their cart, and what all three are made of.")]
        [SerializeField] GameObject crewMember;
        [SerializeField] GameObject cart;
        [SerializeField] Material crewMaterial;

        [Header("Standing")]
        [Tooltip("The height of a Dart's middle above the floor under it.")]
        [SerializeField] float standsAt = 0.13f;
        [Tooltip("The jets of the nozzles at full push: length, width against the close-up's, and brightness.")]
        [SerializeField] Vector3 jets = new Vector3(0.34f, 2.2f, 5f);

        readonly SquadronEngine[] engines = new SquadronEngine[WatchRound.Darts];
        SquadronDart[] parked = System.Array.Empty<SquadronDart>();
        PatrolTimes patrols;
        WatchRound watch;
        SquadronBatch far;
        SquadronBatch near;
        SquadronJets nozzles;
        SquadronLights shine;
        WatchCrew crew;
        MaterialPropertyBlock paint;
        Quaternion turn;
        double clock;
        // Seconds from the player's coming back to the pair's touching down; 0 if they didn't come back from a mission.
        float comesHomeAfter;
        bool lookedForBays;
        bool onWatch;

        /// <summary>
        /// Lets the pair on watch come home now, touching down a few seconds later, as when the player comes back from a
        /// mission. It may be called before the base has started.
        /// </summary>
        /// <param name="saluted">Whether the squadron salutes them first.</param>
        public void ComeHome(bool saluted)
        {
            comesHomeAfter = saluted ? landsAfterSalute : landsAfter;
            if (watch != null) clock = watch.LandedAt - comesHomeAfter;
            // Start reports a missing one.
            if (saluted && salute != null) salute.Begin();
        }

        void Start()
        {
            var model = dartModel != null ? dartModel.GetComponent<DartCloseUp>() : null;
            Transform dock = wheel != null ? wheel.Find(watchDock) : null;
            if (model == null || dock == null || places == null || farMesh == null || farMaterial == null || lights == null || salute == null
                || crewMember == null || cart == null || crewMaterial == null)
            {
                Debug.LogError("Squadra: the base's Darts lack their model, their platform or their salute. Run Squadra > Build Base of Operations Scene.", this);
                enabled = false;
                return;
            }

            // From the battlefield's plane, front along +X and top toward the camera, to front ahead and top up.
            turn = Quaternion.LookRotation(Vector3.down, Vector3.left);
            Vector3 spot = dock.position + Vector3.up * standsAt;
            watch = new WatchRound(new WatchPlan { Spot = new System.Numerics.Vector3(spot.x, spot.y, spot.z), Cascade = cascade });
            LayPatrols();
            clock = comesHomeAfter > 0f ? watch.LandedAt - comesHomeAfter : RoundsInTimetable * watch.Seconds - setsOffAfter;

            Color owner = Palette.Of(Faction.Blue);
            paint = new MaterialPropertyBlock();
            paint.SetColor("_PaintColor", model.Look.PaintFor(owner));
            var within = new Bounds(wheel.position, Vector3.one * 120f);
            far = new SquadronBatch(farMesh, farMaterial, paint, patrolDarts, within, false);
            nozzles = new SquadronJets(model, turn, owner, jets.x, jets.y, jets.z, within);
            shine = new SquadronLights(lights, patrolDarts + WatchRound.Darts, within);
            // The patrols keep to the watch's timetable even without the watch.
            onWatch = !places.Takes(watchDock.Substring(DockPrefix.Length));
            if (!onWatch) return;

            StandCrew(dock.position, within);
            Vector3 nozzle = NozzleOf(model);
            for (int i = 0; i < engines.Length; i++) engines[i] = new SquadronEngine(transform, model.Look, nozzle, turn, owner, 0.37f + i);
        }

        void StandCrew(Vector3 middle, Bounds within)
        {
            // The mark is at the height of the floor there.
            Transform walk = wheel.Find(WalkPrefix + watchDock.Substring(DockPrefix.Length));
            var floor = new Vector3(middle.x, walk != null ? walk.position.y : middle.y, middle.z);
            Matrix4x4 leader = SquadronBatch.PlaceOf(watch.At(0, watch.LandedAt));
            crew = new WatchCrew(crewMember, cart, crewMaterial, floor, leader.rotation * Vector3.forward, watch.Seconds - watch.LandedAt, within);
        }

        void LayPatrols()
        {
            var passes = new List<PatrolPass>();
            var gaps = new List<float>();
            double span = RoundsInTimetable * watch.Seconds;
            // Until each route has had each of the times.
            for (int i = 0; i < patrolsAt.Length * routes.Length; i++)
            {
                int at = i % patrolsAt.Length;
                SquadronWay way = routes[i % routes.Length].Lay(patrolLean.x * patrolSpeed, patrolLean.y * patrolSpeed);
                passes.Add(new PatrolPass(way, patrolDarts, patrolSpeed, patrolStep.z, patrolStep.x, patrolStep.y, cascade, patrolBank));
                gaps.Add(at + 1 < patrolsAt.Length ? patrolsAt[at + 1] - patrolsAt[at] : (float)span - patrolsAt[at] + patrolsAt[0]);
            }

            patrols = new PatrolTimes(passes, gaps);
        }

        static Vector3 NozzleOf(DartCloseUp model)
        {
            for (int i = 0; i < model.PointCount; i++)
                if (model.PointName(i) == EngineMount) return model.PointPosition(i);
            return Vector3.zero;
        }

        // The places stand on their docks only once the base has started.
        void FindBays()
        {
            lookedForBays = true;
            var found = new List<SquadronDart>();
            Transform[] marks = wheel.GetComponentsInChildren<Transform>();
            Transform table = System.Array.Find(marks, mark => mark.name == Turntable.Mark);
            if (table != null) table.gameObject.AddComponent<Turntable>();
            foreach (Transform mark in marks)
            {
                if (!mark.name.StartsWith(BayPrefix, System.StringComparison.Ordinal)) continue;

                bool leads = mark.name == LeadBay;
                Vector3 point = mark.position + Vector3.up * (leads ? OverCradle : standsAt);
                Quaternion lies = mark.rotation;
                if (leads) ParkLead(point, lies, table != null ? table : transform);
                else
                    found.Add(new SquadronDart(new System.Numerics.Vector3(point.x, point.y, point.z),
                        new System.Numerics.Quaternion(lies.x, lies.y, lies.z, lies.w), 1f));
            }

            parked = found.ToArray();
            near = new SquadronBatch(farMesh, farMaterial, paint, parked.Length + WatchRound.Darts,
                new Bounds(wheel.position, Vector3.one * 60f), true);
        }

        // The commander's own is seen from nearer than the others, so it is the close-up model, its engine dark for good.
        void ParkLead(Vector3 point, Quaternion lies, Transform on)
        {
            CloseDart.Make(dartModel, farMaterial, point, lies * turn, "Dart 07").transform.SetParent(on, true);
        }

        void Update()
        {
            if (!lookedForBays) FindBays();

            clock += Time.unscaledDeltaTime;
            FlyPatrol();
            if (onWatch) FlyWatch();
            for (int i = 0; i < parked.Length; i++) near.Add(parked[i]);
            far.Draw();
            near.Draw();
            shine.Draw();
            if (onWatch) crew.Draw(clock % watch.Seconds - watch.LandedAt);
        }

        void FlyPatrol()
        {
            if (patrolsAt.Length == 0) return;

            PatrolPass pass = patrols.At(clock - patrolsAt[0], out double seconds);
            if (pass == null) return;

            for (int i = 0; i < pass.Count; i++)
            {
                SquadronDart dart = pass.At(i, seconds);
                far.Add(dart);
                shine.Add(dart);
                nozzles.Draw(dart, WatchRound.Darts + i);
            }
        }

        void FlyWatch()
        {
            for (int i = 0; i < WatchRound.Darts; i++)
            {
                SquadronDart dart = watch.At(i, clock);
                near.Add(dart);
                shine.Add(dart);
                nozzles.Draw(dart, i);
                engines[i].Draw(dart, (float)(clock % 1000.0));
            }
        }

        void OnDestroy()
        {
            foreach (SquadronEngine engine in engines) engine?.Destroy();
            shine?.Destroy();
        }
    }
}
