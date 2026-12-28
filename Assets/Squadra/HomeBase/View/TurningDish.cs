using UnityEngine;

namespace Squadra
{
    /// <summary>A dish turning slowly on its foot, looking out over the orbit. Runs on real time.</summary>
    public sealed class TurningDish : MonoBehaviour
    {
        [Tooltip("Degrees a second.")]
        [SerializeField] float speed = 14f;

        void Update()
        {
            transform.localRotation *= Quaternion.Euler(0f, speed * Time.unscaledDeltaTime, 0f);
        }
    }
}
