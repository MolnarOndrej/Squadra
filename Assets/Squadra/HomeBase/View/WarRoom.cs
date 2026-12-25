using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// The room behind the bridge's windows: over the table in its middle turns a small copy of the galaxy above, and its
    /// light goes round with it over the walls, the desks and the crew that stands at it (<c>RoomLight.hlsl</c>). The
    /// point over the table is the mark <c>Table</c> in the citadel's model.
    /// </summary>
    public sealed class WarRoom : MonoBehaviour, IPlaceLoop
    {
        const string TableMark = "Table";
        // Tilted toward the front, where the windows are that one looks in through.
        static readonly Quaternion Lies = Quaternion.Euler(75f, 0f, 0f);

        static readonly int TurnId = Shader.PropertyToID("_Turn");
        static readonly int BoostId = Shader.PropertyToID("_Boost");
        static readonly int WorldCountId = Shader.PropertyToID("_WorldCount");
        static readonly int RoomLightId = Shader.PropertyToID("_RoomLight");
        static readonly int RoomGlowId = Shader.PropertyToID("_RoomGlow");

        [Tooltip("The galaxy's material.")]
        [SerializeField] Material galaxy;
        [Min(0.01f)]
        [SerializeField] float size = 0.46f;
        [Tooltip("Degrees it turns a second.")]
        [SerializeField] float turnSpeed = 13f;
        [Min(0f)]
        [SerializeField] float brightness = 1.9f;
        [Tooltip("Its light in the room.")]
        [ColorUsage(false, true)]
        [SerializeField] Color glow = new Color(4.2f, 3.6f, 10f);
        [Tooltip("How far its light gets: to the windows, not out of them.")]
        [Min(0.01f)]
        [SerializeField] float reach = 1.02f;
        [Tooltip("How much brighter both are while Command is highlighted.")]
        [Min(1f)]
        [SerializeField] float highlighted = 1.5f;

        Transform table;
        Mesh square;
        MaterialPropertyBlock block;
        RenderParams how;
        float turned;
        float level;

        public void SetHighlight(float highlight)
        {
            level = highlight;
        }

        void Awake()
        {
            foreach (Transform mark in GetComponentsInChildren<Transform>())
                if (mark.name == TableMark) table = mark;
            if (table == null || galaxy == null)
            {
                Debug.LogError("Squadra: the bridge lacks its galaxy's material or the mark " + TableMark + " in the citadel's model.", this);
                enabled = false;
                return;
            }

            square = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            block = new MaterialPropertyBlock();
            block.SetInteger(WorldCountId, 0);
            how = new RenderParams(galaxy) { matProps = block, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false };
        }

        void Update()
        {
            float bright = Mathf.Lerp(1f, highlighted, level);
            turned = Mathf.Repeat(turned + turnSpeed * Mathf.Deg2Rad * Time.unscaledDeltaTime, 2f * Mathf.PI);
            block.SetFloat(TurnId, turned);
            block.SetFloat(BoostId, brightness * bright);
            Vector3 at = table.position;
            Graphics.RenderMesh(how, square, 0, Matrix4x4.TRS(at, Lies, size * Vector3.one));
            Shader.SetGlobalVector(RoomLightId, new Vector4(at.x, at.y, at.z, turned));
            Shader.SetGlobalVector(RoomGlowId, new Vector4(glow.r * bright, glow.g * bright, glow.b * bright, reach));
        }

        void OnDisable()
        {
            Shader.SetGlobalVector(RoomGlowId, Vector4.zero);
        }
    }
}
