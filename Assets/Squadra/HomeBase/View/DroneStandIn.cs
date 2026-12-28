using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// A training drone hovering outside its hangar, in the shape Dodge Practice's drones have, until they get a model
    /// of their own. It drifts a little on the spot and has no part in the drill.
    /// </summary>
    public sealed class DroneStandIn : MonoBehaviour
    {
        const float Lift = 0.62f;
        const float Slide = 0.8f;

        [SerializeField] Material hullMaterial;
        [SerializeField] Material trimMaterial;
        [Tooltip("How far it drifts up and down.")]
        [SerializeField] float drift = 0.06f;
        [Min(0.1f)]
        [SerializeField] float driftSeconds = 5f;

        readonly Mesh[] meshes = new Mesh[3];
        Transform body;

        void Start()
        {
            body = new GameObject("Body").transform;
            body.SetParent(transform, false);
            meshes[0] = DroneShape.Make();
            meshes[1] = DroneShape.MakeArm(Lift);
            meshes[2] = DroneShape.MakeArm(Slide);
            Add("Core", meshes[0], Vector3.zero, Quaternion.identity);
            for (int barrel = 0; barrel < DroneShape.Barrels; barrel++)
            {
                Vector3 mouth = DroneShape.Barrel(barrel, Lift, Slide);
                var out2 = new Vector2(mouth.x, mouth.y);
                if (out2.sqrMagnitude < 0.01f) continue;   // the middle barrel is the core's

                Pose hinge = DroneShape.Hinge(barrel, Lift, Slide);
                Add("Arm", Mathf.Abs(mouth.y) > Mathf.Abs(mouth.x) ? meshes[1] : meshes[2], hinge.position, hinge.rotation);
            }
        }

        void Add(string part, Mesh mesh, Vector3 position, Quaternion rotation)
        {
            MeshRenderer made = Shapes.CreatePart(part, body, mesh, hullMaterial);
            if (mesh.subMeshCount > 1) made.sharedMaterials = new[] { hullMaterial, trimMaterial };
            made.transform.SetLocalPositionAndRotation(position, rotation);
        }

        void Update()
        {
            float angle = Time.unscaledTime * 2f * Mathf.PI / driftSeconds;
            body.localPosition = new Vector3(Mathf.Sin(angle * 0.63f) * drift, Mathf.Sin(angle) * drift, 0f);
        }

        void OnDestroy()
        {
            foreach (Mesh mesh in meshes)
                if (mesh != null) Destroy(mesh);
        }
    }
}
