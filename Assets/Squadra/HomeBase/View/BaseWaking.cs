using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The base's welcome: as the commander arrives, its lights come on from the citadel outward, section by section. The
    /// hull and the holograms read how far they have got (<c>BaseWaking.hlsl</c>). Runs on real time.
    /// </summary>
    [AutoStaticsCleanup]
    public sealed partial class BaseWaking : MonoBehaviour
    {
        static readonly int WakingId = Shader.PropertyToID("_BaseWaking");

        [Tooltip("The point the lights come on from.")]
        [SerializeField] Vector3 from = new Vector3(-1.2f, 0f, 3f);
        [Tooltip("Seconds before the first ones.")]
        [Min(0f)]
        [SerializeField] float pause = 0.35f;
        [Tooltip("Units a second.")]
        [Min(0.1f)]
        [SerializeField] float speed = 8f;
        [Tooltip("How far out the last ones are.")]
        [Min(0.1f)]
        [SerializeField] float reach = 18f;

        float gone;

        /// <summary>How long the base has been waking, for what comes up at a moment of its own; endless once all lights are on.</summary>
        public static float Seconds { get; private set; } = float.PositiveInfinity;

        void Awake()
        {
            enabled = false;
            Seconds = float.PositiveInfinity;
            Shader.SetGlobalVector(WakingId, Vector4.zero);
        }

        /// <summary>Puts all lights out and brings them on again.</summary>
        public void Begin()
        {
            gone = -pause * speed;
            enabled = true;
            Show();
        }

        void Update()
        {
            gone += Time.unscaledDeltaTime * speed;
            if (gone >= reach) enabled = false;
            Show();
        }

        void Show()
        {
            Seconds = enabled ? gone / speed + pause : float.PositiveInfinity;
            Shader.SetGlobalVector(WakingId, new Vector4(gone, enabled ? 1f : 0f, from.x, from.z));
        }

        /// <summary>How far a light at <paramref name="point"/> is on, from 0 to 1.</summary>
        public static float LitAt(Vector3 point)
        {
            Vector4 waking = Shader.GetGlobalVector(WakingId);
            if (waking.y < 0.5f) return 1f;

            return Mathf.Clamp01((waking.x - new Vector2(point.x - waking.z, point.z - waking.w).magnitude) * 0.8f);
        }

        void OnDestroy()
        {
            Seconds = float.PositiveInfinity;
            Shader.SetGlobalVector(WakingId, Vector4.zero);
        }
    }
}
