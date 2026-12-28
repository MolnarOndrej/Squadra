using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// Fine dust and flakes of ice from the planet's rings, drifting through the space round the base. It is thin, and
    /// shines only where it lies toward the star, as dust in front of a lamp does; elsewhere hardly a flake is seen, and
    /// none before the planet.
    /// <c>StarDust.shader</c> moves it on its own, so it costs nothing a frame here.
    /// Dodge Practice's dust (<see cref="DodgeEffects"/>) only looks alike: it streams past a flying Dart and thickens in a
    /// rush, so the two stay apart.
    /// </summary>
    public sealed class StarDust : MonoBehaviour
    {
        static readonly int StarDirectionId = Shader.PropertyToID("_StarDirection");
        static readonly int PlanetCentreId = Shader.PropertyToID("_PlanetCentre");
        static readonly int PlanetRadiusId = Shader.PropertyToID("_PlanetRadius");
        static readonly int PlanetId = Shader.PropertyToID("_Planet");
        static readonly int BoxId = Shader.PropertyToID("_Box");

        [SerializeField] Material material;
        [Range(1, 1000)]
        [SerializeField] int flakes = 640;
        [Tooltip("The box it drifts through, round this object: from in front of the camera to behind the base.")]
        [SerializeField] Vector3 box = new Vector3(40f, 18f, 44f);

        Mesh quads;

        void Start()
        {
            Material sky = RenderSettings.skybox;
            if (material == null || sky == null || !sky.HasProperty(StarDirectionId))
            {
                Debug.LogError("Squadra: the base's dust lacks its material or a sky with a star. Run Squadra > Build Base of Operations Scene.", this);
                enabled = false;
                return;
            }

            // Its flakes sway a little out of the box.
            quads = NumberedQuads.Make("Star Dust", flakes, new Bounds(Vector3.zero, box + Vector3.one));
            var block = new MaterialPropertyBlock();
            block.SetVector(StarDirectionId, sky.GetVector(StarDirectionId).normalized);
            Vector4 planet = sky.GetVector(PlanetCentreId);
            planet.w = sky.GetFloat(PlanetRadiusId);
            block.SetVector(PlanetId, planet);
            block.SetVector(BoxId, box);
            gameObject.AddComponent<MeshFilter>().sharedMesh = quads;
            var drawn = gameObject.AddComponent<MeshRenderer>();
            drawn.sharedMaterial = material;
            drawn.shadowCastingMode = ShadowCastingMode.Off;
            drawn.receiveShadows = false;
            drawn.SetPropertyBlock(block);
        }

        void OnDestroy()
        {
            Destroy(quads);
        }
    }
}
