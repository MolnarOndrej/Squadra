using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The base's welcome: as the commander arrives, its lights come on from the citadel outward. All of the hull's
    /// materials read how far they have got (<c>HomeBaseHull.shader</c>). Runs on real time.
    /// </summary>
    public sealed class BaseWaking : MonoBehaviour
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

        void Awake()
        {
            enabled = false;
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
            Shader.SetGlobalVector(WakingId, new Vector4(gone, enabled ? 1f : 0f, from.x, from.z));
        }

        void OnDestroy()
        {
            Shader.SetGlobalVector(WakingId, Vector4.zero);
        }
    }
}
