using UnityEngine;

namespace Squadra
{
    /// <summary>One look and formation scale shared by missions and both Sandbox views.</summary>
    [CreateAssetMenu(menuName = "Squadra/Fleet Style", fileName = "FleetStyle")]
    public sealed class FleetStyle : ScriptableObject
    {
        public const int MostMeshVertices = 256;

        [SerializeField] DartLook dartLook;
        [Tooltip("Invisible. Hides the Darts that are behind a planet or a moon.")]
        [SerializeField] Material globeMask;
        [SerializeField, Min(0.01f)] float dartLength = 0.24f;
        [Tooltip("Radius for shots, explosions and sparks in world units.")]
        [SerializeField, Min(0f)] float dotRadius = 0.055f;

        [Header("Formations")]
        [SerializeField, Min(0.01f)] float laneSpacing = 0.33f;
        [SerializeField, Min(0.01f)] float frontSpacing = 0.26f;
        [SerializeField, Min(0.01f)] float rowSpacing = 0.34f;
        [SerializeField, Min(0.01f)] float frontGap = 0.62f;
        [SerializeField, Min(0f)] float strayDistance = 0.1f;

        [Header("Transit")]
        [SerializeField, Min(0.01f)] float fileSpacing = 0.412f;
        [SerializeField, Min(0.01f)] float rankSpacing = 0.244f;
        [SerializeField, Min(0f)] float labelGap = 0.4f;

        public DartLook Look => dartLook;
        public Material GlobeMask => globeMask;
        public float DartLength => dartLength;
        public float DotRadius => dotRadius;
        public float LaneSpacing => laneSpacing;
        public float FrontSpacing => frontSpacing;
        public float RowSpacing => rowSpacing;
        public float FrontGap => frontGap;
        public float StrayDistance => strayDistance;
        public float FileSpacing => fileSpacing;
        public float RankSpacing => rankSpacing;
        public float LabelGap => labelGap;

        /// <summary>Check the assets at setup, before starting a mission or making the drive batches.</summary>
        public string DartProblem()
        {
            if (dartLook == null) return name + " has no Dart look. Run Squadra > Rebuild Mission Scene.";
            Mesh mesh = dartLook.BattlefieldModel;
            if (mesh == null) return dartLook.name + " has no prepared battlefield model.";
            if (!mesh.isReadable || mesh.vertexCount == 0 || mesh.vertexCount > MostMeshVertices
                || mesh.subMeshCount != 1 || mesh.GetTopology(0) != MeshTopology.Triangles
                || !mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal)
                || !mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0))
                return mesh.name + " must be a readable relief of at most 256 vertices with normals and panel codes.";
            if (!Usable(dartLook.BattlefieldHull, "Squadra/BattlefieldDart"))
                return dartLook.name + " needs a supported battlefield hull material.";
            if (!Usable(dartLook.BattlefieldDrive, "Squadra/DartDrive"))
                return dartLook.name + " needs a supported battlefield drive material.";
            if (dartLook.CloseUpModel == null || !dartLook.CloseUpModel.TryGetComponent(out DartCloseUp model)
                || model.MakeLayout() == null)
                return dartLook.name + " needs its close-up model with three positioning nozzles.";
            if (!dartLook.TryGetMuzzle(0, out _, out _) || !dartLook.TryGetMuzzle(1, out _, out _))
                return dartLook.name + " needs both named gun muzzles.";
            if (!Usable(globeMask, "Squadra/GlobeMask"))
                return name + " needs a supported globe mask material. Run Squadra > Rebuild Mission Scene.";
            return null;
        }

        static bool Usable(Material material, string shader)
        {
            return material != null && material.shader != null && material.shader.isSupported && material.shader.name == shader;
        }
    }
}
