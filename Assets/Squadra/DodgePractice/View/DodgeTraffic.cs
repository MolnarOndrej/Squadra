using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The home base at work round Dodge Practice's range, beyond the rocks: flights of two to four Darts in
    /// formation, small white-blue streaks, heading out from the base or coming home. A flight heading out comes in
    /// over the top edge of the view from the base behind the camera and shrinks into the distance; one coming home
    /// grows out of the distance and passes out over the top edge. More fly as the Dodge level rises, from a few a
    /// minute at the first level to the most from the eighth. No enemy comes near the base.
    ///
    /// It keeps to the upper corners of the view, either side of the lane from ahead and above the side lanes, clear
    /// of the display's card and the pause button, so none of it crosses a lane or a hint; it is small and cool, so
    /// none of it can pass for a threat or an Orb. It runs on the drill's time: still under the pause menu, slowed
    /// with a last call. Everything is made when the run starts; nothing it does allocates.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DodgeTraffic : MonoBehaviour
    {
        [Tooltip("Lends its glow material to the Darts.")]
        [SerializeField] DodgeEffects effects;

        [Header("How many")]
        [Tooltip("Flights a minute: at the first Dodge level, and from the fullest level on.")]
        [SerializeField] Vector2 flightsPerMinute = new Vector2(3f, 12f);
        [Tooltip("The Dodge level from which as many fly as ever do.")]
        [SerializeField] int fullFromLevel = 8;
        [Tooltip("The chance that a flight is heading out rather than coming home.")]
        [SerializeField, Range(0f, 1f)] float outboundChance = 0.5f;

        [Header("Where")]
        [Tooltip("How far ahead of the camera a flight passes the top edge, and how far off it is at its farthest: "
            + "beyond the rocks, short of the planet.")]
        [SerializeField] Vector2 depth = new Vector2(12f, 40f);
        [Tooltip("The patch of the view on the right it keeps to, in shares of the view across and up.")]
        [SerializeField] Rect rightPatch = new Rect(0.57f, 0.6f, 0.36f, 0.3f);
        [Tooltip("The patch of the view on the left it keeps to, clear of the display's card.")]
        [SerializeField] Rect leftPatch = new Rect(0.23f, 0.6f, 0.21f, 0.3f);
        [Tooltip("How far above the top edge, as a share of the view, a flight starts or ends, so it comes in unseen.")]
        [SerializeField] float overEdge = 0.15f;

        [Header("Darts")]
        [SerializeField] float shipSize = 0.45f;
        [Tooltip("How fast the Darts fly, in units a second.")]
        [SerializeField] float shipSpeed = 9f;
        [Tooltip("How far apart the Darts of a flight fly.")]
        [SerializeField] float spacing = 1.4f;
        [SerializeField, ColorUsage(false, true)] Color shipColor = new Color(1.4f, 2.4f, 4.5f);

        Camera view;
        ParticleSystem ships;
        float due = -1f;

        /// <summary>Makes the Darts, placed in <paramref name="stage"/>'s view.</summary>
        public void Build(DodgeStage stage)
        {
            view = stage != null ? stage.View : null;
            if (effects == null || view == null)
            {
                Debug.LogError("Squadra: Dodge Practice's traffic is missing its effects or view. "
                    + "Run Squadra > Build Dodge Practice Scene.", this);
                enabled = false;
                return;
            }

            ships = NewSystem("Base Traffic", shipColor, 96);
        }

        /// <summary>
        /// Moves the traffic on by <paramref name="deltaTime"/> seconds of the drill, running at <paramref name="rate"/>
        /// times real time, as much of it as the Dodge <paramref name="level"/> brings.
        /// </summary>
        public void Advance(float deltaTime, float rate, int level)
        {
            if (ships == null) return;

            ParticleSystem.MainModule main = ships.main;
            main.simulationSpeed = rate;

            float share = fullFromLevel > 1 ? Mathf.Clamp01((level - 1) / (float)(fullFromLevel - 1)) : 1f;
            float perSecond = Mathf.Lerp(flightsPerMinute.x, flightsPerMinute.y, share) / 60f;
            if (Due(perSecond, deltaTime)) Flight();
        }

        // True when the next flight is due; spaced at random about 1 / rate apart, the first after a share of that.
        bool Due(float rate, float deltaTime)
        {
            if (rate <= 0f)
            {
                due = -1f;
                return false;
            }

            if (due < 0f) due = Random.Range(0.1f, 0.6f) / rate;
            due -= deltaTime;
            if (due > 0f) return false;

            due = Random.Range(0.5f, 1.5f) / rate;
            return true;
        }

        // A flight between the top edge, near, and a point far off in one patch: heading out or coming home.
        void Flight()
        {
            Rect patch = Random.value < 0.5f ? leftPatch : rightPatch;
            float across = Random.value;
            Vector3 near = view.ViewportToWorldPoint(new Vector3(patch.x + patch.width * across, 1f + overEdge, depth.x));
            Vector3 far = view.ViewportToWorldPoint(new Vector3(
                patch.x + patch.width * Mathf.Clamp01(across + Random.Range(-0.3f, 0.3f)),
                patch.y + patch.height * Random.Range(0f, 0.6f), depth.y));
            bool outbound = Random.value < outboundChance;
            Vector3 from = outbound ? near : far;
            Vector3 to = outbound ? far : near;

            Vector3 way = to - from;
            float length = way.magnitude;
            Vector3 heading = length > 1e-4f ? way / length : Vector3.forward;
            Vector3 side = view.transform.right;
            float speed = Mathf.Max(0.1f, shipSpeed);
            float seconds = length / speed;
            int count = Random.Range(2, 5);

            var emit = new ParticleSystem.EmitParams { velocity = heading * speed, startColor = Color.white };
            for (int i = 0; i < count; i++)
            {
                // In a V behind the lead.
                int rank = (i + 1) / 2;
                float wing = i == 0 ? 0f : (i % 2 == 0 ? 1f : -1f);
                emit.position = from - heading * (rank * spacing) + side * (wing * rank * spacing * 0.7f);
                emit.startSize = shipSize * (i == 0 ? 1.1f : Random.Range(0.85f, 1f));
                emit.startLifetime = seconds;
                ships.Emit(emit, 1);
            }
        }

        // A system that emits only when told, in world space, its particles fading in and out quickly, drawn as
        // streaks along their way.
        ParticleSystem NewSystem(string name, Color tint, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.SetActive(false); // configured before it first plays
            var system = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.useUnscaledTime = true;
            main.loop = false;
            main.startSpeed = 0f;
            main.gravityModifier = 0f;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;

            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(1f, 0.9f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = effects.Glow(tint);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.03f;
            renderer.lengthScale = 1.5f;
            go.SetActive(true);
            system.Play();
            return system;
        }
    }
}
