using System.Collections.Generic;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// Where Dodge Practice's home base stands in its orbit round the home world: one point for each Dodge level
    /// from the first, coming round again past the last (<see cref="DodgeOrbitPoint"/>). The place never changes:
    /// the same planet and moon, the same star and backdrop. What changes is the light. Each point turns the star's
    /// light on the planet and the moon, from day through dusk and night to dawn, always from the star's side; the
    /// star sets and rises, its glow, its flare and its light on the Dart with it; and the scene's fill light, the
    /// planet's glow on the Dart's shaded side, takes the point's color. The key light that reads the Dart's shape
    /// never changes, so the Dart reads the same at every point.
    ///
    /// A run starts at its level's point. As a level is reached, the world glides to the next point over a few
    /// seconds of the drill, slowing with a last call and holding still under the pause menu. Everything is made
    /// when the run starts; the glide allocates nothing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DodgeOrbit : MonoBehaviour
    {
        [Tooltip("The planet, the moon and the star the light falls from.")]
        [SerializeField] DodgeScenery scenery;
        [Tooltip("The light on the Dart's shaded side, colored by each point.")]
        [SerializeField] Light fill;
        [Tooltip("The star's light on the Dart: it dims and sets with the star.")]
        [SerializeField] Light starLight;
        [Tooltip("The orbit's points, one for each Dodge level from the first; past the last they come round again.")]
        [SerializeField] List<DodgeOrbitPoint> points = new List<DodgeOrbitPoint>();

        [Tooltip("Seconds of the drill the world takes to glide from one point to the next.")]
        [SerializeField] float glideSeconds = 6f;
        [Tooltip("How high above the planet's middle the star's light comes from, 0 for level with it and 1 for straight above.")]
        [SerializeField, Range(0f, 1f)] float lightRise = 0.5f;

        bool built;
        float starIntensity;
        float angle;
        float star;
        Color shine;
        float angleFrom;
        float starFrom;
        Color shineFrom;
        int target;
        float age = -1f;

        /// <summary>The name of the orbit point the base stands at for <paramref name="level"/>.</summary>
        public string NameAt(int level)
        {
            return points.Count > 0 ? points[IndexAt(level)].Name : string.Empty;
        }

        int IndexAt(int level)
        {
            return points.Count > 0 ? (Mathf.Max(1, level) - 1) % points.Count : 0;
        }

        /// <summary>Lights the world as it stands at <paramref name="level"/>'s point.</summary>
        public void Build(int level)
        {
            if (points.Count == 0 || scenery == null)
            {
                Debug.LogError("Squadra: Dodge Practice's orbit is missing its points or scenery. "
                    + "Run Squadra > Build Dodge Practice Scene.", this);
                enabled = false;
                return;
            }

            built = true;
            starIntensity = starLight != null ? starLight.intensity : 0f;
            DodgeOrbitPoint point = points[IndexAt(level)];
            angle = point.LightAngle;
            star = point.Star;
            shine = point.Fill;
            Apply();
        }

        /// <summary>Glides the world to <paramref name="level"/>'s point; a glide under way turns toward it from where it is.</summary>
        public void Glide(int level)
        {
            if (!built) return;

            angleFrom = angle;
            starFrom = star;
            shineFrom = shine;
            target = IndexAt(level);
            age = 0f;
        }

        /// <summary>Moves a glide on by <paramref name="deltaTime"/> seconds of the drill.</summary>
        public void Advance(float deltaTime)
        {
            if (!built || age < 0f) return;

            age += deltaTime;
            float t = glideSeconds > 0f ? Mathf.Clamp01(age / glideSeconds) : 1f;
            float eased = t * t * (3f - 2f * t);
            DodgeOrbitPoint point = points[target];
            angle = Mathf.Lerp(angleFrom, point.LightAngle, eased);
            star = Mathf.Lerp(starFrom, point.Star, eased);
            shine = Color.Lerp(shineFrom, point.Fill, eased);
            Apply();
            if (t >= 1f) age = -1f;
        }

        void Apply()
        {
            // Turned from in front of the worlds round their left, the star's side, toward behind them.
            float radians = angle * Mathf.Deg2Rad;
            float level = Mathf.Sqrt(Mathf.Max(0f, 1f - lightRise * lightRise));
            var direction = new Vector3(-Mathf.Sin(radians) * level, lightRise, Mathf.Cos(radians) * level);
            scenery.Daylight(direction, star);
            if (fill != null) fill.color = shine;
            if (starLight != null) starLight.intensity = starIntensity * star;
        }
    }
}
