using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// Where in space Dodge Practice's Dart flies: one sector for each Dodge level from the first, coming round again
    /// past the last (<see cref="DodgeSector"/>), each with its own planet, moon and nebula. A run starts in its
    /// level's sector. As a level is reached the Dart jumps to the next: the world draws out into the warp look, as
    /// in a rush, and a veil of deep blue, with thin streaks of light rushing out of the point flown toward, closes
    /// over the distant layer, the planet, the moon, the star, the backdrop and the fighting far off, while the new
    /// sector's take their place, then opens on them. The veil stands far ahead, behind the rocks and the dust, so
    /// the Dart, the lanes, the threats and the hints stay in view through a jump. The scene's fill light takes the
    /// color of each sector's planet, eased in as the veil opens, so the Dart's shaded side is lit as the planet would.
    ///
    /// A jump runs on the drill's time: it slows with a last call and holds still under the pause menu. Everything
    /// is made when the run starts; a jump allocates nothing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DodgeSectors : MonoBehaviour
    {
        static readonly int NebulaAId = Shader.PropertyToID("_NebulaA");
        static readonly int NebulaBId = Shader.PropertyToID("_NebulaB");
        static readonly int NebulaCId = Shader.PropertyToID("_NebulaC");
        static readonly int VoidColorId = Shader.PropertyToID("_VoidColor");
        static readonly int AmountId = Shader.PropertyToID("_Amount");
        static readonly int ClockId = Shader.PropertyToID("_Clock");
        static readonly int AspectId = Shader.PropertyToID("_Aspect");
        static readonly int SpanId = Shader.PropertyToID("_Span");

        [Tooltip("Shows each sector's planet and moon.")]
        [SerializeField] DodgeScenery scenery;
        [Tooltip("The fighting far off, cleared as the Dart leaves a sector.")]
        [SerializeField] DodgeSkirmish skirmish;
        [Tooltip("The space backdrop: each sector shows its own copy of its material, in the sector's nebula colors.")]
        [SerializeField] Backdrop sky;
        [Tooltip("The light on the Dart's shaded side, colored by each sector's planet.")]
        [SerializeField] Light fill;
        [Tooltip("The jump's veil (Squadra/DodgeJump).")]
        [SerializeField] Material veilMaterial;
        [Tooltip("The sectors, one for each Dodge level from the first; past the last they come round again.")]
        [SerializeField] List<DodgeSector> sectors = new List<DodgeSector>();

        [Header("Jump")]
        [Tooltip("Seconds of the drill a jump takes, from the warp's start until the new sector is clear.")]
        [SerializeField] float jumpSeconds = 2f;
        [Tooltip("How far ahead of the camera the veil stands: beyond the rocks and the dust, short of the fighting far "
            + "off and the planet.")]
        [SerializeField] float veilDistance = 30f;
        [Tooltip("How much larger than the view the veil is, so the camera's tilt and moves and the view's widening never "
            + "show its edge.")]
        [SerializeField] float veilMargin = 3f;

        Material[] skies;
        MeshRenderer veil;
        MaterialPropertyBlock block;
        int target;
        float age = -1f;
        bool swapped;
        double clock;
        Color shineFrom;
        Color shineTo;

        /// <summary>How far into a jump's warp look the drill is, from 0 to 1.</summary>
        public float Warp { get; private set; }

        /// <summary>True from a jump's start until the new sector is clear.</summary>
        public bool Jumping => age >= 0f;

        /// <summary>The name of the sector the Dart flies in at <paramref name="level"/>.</summary>
        public string NameAt(int level)
        {
            return sectors.Count > 0 ? sectors[IndexAt(level)].Name : string.Empty;
        }

        int IndexAt(int level)
        {
            return sectors.Count > 0 ? (Mathf.Max(1, level) - 1) % sectors.Count : 0;
        }

        /// <summary>Makes each sector's backdrop and the veil before <paramref name="stage"/>'s view, and enters <paramref name="level"/>'s sector.</summary>
        public void Build(DodgeStage stage, int level)
        {
            MeshRenderer backdrop = sky != null ? sky.GetComponent<MeshRenderer>() : null;
            if (sectors.Count == 0 || scenery == null || backdrop == null || veilMaterial == null || stage == null || stage.View == null)
            {
                Debug.LogError("Squadra: Dodge Practice's sectors are missing their list, scenery, backdrop or veil. "
                    + "Run Squadra > Build Dodge Practice Scene.", this);
                enabled = false;
                return;
            }

            Material shared = backdrop.sharedMaterial;
            skies = new Material[sectors.Count];
            for (int i = 0; i < sectors.Count; i++)
                skies[i] = SkyOf(shared, sectors[i]);
            block = new MaterialPropertyBlock();
            veil = BuildVeil(stage.View);
            Enter(IndexAt(level));
            if (fill != null) fill.color = shineTo;
        }

        /// <summary>Jumps to <paramref name="level"/>'s sector; one already under way starts over toward it.</summary>
        public void Jump(int level)
        {
            if (skies == null) return;

            target = IndexAt(level);
            age = 0f;
            swapped = false;
        }

        /// <summary>Moves a jump on by <paramref name="deltaTime"/> seconds of the drill.</summary>
        public void Advance(float deltaTime)
        {
            if (skies == null) return;

            clock += deltaTime;
            float amount = 0f;
            Warp = 0f;
            if (age >= 0f)
            {
                age += deltaTime;
                float t = jumpSeconds > 0f ? age / jumpSeconds : 1f;
                // The warp builds first; the veil closes as it peaks, the sectors change behind it, and it opens
                // again before the warp eases out.
                Warp = Smooth(t / 0.25f) * (1f - Smooth((t - 0.6f) / 0.4f));
                amount = Smooth((t - 0.1f) / 0.25f) * (1f - Smooth((t - 0.5f) / 0.3f));
                if (!swapped && t >= 0.42f)
                {
                    swapped = true;
                    Enter(target);
                }

                if (swapped && fill != null) fill.color = Color.Lerp(shineFrom, shineTo, Smooth((t - 0.42f) / 0.4f));

                if (t >= 1f)
                {
                    age = -1f;
                    amount = 0f;
                    Warp = 0f;
                }
            }

            veil.enabled = amount > 0.001f;
            if (veil.enabled)
            {
                block.SetFloat(AmountId, amount);
                block.SetFloat(ClockId, (float)clock);
                veil.SetPropertyBlock(block);
            }

            scenery.Veil(amount);
        }

        void Enter(int index)
        {
            DodgeSector sector = sectors[index];
            scenery.ShowWorlds(sector.Planet, sector.Moon);
            if (skies[index] != null) sky.Show(skies[index]);
            if (skirmish != null) skirmish.Clear();
            shineFrom = fill != null ? fill.color : sector.Shine;
            shineTo = sector.Shine;
        }

        static float Smooth(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        static Material SkyOf(Material shared, DodgeSector sector)
        {
            if (shared == null) return null;

            var sky = new Material(shared) { name = shared.name + " " + sector.Name };
            sky.SetColor(NebulaAId, sector.NebulaA);
            sky.SetColor(NebulaBId, sector.NebulaB);
            sky.SetColor(NebulaCId, sector.NebulaC);
            sky.SetColor(VoidColorId, sector.VoidColor);
            return sky;
        }

        // A quad straight ahead of the eye, across the way the Dart flies, wider and taller than the view: its middle
        // is the point flown toward, which the streaks rush out of.
        MeshRenderer BuildVeil(Camera view)
        {
            var go = new GameObject("Jump Veil");
            go.transform.SetParent(transform, false);
            Vector3 eye = transform.InverseTransformPoint(view.transform.position);
            go.transform.SetLocalPositionAndRotation(eye + Vector3.forward * veilDistance, Quaternion.identity);
            float height = 2f * veilDistance * Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad) * veilMargin;
            float width = height * Mathf.Max(view.aspect, 16f / 9f);
            go.transform.localScale = new Vector3(width, height, 1f);

            var mesh = new Mesh { name = "Jump Veil" };
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f),
            };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;

            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = veilMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            block.SetFloat(AspectId, width / height);
            block.SetFloat(SpanId, veilMargin);
            renderer.SetPropertyBlock(block);
            renderer.enabled = false;
            return renderer;
        }
    }
}
