using System.Collections.Generic;
using System.Globalization;
using Squadra.Campaign;
using Squadra.HomeBase;
using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// A place standing on its dock: its model for the state it is in, its light and lamps, its outline, the area it is
    /// pointed at in, and the loops its model carries. Made from the place's entry when the base opens. The solid parts of
    /// the model and of the platform under it are those with a collider. A building site's model also carries the plan of
    /// the building to come, a hologram, and marks for the builder drones: <c>Stock.</c> where the plates wait and
    /// <c>Work.</c> where they go. Light runs through the plan from every weld they close, and through that of the
    /// highlighted place as its <see cref="PlacePulse"/> says.
    /// </summary>
    sealed class PlaceSite : MonoBehaviour
    {
        const string DockPrefix = "Dock.";
        const string PlatformPrefix = "Platform.";
        const string StockPrefix = "Stock.";
        const string WorkPrefix = "Work.";
        const string CampaignPrefix = "Campaign.";
        // The small parts of an object of the wheel, exported beside it (kit.py); they have no collider.
        const string DetailSuffix = ".Detail";
        const int LargestCrew = 3;
        // How fast the light of a closed weld runs through the plan, and how far.
        const float WeldSpeed = 1.1f;
        const float WeldReach = 1.9f;
        // How much of a pulse the plan and a finished place's lamps show at rest, and how much faster a finished place's
        // runs while it is highlighted.
        const float WeldAtRest = 0.35f;
        const float LampsAtRest = 0.55f;
        const float LampsHaste = 1.8f;
        // The lights running through a plan are this much whiter than the plan.
        const float PulseWhite = 0.4f;
        // The share of a finished place's rooms in which nobody is at the moment.
        const float DarkRooms = 0.14f;
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int PulseColorId = Shader.PropertyToID("_PulseColor");
        static readonly int WeldPulseId = Shader.PropertyToID("_WeldPulse");
        static readonly int WeldGlowId = Shader.PropertyToID("_WeldGlow");
        static readonly int OwnPulseId = Shader.PropertyToID("_OwnPulse");
        static readonly int OwnAxesId = Shader.PropertyToID("_OwnAxes");
        static readonly int OwnLookId = Shader.PropertyToID("_OwnLook");
        // Of the hull's shader (HomeBaseHull): what the place's lamps look like, and the light they throw round them.
        static readonly int OwnLightId = Shader.PropertyToID("_OwnLight");
        static readonly int AccentGlowId = Shader.PropertyToID("_AccentGlow");
        static readonly int LampLightId = Shader.PropertyToID("_LampLight");
        static readonly int LampGlowId = Shader.PropertyToID("_LampGlow");
        static readonly int DarkRoomsId = Shader.PropertyToID("_DarkRooms");

        readonly List<MeshCollider> solids = new List<MeshCollider>();
        readonly List<MeshCollider> plans = new List<MeshCollider>();
        readonly List<Renderer> holograms = new List<Renderer>();
        // The place's own copies of its models' materials, whose lamps follow the highlight.
        readonly Dictionary<Material, Material> hulls = new Dictionary<Material, Material>();
        PlaceSiteStyle style;
        PlaceOutline outline;
        IPlaceLoop[] loops;
        IPlaceAnswer[] answers;
        AnswerRest answerRest;
        BuilderDrone[] crew = System.Array.Empty<BuilderDrone>();
        SiteWork work;
        Pose[] points;
        Mesh plate;
        Matrix4x4[] plates;
        RenderParams plateLook;
        int platesShown;
        CampaignLamps campaign;
        Vector3[] pulseFrom = System.Array.Empty<Vector3>();
        PulseRound pulse;
        double pulseSeconds;
        Vector3 weldPoint;
        float weldFront = WeldReach;
        // Set until the plan has been drawn as it is with no light in it.
        bool planLit = true;
        MaterialPropertyBlock block;
        Light pool;
        float poolLight;
        float level;
        float shown = -1f;

        public HomePlace Place { get; private set; }

        /// <summary>Its parts that really stand there, which can be pointed at.</summary>
        public IReadOnlyList<MeshCollider> Solids => solids;

        /// <summary>The faces of the plan on a building site; empty on a finished place.</summary>
        public IReadOnlyList<MeshCollider> Plans => plans;

        /// <summary>Where pointing means this place; null for one that is only pointed at itself.</summary>
        public PlaceArea Area { get; private set; }

        /// <summary>Set for the place that is highlighted; its light and outline come up and go out by themselves.</summary>
        public bool Highlighted { get; set; }

        /// <summary>
        /// Stands every place of the list on its dock of the wheel, and adds it to <paramref name="sites"/>. One whose dock the
        /// wheel doesn't have is reported and left out.
        /// </summary>
        public static void StandAll(HomePlaces places, Transform wheel, PlaceSiteStyle style, List<PlaceSite> sites)
        {
            foreach (HomePlace place in places.Places)
            {
                Transform dock = wheel.Find(DockPrefix + place.Dock);
                if (dock == null)
                {
                    Debug.LogError("Squadra: the base's place " + place.Id + " asks for the dock \"" + place.Dock
                        + "\", which the wheel does not have.", places);
                    continue;
                }

                sites.Add(Create(place, dock, wheel.Find(PlatformPrefix + place.Dock), style));
            }
        }

        // The platform may be missing, as Command's is.
        static PlaceSite Create(HomePlace place, Transform dock, Transform platform, PlaceSiteStyle style)
        {
            var site = new GameObject("Place " + place.Id).AddComponent<PlaceSite>();
            site.transform.SetParent(dock, false);
            site.Build(place, platform, style);
            return site;
        }

        void Build(HomePlace place, Transform platform, PlaceSiteStyle look)
        {
            Place = place;
            style = look;
            block = new MaterialPropertyBlock();
            if (place.Model != null)
            {
                GameObject model = Instantiate(place.Model, transform);
                model.name = place.Model.name;
                foreach (Renderer part in model.GetComponentsInChildren<Renderer>()) TakeOver(part);
            }

            GetComponentsInChildren(solids);
            TakeOutPlans();
            if (platform != null) solids.AddRange(platform.GetComponentsInChildren<MeshCollider>());
            outline = new PlaceOutline(solids, plans, Details(platform), look.outlineMask, look.outlineLine);
            if (place.PointMargin > 0f) Area = new PlaceArea(transform, Parts(), place.PointMargin);
            if (!place.Built) SendBuilders();
            SortedList<int, Transform> seats = Marks(CampaignPrefix);
            if (seats.Count > 0 && hulls.Count > 0) campaign = new CampaignLamps(seats.Values, FirstHull(), place.Color);
            loops = GetComponentsInChildren<IPlaceLoop>();
            answers = GetComponentsInChildren<IPlaceAnswer>();
            answerRest = new AnswerRest(look.answerRest);
            SetPulse();

            pool = new GameObject("Light").AddComponent<Light>();
            pool.transform.SetParent(transform, false);
            pool.transform.localPosition = place.LightPoint;
            pool.type = LightType.Point;
            pool.range = place.LightRange;
            pool.color = place.Built ? place.Color : look.siteLightColor;
            pool.shadows = LightShadows.None;
            Show();
        }

        // A plan is only light, and no solid part, though it has a collider like every exported part.
        void TakeOutPlans()
        {
            for (int i = solids.Count - 1; i >= 0; i--)
            {
                Material material = solids[i].GetComponent<Renderer>().sharedMaterial;
                if (material != style.plan && material != style.planEdge) continue;

                // Its edges are thin bars along its faces, which are pointed at instead.
                if (material == style.plan) plans.Add(solids[i]);
                else solids[i].enabled = false;
                solids.RemoveAt(i);
            }
        }

        List<MeshFilter> Details(Transform platform)
        {
            var details = new List<MeshFilter>();
            foreach (MeshFilter part in GetComponentsInChildren<MeshFilter>())
            {
                if (part.name.EndsWith(DetailSuffix, System.StringComparison.Ordinal)) details.Add(part);
            }

            Transform beside = platform != null ? platform.parent.Find(platform.name + DetailSuffix) : null;
            if (beside != null) details.Add(beside.GetComponent<MeshFilter>());
            return details;
        }

        List<Renderer> Parts()
        {
            var parts = new List<Renderer>();
            foreach (MeshCollider solid in solids) parts.Add(solid.GetComponent<Renderer>());
            foreach (MeshCollider plan in plans) parts.Add(plan.GetComponent<Renderer>());
            return parts;
        }

        // A drone for every two points of work that there is room for, from the marks in the model. A model without marks gets
        // none.
        void SendBuilders()
        {
            SortedList<int, Transform> stock = Marks(StockPrefix);
            SortedList<int, Transform> marks = Marks(WorkPrefix);
            if (stock.Count == 0 || marks.Count == 0 || style.builder == null) return;

            Vector3 heap = transform.InverseTransformPoint(stock.Values[0].position);
            points = new Pose[marks.Count];
            var workPoints = new WorkPoint[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = Seen(marks.Values[i]);
                workPoints[i] = new WorkPoint(BuilderDrone.Rules(points[i].position), BuilderDrone.Rules(points[i].forward), BuilderDrone.Rules(points[i].up));
            }

            work = SiteProgress.At(Place.Id, points.Length);
            plates = new Matrix4x4[points.Length];

            // The sites' shares lie well apart, whatever the wheel's docks are, and so do the drones' of one site.
            Vector3 stands = transform.position;
            float share = Mathf.Repeat(stands.x * 0.98f + stands.z * 0.72f, 1f);
            crew = new BuilderDrone[SiteCrew.Fitting(workPoints, Mathf.Clamp(points.Length / 2, 1, LargestCrew))];
            var plan = new SiteCrew(work, workPoints, BuilderDrone.Rules(Place.LightPoint));
            for (int i = 0; i < crew.Length; i++)
            {
                // Round the pile, each from a side of its own, looking down at it.
                float side = (i - (crew.Length - 1) * 0.5f) * 65f;
                Quaternion facing = Quaternion.Euler(48f, side, 0f);
                var pile = new Pose(heap - facing * Vector3.forward * 0.24f, facing);
                float own = Mathf.Repeat(share + i * 0.41f, 1f);
                crew[i] = Instantiate(style.builder, transform);
                float pace = Mathf.Lerp(0.85f, 1.15f, Mathf.Repeat(own * 7f, 1f));
                CrewDrone member = plan.Add(BuilderDrone.Rules(pile.position), BuilderDrone.Rules(facing * Vector3.forward), i * points.Length / crew.Length, own, pace);
                crew[i].Begin(work, member, points, pile);
            }

            plate = crew[0].Plate;
            plateLook = new RenderParams(crew[0].PlateMaterial)
            {
                worldBounds = new Bounds(transform.position, 8f * Vector3.one),
                shadowCastingMode = ShadowCastingMode.On,
                receiveShadows = true,
            };
        }

        // The marks of one kind in the model, by their numbers.
        SortedList<int, Transform> Marks(string prefix)
        {
            var marks = new SortedList<int, Transform>();
            foreach (Transform mark in GetComponentsInChildren<Transform>())
            {
                if (mark.name.StartsWith(prefix, System.StringComparison.Ordinal)
                    && int.TryParse(mark.name.Substring(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out int number))
                    marks.Add(number, mark);
            }

            return marks;
        }

        Material FirstHull()
        {
            foreach (Material hull in hulls.Values) return hull;
            return null;
        }

        Pose Seen(Transform mark) =>
            new Pose(transform.InverseTransformPoint(mark.position), Quaternion.Inverse(transform.rotation) * mark.rotation);

        void SetPulse()
        {
            PlacePulse look = Place.Pulse;
            pulse = new PulseRound(look.Speed, look.Reach, look.EverySeconds, look.Burst);
            pulseFrom = look.From;
            if (pulseFrom.Length == 0 && points != null)
            {
                pulseFrom = new Vector3[points.Length];
                for (int i = 0; i < points.Length; i++) pulseFrom[i] = points[i].position;
            }

            var axes = new Vector4(look.Axes.x, look.Axes.y, look.Axes.z, look.Trail);
            block.SetVector(OwnAxesId, axes);
            foreach (Material hull in hulls.Values)
            {
                hull.SetVector(OwnAxesId, axes);
                hull.SetFloat(DarkRoomsId, Place.Built ? DarkRooms : 0f);
            }
        }

        void TakeOver(Renderer part)
        {
            Material shared = part.sharedMaterial;
            if (shared == null) return;

            if (shared == style.plan || shared == style.planEdge)
            {
                holograms.Add(part);
            }
            else if (shared.HasProperty(OwnLightId))
            {
                if (!hulls.TryGetValue(shared, out Material own)) hulls.Add(shared, own = new Material(shared) { name = shared.name });
                part.sharedMaterial = own;
            }
        }

        /// <summary>Call once a frame.</summary>
        public void Advance(float deltaTime)
        {
            level = Mathf.MoveTowards(level, Highlighted ? 1f : 0f, deltaTime / Mathf.Max(style.fadeSeconds, 0.01f));
            bool changed = !Mathf.Approximately(level, shown);
            if (changed) Show();
            pool.intensity = poolLight * BaseWaking.LitAt(pool.transform.position);
            if (holograms.Count > 0) LightPlan(deltaTime, changed);
            else if (pulseFrom.Length > 0) LightLamps(deltaTime);
            if (work != null) DrawPlates();
            campaign?.Draw();
            if (level <= 0f) return;

            Color line = Place.Color;
            line.a = level;
            outline.Draw(line);
        }

        /// <summary>
        /// Shows how far the campaign has got, the missions in their order, where the place has something that tells it.
        /// </summary>
        /// <param name="next">The mission the player goes to next, or -1.</param>
        public void ShowCampaign(IReadOnlyList<MissionState> states, int next)
        {
            campaign?.Show(states, next);
            var galaxy = GetComponentInChildren<HoloGalaxy>();
            if (galaxy != null) galaxy.ShowWorlds(states, next);
        }

        /// <summary>
        /// Lets the place answer that the player has chosen it, also one that can't be entered yet: call it on every click. It
        /// answers once, and then again only after a rest. The light that already runs through its plan, as it does from the
        /// moment the place is highlighted, goes on as it is.
        /// </summary>
        /// <param name="eye">Where the player looks from, in the scene.</param>
        public void Answer(Vector3 eye)
        {
            float left = Place.Built ? 0f : pulse.LeftAt(pulseSeconds);
            bool lights = !Place.Built && left <= 0f;
            float seconds = lights ? pulse.BurstSeconds : left;
            for (int i = 0; i < answers.Length; i++) seconds = Mathf.Max(seconds, answers[i].AnswerSeconds);
            if (!answerRest.TryAnswer(Time.unscaledTimeAsDouble, seconds)) return;

            if (lights) pulseSeconds = 0.0;
            for (int i = 0; i < answers.Length; i++) answers[i].Answer(eye);
        }

        // The lights running through the plan: from the last weld closed, and the place's own.
        void LightPlan(float deltaTime, bool changed)
        {
            for (int i = 0; i < crew.Length; i++)
            {
                if (!crew[i].TryTakeWeld(out Vector3 at)) continue;

                weldPoint = at;
                weldFront = 0f;
            }

            weldFront = Mathf.Min(weldFront + WeldSpeed * deltaTime, WeldReach);
            // Highlighted anew, its own light starts from the first point again.
            pulseSeconds = level > 0f ? pulseSeconds + deltaTime : 0.0;
            bool lit = weldFront < WeldReach || (level > 0f && pulseFrom.Length > 0);
            if (!lit && !planLit && !changed) return;

            planLit = lit;
            block.SetVector(WeldPulseId, new Vector4(weldPoint.x, weldPoint.y, weldPoint.z, weldFront));
            block.SetFloat(WeldGlowId, Mathf.Lerp(WeldAtRest, 1f, level)
                * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 1f, weldFront / WeldReach))));
            if (pulseFrom.Length > 0)
            {
                block.SetVector(OwnPulseId, PulseAt(level, out Vector4 look));
                block.SetVector(OwnLookId, look);
            }

            for (int i = 0; i < holograms.Count; i++) holograms[i].SetPropertyBlock(block);
        }

        void LightLamps(float deltaTime)
        {
            pulseSeconds += deltaTime * Mathf.Lerp(1f, LampsHaste, level);
            Vector4 at = PulseAt(Mathf.Lerp(LampsAtRest, 1f, level), out Vector4 look);
            foreach (Material hull in hulls.Values)
            {
                hull.SetVector(OwnPulseId, at);
                hull.SetVector(OwnLookId, look);
            }
        }

        // Where the place's own light started, in the scene, how far it has got, and what it looks like there.
        Vector4 PulseAt(float share, out Vector4 look)
        {
            int number = pulse.At(pulseSeconds, out float front, out float strength);
            Vector4 at = transform.TransformPoint(pulseFrom[number % pulseFrom.Length]);
            at.w = front;
            look = new Vector4(strength * share * Place.Pulse.Strength, Place.Pulse.Waves);
            return at;
        }

        void DrawPlates()
        {
            // They only ever get more, in no certain order, for each drone is done in its own time.
            if (platesShown != work.Placed)
            {
                platesShown = 0;
                for (int i = 0; i < points.Length; i++)
                {
                    if (!work.IsPlaced(i)) continue;

                    plates[platesShown++] = transform.localToWorldMatrix * Matrix4x4.TRS(points[i].position, points[i].rotation, Vector3.one);
                }
            }

            if (platesShown > 0) Graphics.RenderMeshInstanced(plateLook, plate, 0, plates, platesShown);
        }

        void Show()
        {
            shown = level;
            float eased = Mathf.SmoothStep(0f, 1f, level);
            poolLight = Place.Built
                ? Mathf.Lerp(style.openLight, style.openLightHighlighted, eased)
                : Mathf.Lerp(style.siteLight, style.siteLightHighlighted, eased);

            Color own = Place.Color.linear;
            Color white = style.siteLightColor.linear;
            foreach (Material hull in hulls.Values)
            {
                hull.SetColor(AccentGlowId, own * Mathf.Lerp(style.accentGlow, style.accentGlowHighlighted, eased));
                hull.SetColor(OwnLightId, own * Mathf.Lerp(style.accentLight, style.accentLightHighlighted, eased));
                hull.SetColor(LampGlowId, white * Mathf.Lerp(style.lampGlow, style.lampGlowHighlighted, eased));
                hull.SetColor(LampLightId, white * Mathf.Lerp(style.lampLight, style.lampLightHighlighted, eased));
            }

            Color tint = Color.Lerp(style.planColor, Place.Color, Mathf.Lerp(style.planOwnColorAtRest, style.planOwnColor, eased)).linear;
            // Half the way: a bright color may stay a little brighter, or white would turn gray.
            float even = Mathf.Sqrt(style.planLuminance / Mathf.Max(tint.grayscale, 0.01f));
            block.SetColor(ColorId, tint * Mathf.Lerp(style.planGlow, style.planGlowHighlighted * even, eased));
            block.SetColor(PulseColorId, Color.Lerp(tint, Color.white, PulseWhite));

            for (int i = 0; i < loops.Length; i++) loops[i].SetHighlight(eased);
        }

        void OnDestroy()
        {
            Area?.Destroy();
            campaign?.Destroy();
            foreach (Material hull in hulls.Values) Destroy(hull);
        }
    }
}
