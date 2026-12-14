using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// Dodge Practice's big moments in the screen's grade, over the game's post-processing and the practice's own
    /// look: a hit jolts the picture, splitting its colors at the edges for a moment (the hit's volume), and a
    /// last-call dodge's slow motion cools and drains the world, so the golden streak and the near miss stand out,
    /// easing back with the drill's speed (the last call's volume), and a rush closes a cool, darker edge round the
    /// picture as it speeds the world up (the rush's volume). It shows, and decides nothing.
    ///
    /// Each look is a global volume whose weight it sets; their profiles hold the looks, so they are tuned there.
    /// Setting a weight allocates nothing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DodgeGrade : MonoBehaviour
    {
        [Tooltip("The hit's look, weighted in as a hit lands.")]
        [SerializeField] Volume hitVolume;
        [Tooltip("The last call's look, weighted in with its slow motion.")]
        [SerializeField] Volume lastCallVolume;
        [Tooltip("The rush's look, weighted in with the rush.")]
        [SerializeField] Volume rushVolume;
        [Tooltip("Real seconds a hit's jolt takes to die away.")]
        [SerializeField] float hitSeconds = 0.4f;

        float hitAge = float.PositiveInfinity;

        /// <summary>A hit lands: the jolt starts.</summary>
        public void Hit()
        {
            hitAge = 0f;
        }

        /// <summary>
        /// Moves the hit's jolt on by <paramref name="realTime"/> seconds, none while paused, and weights the last
        /// call's look by <paramref name="slowMotion"/>: 1 at the slowest of its slow motion, 0 at full speed, and
        /// the rush's by <paramref name="rush"/>, from 0 to 1.
        /// </summary>
        public void Show(float realTime, float slowMotion, float rush)
        {
            hitAge += realTime;
            float left = hitSeconds > 0f ? Mathf.Clamp01(1f - hitAge / hitSeconds) : 0f;
            if (hitVolume != null) hitVolume.weight = left * left;
            if (lastCallVolume != null) lastCallVolume.weight = Mathf.Clamp01(slowMotion);
            if (rushVolume != null) rushVolume.weight = Mathf.Clamp01(rush);
        }

        void OnDisable()
        {
            if (hitVolume != null) hitVolume.weight = 0f;
            if (lastCallVolume != null) lastCallVolume.weight = 0f;
            if (rushVolume != null) rushVolume.weight = 0f;
        }
    }
}
