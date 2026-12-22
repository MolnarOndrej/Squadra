using Squadra.Visuals;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// An energy shield round something, unseen until a shot strikes it. The shield absorbs the shot: it dents where
    /// it is struck and flashes white-hot in the shot's own color, the energy runs out over the surface from there,
    /// lighting its hexagonal cells one after another as it cools to the shield's blue, and the cells crackle and die
    /// out. Every shot shows on its own, so several from different sides at once each show where they struck
    /// (<see cref="ShieldImpacts"/>). A light at the latest impact throws the flash onto what the shield guards.
    ///
    /// Whoever owns the shield places <see cref="Root"/>, says where each shot struck and draws it every frame on its
    /// own clock, so it slows and stands still with its owner. The look, and how long it lasts, are the material's
    /// (<c>Squadra/EnergyShield</c>). It is made once, for the size it guards, and destroyed by
    /// its owner (<see cref="Destroy"/>); striking and drawing allocate nothing.
    /// </summary>
    public sealed class EnergyShield
    {
        // As many as the shader has room for.
        const int MostImpacts = 8;

        static readonly int ImpactsId = Shader.PropertyToID("_Impacts");
        static readonly int HeatsId = Shader.PropertyToID("_ImpactHeats");
        static readonly int CountId = Shader.PropertyToID("_ImpactCount");
        static readonly int HalfId = Shader.PropertyToID("_Half");
        static readonly int SecondsId = Shader.PropertyToID("_Seconds");
        static readonly int HeatSecondsId = Shader.PropertyToID("_HeatSeconds");
        static readonly int ColorId = Shader.PropertyToID("_BaseColor");

        readonly ShieldSurface surface;
        readonly ShieldImpacts impacts;
        readonly Mesh mesh;
        readonly MeshRenderer renderer;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Vector4[] points = new Vector4[MostImpacts];
        readonly Vector4[] heats = new Vector4[MostImpacts];
        readonly Light light;
        readonly Vector4 half;
        readonly float lightStrength;
        readonly float heatSeconds;
        readonly Color cooled;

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
            cooled = Color.white;
            if (material != null && material.HasProperty(SecondsId))
            {
                seconds = Mathf.Max(0.01f, material.GetFloat(SecondsId));
                heatSeconds = Mathf.Max(0.001f, material.GetFloat(HeatSecondsId));
                cooled = Hue(material.GetColor(ColorId));
            }

            impacts = new ShieldImpacts(MostImpacts, seconds);
            mesh = ShieldShape.Make(size);
            renderer = Shapes.CreatePart(name, parent, mesh, material);
            Root = renderer.transform;
            this.lightStrength = lightStrength;
            if (lightStrength > 0f)
            {
                light = new GameObject("Impact Light").AddComponent<Light>();
                light.transform.SetParent(Root, false);
                light.type = LightType.Point;
                light.range = surface.Radius * 4f;
                light.shadows = LightShadows.None;
            }

            Root.gameObject.SetActive(false);
        }

        /// <summary>What places the shield, its middle at its origin.</summary>
        public Transform Root { get; }

        /// <summary>How far from its middle the shield lies toward <paramref name="direction"/>, in its own space.</summary>
        public float ReachToward(Vector3 direction)
        {
            return surface.ReachToward(ToRules(direction));
        }

        /// <summary>
        /// Where a shot coming from <paramref name="direction"/>, along the line through <paramref name="through"/>,
        /// strikes the shield; all in its own space.
        /// </summary>
        public Vector3 Contact(Vector3 through, Vector3 direction)
        {
            System.Numerics.Vector3 contact = surface.Contact(ToRules(through), ToRules(direction));
            return new Vector3(contact.X, contact.Y, contact.Z);
        }

        /// <summary>
        /// A shot struck the shield at the moment <paramref name="at"/> of its owner's clock, at
        /// <paramref name="contact"/> on its surface in its own space, burning in the color <paramref name="heat"/>;
        /// <paramref name="strength"/> is 1 for an ordinary shot.
        /// </summary>
        public void Strike(double at, Vector3 contact, Color heat, float strength)
        {
            impacts.Add(new ShieldImpact(at, ToRules(contact), new System.Numerics.Vector3(heat.r, heat.g, heat.b), strength));
            Root.gameObject.SetActive(true);
        }

        /// <summary>Draws the shield as it stands at the moment <paramref name="now"/> of its owner's clock.</summary>
        public void Show(double now)
        {
            if (!Root.gameObject.activeSelf) return;

            impacts.Fade(now);
            if (impacts.Count == 0)
            {
                Root.gameObject.SetActive(false);
                return;
            }

            for (int i = 0; i < impacts.Count; i++)
            {
                ShieldImpact impact = impacts[i];
                points[i] = new Vector4(impact.Point.X, impact.Point.Y, impact.Point.Z, Mathf.Max(0f, (float)(now - impact.At)));
                heats[i] = new Vector4(impact.Heat.X, impact.Heat.Y, impact.Heat.Z, impact.Strength);
            }

            block.SetVectorArray(ImpactsId, points);
            block.SetVectorArray(HeatsId, heats);
            block.SetFloat(CountId, impacts.Count);
            block.SetVector(HalfId, half);
            renderer.SetPropertyBlock(block);
            ShowLight(impacts.Count - 1);
        }

        /// <summary>Destroys the shield and its mesh.</summary>
        public void Destroy()
        {
            // Its root may be gone already, with the scene or whatever it guarded.
            if (Root != null) Object.Destroy(Root.gameObject);
            Object.Destroy(mesh);
        }

        // The latest impact's light, just outside the shield so it falls on the side that was struck: the shot's color
        // at first, the shield's as it cools.
        void ShowLight(int latest)
        {
            if (light == null) return;

            Vector3 point = points[latest];
            float age = points[latest].w;
            float heat = Mathf.Exp(-age / heatSeconds);
            light.transform.localPosition = point * 1.25f;
            light.color = Color.Lerp(cooled, Hue(heats[latest]), heat);
            light.intensity = lightStrength * heats[latest].w * (heat + 0.35f * Mathf.Exp(-age / (heatSeconds * 3f)));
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
