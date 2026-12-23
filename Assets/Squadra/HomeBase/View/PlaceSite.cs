using System.Collections.Generic;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// A place standing on its dock: its model for the state it is in, its light and lamps, its outline, the area it is
    /// pointed at in, and the loops its model carries. Made from the place's entry when the base opens. The solid parts of
    /// the model and of the platform under it are those with a collider. A building site's model also carries the plan of
    /// the building to come, a hologram, and marks for the builder drones: <c>Stock.</c> where the parts wait and
    /// <c>Work.</c> where they go.
    /// </summary>
    sealed class PlaceSite : MonoBehaviour
    {
        const string StockPrefix = "Stock.";
        const string WorkPrefix = "Work.";
        // The small parts of an object of the wheel, exported beside it (kit.py); they have no collider.
        const string DetailSuffix = ".Detail";
        const int LargestCrew = 3;
        static readonly int ColorId = Shader.PropertyToID("_Color");
        // Of the hull's shader (HomeBaseHull): what the place's lamps look like, and the light they throw round them.
        static readonly int OwnLightId = Shader.PropertyToID("_OwnLight");
        static readonly int AccentGlowId = Shader.PropertyToID("_AccentGlow");
        static readonly int LampLightId = Shader.PropertyToID("_LampLight");
        static readonly int LampGlowId = Shader.PropertyToID("_LampGlow");

        readonly List<MeshCollider> solids = new List<MeshCollider>();
        readonly List<MeshCollider> plans = new List<MeshCollider>();
        readonly List<Renderer> holograms = new List<Renderer>();
        // The place's own copies of its models' materials, whose lamps follow the highlight.
        readonly Dictionary<Material, Material> hulls = new Dictionary<Material, Material>();
        PlaceSiteStyle style;
        PlaceOutline outline;
        IPlaceLoop[] loops;
        MaterialPropertyBlock block;
        Light pool;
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

        /// <param name="platform">The wheel's platform under the place; may be missing, as Command's is.</param>
        public static PlaceSite Create(HomePlace place, Transform dock, Transform platform, PlaceSiteStyle style)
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
            loops = GetComponentsInChildren<IPlaceLoop>();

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

        // A drone for every two points of work, from the marks in the model. A model without marks gets none.
        void SendBuilders()
        {
            Transform stock = null;
            var work = new List<Vector3>();
            foreach (Transform mark in GetComponentsInChildren<Transform>())
            {
                if (mark.name.StartsWith(StockPrefix, System.StringComparison.Ordinal)) stock = mark;
                else if (mark.name.StartsWith(WorkPrefix, System.StringComparison.Ordinal))
                    work.Add(transform.InverseTransformPoint(mark.position));
            }

            if (stock == null || work.Count == 0 || style.builder == null) return;

            Vector3 from = transform.InverseTransformPoint(stock.position);
            Vector3[] points = work.ToArray();
            int crew = Mathf.Clamp(points.Length / 2, 1, LargestCrew);
            for (int i = 0; i < crew; i++) Instantiate(style.builder, transform).Begin(from, points, i, crew);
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
            if (!Mathf.Approximately(level, shown)) Show();
            if (level <= 0f) return;

            Color line = Place.Color;
            line.a = level;
            outline.Draw(line);
        }

        void Show()
        {
            shown = level;
            float eased = Mathf.SmoothStep(0f, 1f, level);
            pool.intensity = Place.Built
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

            Color plan = Color.Lerp(style.planColor, Place.Color, eased * style.planOwnColor).linear
                * Mathf.Lerp(style.planGlow, style.planGlowHighlighted, eased);
            block.SetColor(ColorId, plan);
            for (int i = 0; i < holograms.Count; i++) holograms[i].SetPropertyBlock(block);

            for (int i = 0; i < loops.Length; i++) loops[i].SetHighlight(eased);
        }

        void OnDestroy()
        {
            Area?.Destroy();
            foreach (Material hull in hulls.Values) Destroy(hull);
        }
    }
}
