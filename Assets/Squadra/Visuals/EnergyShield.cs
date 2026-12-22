using Squadra.Visuals;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// An energy shield round something, unseen until a shot strikes it. The shield absorbs the shot: it dents where
    /// it is struck and flashes white-hot in the shot's own color, the energy runs out over the surface from there as
    /// waves of plasma, cooling to the shield's blue, and the plasma tears open and dies out. How hard it was struck
    /// decides how large, how long and how bright that is, from a flick where a grain of dust struck to a wide ray's
    /// energy running over the whole shield (<see cref="ShieldStrength"/>). Every shot shows on its own, so several
    /// from different sides at once each show where they struck (<see cref="ShieldImpacts"/>). A light at the brightest
    /// impact throws the flash onto what the shield guards.
    ///
    /// A shield can wear down. With less <see cref="Energy"/> its plasma has holes where nothing is left to light up,
    /// which stay where they are and grow, frayed and bright at their edges, and it turns from its own color to a worn
    /// one. Nearly spent, it flares by itself every so often, so it can be told without a hit (<see cref="ShieldWear"/>).
    /// <see cref="Break"/> is its end: it flashes whole, tears open from where the last shot struck and blows away.
    ///
    /// Whoever owns the shield places it with <see cref="Place"/>, turned as what it guards is turned, says where each
    /// shot struck and how hard, and draws it every frame on its own clock, so it slows and stands still with its
    /// owner. Where shots come from and strike is told in the space it is placed in, its parent's. The look, and how
    /// long a bolt's impact lasts, are the material's (<c>Squadra/EnergyShield</c>). It is made once, for the size it
    /// guards, and destroyed by its owner (<see cref="Destroy"/>); striking and drawing allocate nothing.
    /// </summary>
    public sealed class EnergyShield
    {
        // As many as the shader has room for.
        const int MostImpacts = 8;

        static readonly int ImpactsId = Shader.PropertyToID("_Impacts");
        static readonly int HeatsId = Shader.PropertyToID("_ImpactHeats");
        static readonly int SizesId = Shader.PropertyToID("_ImpactSizes");
        static readonly int CountId = Shader.PropertyToID("_ImpactCount");
        static readonly int HalfId = Shader.PropertyToID("_Half");
        static readonly int SecondsId = Shader.PropertyToID("_Seconds");
        static readonly int HeatSecondsId = Shader.PropertyToID("_HeatSeconds");
        static readonly int ColorId = Shader.PropertyToID("_BaseColor");
        static readonly int WornColorId = Shader.PropertyToID("_WornColor");
        static readonly int BreakSecondsId = Shader.PropertyToID("_BreakSeconds");
        static readonly int WornId = Shader.PropertyToID("_Worn");
        static readonly int SputterId = Shader.PropertyToID("_Sputter");
        static readonly int ClockId = Shader.PropertyToID("_Clock");
        static readonly int BreakId = Shader.PropertyToID("_Break");

        readonly ShieldSurface surface;
        readonly ShieldImpacts impacts;
        readonly Mesh mesh;
        readonly MeshRenderer renderer;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Vector4[] points = new Vector4[MostImpacts];
        readonly Vector4[] heats = new Vector4[MostImpacts];
        readonly float[] sizes = new float[MostImpacts];
        readonly Light light;
        readonly Vector4 half;
        readonly float lightStrength;
        readonly float lightRange;
        readonly float heatSeconds;
        readonly float breakSeconds;
        readonly Color whole;
        readonly Color worn;
        float energy = 1f;
        double brokenAt = double.PositiveInfinity;
        Vector3 brokenFrom;

        /// <summary>
        /// A shield <paramref name="size"/> across, up and along under <paramref name="parent"/>, drawn in
        /// <paramref name="material"/>. An impact's light shines at <paramref name="lightStrength"/>, 0 for none.
        /// </summary>
        public EnergyShield(string name, Transform parent, Material material, Vector3 size, float lightStrength)
        {
            surface = new ShieldSurface(ToRules(size));
            half = new Vector4(surface.Half.X, surface.Half.Y, surface.Half.Z, surface.Radius);
            float seconds = 1f;
            heatSeconds = 0.1f;
            breakSeconds = 1f;
            whole = worn = Color.white;
            if (material != null && material.HasProperty(SecondsId))
            {
                seconds = Mathf.Max(0.01f, material.GetFloat(SecondsId));
                heatSeconds = Mathf.Max(0.001f, material.GetFloat(HeatSecondsId));
                breakSeconds = Mathf.Max(0.01f, material.GetFloat(BreakSecondsId));
                whole = Hue(material.GetColor(ColorId));
                worn = Hue(material.GetColor(WornColorId));
            }

            impacts = new ShieldImpacts(MostImpacts, seconds);
            mesh = ShieldShape.Make(size);
            renderer = Shapes.CreatePart(name, parent, mesh, material);
            Root = renderer.transform;
            this.lightStrength = lightStrength;
            lightRange = surface.Radius * 4f;
            if (lightStrength > 0f)
            {
                light = new GameObject("Impact Light").AddComponent<Light>();
                light.transform.SetParent(Root, false);
                light.type = LightType.Point;
                light.shadows = LightShadows.None;
            }

            Root.gameObject.SetActive(false);
        }

        /// <summary>The shield itself, its middle at its origin.</summary>
        public Transform Root { get; }

        /// <summary>
        /// How much of its energy the shield has left, from 1 for a whole one, as a new one is, to 0. It shows from the
        /// next frame drawn.
        /// </summary>
        public float Energy
        {
            get => energy;
            set => energy = Mathf.Clamp01(value);
        }

        /// <summary>True once the shield has been broken: nothing strikes it any more.</summary>
        public bool Broken => !double.IsPositiveInfinity(brokenAt);

        /// <summary>
        /// Puts the shield round something: its middle at <paramref name="middle"/>, turned by
        /// <paramref name="turn"/>. Impacts stay where they struck it and turn with it.
        /// </summary>
        public void Place(Vector3 middle, Quaternion turn)
        {
            Root.SetLocalPositionAndRotation(middle, turn);
        }

        /// <summary>
        /// Where a shot coming from <paramref name="direction"/>, along the line through <paramref name="through"/>,
        /// strikes the shield as it is placed now.
        /// </summary>
        public Vector3 Contact(Vector3 through, Vector3 direction)
        {
            Quaternion toOwn = Quaternion.Inverse(Root.localRotation);
            System.Numerics.Vector3 own = surface.Contact(ToRules(toOwn * (through - Root.localPosition)), ToRules(toOwn * direction));
            return Root.localPosition + Root.localRotation * new Vector3(own.X, own.Y, own.Z);
        }

        /// <summary>
        /// Which part of the line through <paramref name="through"/> the shield as it is placed now holds: how far along
        /// <paramref name="along"/> from there it enters and leaves. False when it passes the shield by.
        /// </summary>
        public bool Span(Vector3 through, Vector3 along, out float from, out float to)
        {
            Quaternion toOwn = Quaternion.Inverse(Root.localRotation);
            return surface.Span(ToRules(toOwn * (through - Root.localPosition)), ToRules(toOwn * along), out from, out to);
        }

        /// <summary>
        /// A shot struck the shield at the moment <paramref name="at"/> of its owner's clock, at
        /// <paramref name="contact"/> on its surface as it is placed now (<see cref="Contact"/>), burning in the color
        /// <paramref name="heat"/>. How hard it struck, <paramref name="strength"/>, is 1 for an ordinary bolt and
        /// decides how large, how long and how bright it shows; <see cref="ShieldStrength"/> names the usual ones.
        /// </summary>
        public void Strike(double at, Vector3 contact, Color heat, float strength)
        {
            if (Broken) return;

            Vector3 own = Quaternion.Inverse(Root.localRotation) * (contact - Root.localPosition);
            impacts.Add(new ShieldImpact(at, ToRules(own), new System.Numerics.Vector3(heat.r, heat.g, heat.b), strength));
            Root.gameObject.SetActive(true);
        }

        /// <summary>
        /// The shield breaks at the moment <paramref name="at"/>: it tears open from <paramref name="contact"/> on its
        /// surface as it is placed now, where the shot that broke it struck, and blows away for good.
        /// </summary>
        public void Break(double at, Vector3 contact)
        {
            if (Broken) return;

            brokenAt = at;
            brokenFrom = Quaternion.Inverse(Root.localRotation) * (contact - Root.localPosition);
            Root.gameObject.SetActive(true);
        }

        /// <summary>Draws the shield as it stands at the moment <paramref name="now"/> of its owner's clock.</summary>
        public void Show(double now)
        {
            impacts.Fade(now);
            float sinceBreak = Broken ? Mathf.Max(0f, (float)(now - brokenAt)) : -1f;
            // It flares by itself only while nothing else lights it, so it never hides where a shot struck.
            float sputter = Broken || impacts.Count > 0 ? 0f : ShieldWear.Sputter(energy, now);
            bool shown = Broken ? sinceBreak < breakSeconds : impacts.Count > 0 || sputter > 0f;
            if (Root.gameObject.activeSelf != shown) Root.gameObject.SetActive(shown);
            if (!shown) return;

            for (int i = 0; i < impacts.Count; i++)
            {
                ShieldImpact impact = impacts[i];
                points[i] = new Vector4(impact.Point.X, impact.Point.Y, impact.Point.Z, Mathf.Max(0f, (float)impact.AgeAt(now)));
                heats[i] = new Vector4(impact.Heat.X, impact.Heat.Y, impact.Heat.Z, impact.Brightness);
                sizes[i] = impact.Size;
            }

            block.SetVectorArray(ImpactsId, points);
            block.SetVectorArray(HeatsId, heats);
            block.SetFloatArray(SizesId, sizes);
            block.SetFloat(CountId, impacts.Count);
            block.SetVector(HalfId, half);
            block.SetFloat(WornId, 1f - energy);
            block.SetFloat(SputterId, sputter);
            block.SetFloat(ClockId, (float)(now % 512d));
            block.SetVector(BreakId, new Vector4(brokenFrom.x, brokenFrom.y, brokenFrom.z, sinceBreak));
            renderer.SetPropertyBlock(block);
            ShowLight(sputter, sinceBreak);
        }

        /// <summary>Destroys the shield and its mesh.</summary>
        public void Destroy()
        {
            // Its root may be gone already, with the scene or whatever it guarded.
            if (Root != null) Object.Destroy(Root.gameObject);
            Object.Destroy(mesh);
        }

        // The light of the impact that shines brightest now, just outside the shield so it falls on the side that was
        // struck: the shot's color at first, the shield's as it cools. Dust striking after a shot doesn't take it away.
        // A shield that breaks lights all of what it guards from above, and one flaring by itself glimmers there.
        void ShowLight(float sputter, float sinceBreak)
        {
            if (light == null) return;

            Color cooled = Color.Lerp(whole, worn, Mathf.SmoothStep(0f, 1f, (1f - energy - 0.15f) / 0.65f));
            if (sinceBreak >= 0f || impacts.Count == 0)
            {
                light.transform.localPosition = new Vector3(0f, half.y * 1.6f, 0f);
                light.color = sinceBreak >= 0f ? Color.Lerp(cooled, Color.white, Mathf.Exp(-sinceBreak / 0.08f)) : cooled;
                light.intensity = lightStrength * (sinceBreak >= 0f ? 1.1f * Mathf.Exp(-sinceBreak / 0.16f) : 0.3f * sputter);
                light.range = lightRange;
                return;
            }

            int brightest = 0;
            float most = 0f;
            for (int i = 0; i < impacts.Count; i++)
            {
                float age = points[i].w;
                float shine = heats[i].w * sizes[i] * (Mathf.Exp(-age / heatSeconds) + 0.35f * Mathf.Exp(-age / (heatSeconds * 3f)));
                if (shine <= most) continue;
                most = shine;
                brightest = i;
            }

            Vector3 point = points[brightest];
            light.transform.localPosition = point * 1.25f;
            light.color = Color.Lerp(cooled, Hue(heats[brightest]), Mathf.Exp(-points[brightest].w / heatSeconds));
            light.intensity = lightStrength * most;
            light.range = lightRange * Mathf.Min(1f, sizes[brightest]);
        }

        // A glowing color at its full brightness and no brighter, for a light whose strength is set apart.
        static Color Hue(Color color)
        {
            float most = Mathf.Max(color.maxColorComponent, 1e-4f);
            return new Color(color.r / most, color.g / most, color.b / most);
        }

        static System.Numerics.Vector3 ToRules(Vector3 v)
        {
            return new System.Numerics.Vector3(v.x, v.y, v.z);
        }
    }
}
