using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// Dodge Practice's passing effects, as particles: sparks thrown off a hit, and for a moment after it a thin
    /// trail of vapor and the odd spark venting from the struck side of the hull, streaming back as the Dart flies
    /// on; embers a plasma bolt sheds along its way, golden motes burst out of a last-call dodge or a caught Orb, and
    /// the dust streaming past that makes the Dart's flight felt. They glow through one additive material, each system with its own tint, round soft dots
    /// (<see cref="GlowDot"/>).
    ///
    /// The dust comes in two layers: far specks filling the view, and fewer, larger, faster ones passing close round
    /// the frame's edges where the stage leaves room, so they never cross a lane's line or a hint. Both stream past
    /// at the world's pace: faster, thicker and with longer streaks as the drill speeds up. Through a rush the near
    /// dust thickens further and both layers draw out into long streaks, the warp look, still round the frame's edges.
    ///
    /// The systems run at the drill's own rate, set every frame: still under the pause menu, slowed with the drill
    /// after a last-call dodge. Everything is made when the run starts; emitting allocates nothing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DodgeEffects : MonoBehaviour
    {
        static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Tooltip("An additive particle material; each effect tints its own copy.")]
        [SerializeField] Material glowMaterial;

        [Header("Hit sparks")]
        [SerializeField] int sparkCount = 40;
        [SerializeField] float sparkSpeed = 3.5f;
        [SerializeField] float sparkSize = 0.025f;
        [SerializeField] float sparkSeconds = 0.45f;
        [SerializeField, ColorUsage(false, true)] Color sparkColor = new Color(5f, 1.8f, 0.4f);

        [Header("Hit vent")]
        [Tooltip("Seconds the struck hull vents after a hit, thinning out as it goes.")]
        [SerializeField] float ventSeconds = 1.4f;
        [SerializeField] float ventPerSecond = 60f;
        [SerializeField] float ventSize = 0.06f;
        [Tooltip("How fast the vapor streams back from the Dart, at the base pace.")]
        [SerializeField] float ventDrift = 2.5f;
        [SerializeField, ColorUsage(false, true)] Color ventColor = new Color(1.1f, 1.25f, 1.6f);
        [Tooltip("Sparks the vent throws a second, at first.")]
        [SerializeField] float ventSparksPerSecond = 24f;

        [Header("Bolt embers")]
        [Tooltip("Embers a bolt sheds for each Dart length it flies.")]
        [SerializeField] float embersPerLength = 6f;
        [SerializeField] float emberSize = 0.01f;
        [SerializeField] float emberSeconds = 0.3f;
        [Tooltip("How fast an ember drifts off its bolt's way.")]
        [SerializeField] float emberDrift = 0.35f;
        [SerializeField, ColorUsage(false, true)] Color emberColor = new Color(4f, 1.2f, 0.25f);

        [Header("Orb burst")]
        [SerializeField] int moteCount = 28;
        [SerializeField] float moteSpeed = 1.8f;
        [SerializeField] float moteSize = 0.045f;
        [SerializeField] float moteSeconds = 0.6f;
        [SerializeField, ColorUsage(false, true)] Color moteColor = new Color(5f, 3.4f, 0.9f);

        [Header("Space dust")]
        [Tooltip("How fast the dust streams past, as the Dart's speed through it.")]
        [SerializeField] float flightSpeed = 9f;
        [SerializeField] float dustPerSecond = 80f;
        [SerializeField] float dustSize = 0.024f;
        [Tooltip("The box ahead of the Dart the dust comes out of, across and up.")]
        [SerializeField] Vector2 dustSpread = new Vector2(14f, 9f);
        [Tooltip("How far ahead of the Dart the dust comes from.")]
        [SerializeField] float dustAhead = 14f;
        [SerializeField, ColorUsage(false, true)] Color dustColor = new Color(0.9f, 1f, 1.35f);
        [Tooltip("How much thicker the dust gets for each step of the world's pace above the base: 0 keeps it as it is.")]
        [SerializeField, Range(0f, 2f)] float dustThickening = 0.6f;

        [Header("Near dust")]
        [SerializeField] float nearDustPerSecond = 20f;
        [SerializeField] float nearDustSize = 0.05f;
        [Tooltip("How much faster than the far dust the near dust passes.")]
        [SerializeField] float nearDustSpeedUp = 1.4f;
        [SerializeField, ColorUsage(false, true)] Color nearDustColor = new Color(0.55f, 0.65f, 0.9f);

        [Header("Rush")]
        [Tooltip("How many times thicker the near dust grows at the height of a rush.")]
        [SerializeField] float rushNearDust = 3f;
        [Tooltip("How many times longer the dust's streaks grow at the height of a rush.")]
        [SerializeField] float rushStretch = 2.5f;

        ParticleSystem sparks;
        ParticleSystem vapor;
        ParticleSystem embers;
        ParticleSystem motes;
        ParticleSystem dust;
        ParticleSystem nearDust;
        ParticleSystemRenderer dustRenderer;
        ParticleSystemRenderer nearDustRenderer;
        DodgeStage stage;
        Texture2D dot;
        float dustStreak;
        float nearDustStreak;
        float nearDue;
        Transform ventFrom;
        Vector3 ventPoint;
        float ventLeft;
        float ventDue;
        float ventSparkDue;

        /// <summary>Makes the effects; the dust starts already streaming, the near dust where <paramref name="room"/> leaves room.</summary>
        public void Build(DodgeStage room)
        {
            stage = room;
            if (glowMaterial == null)
            {
                Debug.LogError("Squadra: Dodge Practice's effects have no glow material. Run Squadra > Build Dodge Practice Scene.", this);
                enabled = false;
                return;
            }

            dot = GlowDot.Make("Dodge Glow Dot");
            sparks = Burst("Hit Sparks", sparkColor, sparkCount * 8, true, 0.6f);
            vapor = Burst("Hit Vapor", ventColor, 160, false, 3f);
            embers = Burst("Bolt Embers", emberColor, 600, true, 0.3f);
            motes = Burst("Orb Burst", moteColor, moteCount * 2, false, 0.4f);
            dust = Dust();
            dustRenderer = dust.GetComponent<ParticleSystemRenderer>();
            dustStreak = dustRenderer.velocityScale;
            nearDust = NearDust();
            nearDustRenderer = nearDust.GetComponent<ParticleSystemRenderer>();
            nearDustStreak = nearDustRenderer.velocityScale;
            for (int i = 0; i < nearDust.main.maxParticles / 2; i++)
                EmitNearDust(Random.Range(-4f, dustAhead));
        }

        /// <summary>A copy of the glow material showing a soft round dot in <paramref name="color"/>.</summary>
        public Material Glow(Color color)
        {
            return Glow(color, dot);
        }

        /// <summary>A copy of the glow material showing <paramref name="texture"/> in <paramref name="color"/>.</summary>
        public Material Glow(Color color, Texture texture)
        {
            var material = new Material(glowMaterial) { name = glowMaterial.name + " " + texture.name };
            material.SetTexture(BaseMapId, texture);
            material.SetColor(BaseColorId, color);
            return material;
        }

        /// <summary>
        /// The embers a bolt sheds flying from <paramref name="from"/> to <paramref name="to"/> this frame, left behind
        /// along its way; <paramref name="due"/> carries the share of an ember left over to the next frame.
        /// </summary>
        public void Embers(Vector3 from, Vector3 to, ref float due)
        {
            if (embers == null) return;

            Vector3 along = to - from;
            float travel = along.magnitude;
            due += embersPerLength * travel;
            Vector3 heading = travel > 1e-6f ? along / travel : Vector3.zero;
            var emit = new ParticleSystem.EmitParams();
            for (; due >= 1f; due -= 1f)
            {
                emit.position = Vector3.Lerp(from, to, Random.value);
                // Left behind as the bolt flies on, keeping a little of its way, and drifting off it.
                emit.velocity = heading * (emberDrift * 0.5f) + Random.insideUnitSphere * emberDrift;
                emit.startSize = emberSize * Random.Range(0.5f, 1.3f);
                emit.startLifetime = emberSeconds * Random.Range(0.5f, 1.1f);
                emit.startColor = Color.white;
                embers.Emit(emit, 1);
            }
        }

        /// <summary>
        /// Runs every effect at <paramref name="rate"/> times real time, 0 holding them still, and streams the dust
        /// at the world's <paramref name="pace"/>, 1 at the base, through <paramref name="deltaTime"/> seconds of
        /// the drill, drawn out by how far into a rush's look the drill is, <paramref name="rush"/>, from 0 to 1.
        /// </summary>
        public void Flow(float deltaTime, float rate, float pace, float rush)
        {
            if (dust == null) return;

            SetRate(sparks, rate);
            SetRate(vapor, rate);
            SetRate(embers, rate);
            SetRate(motes, rate);

            // Faster dust is the same dust moving on faster: its own clock runs at the pace, and it comes out
            // as much more often, so it stays as thick, then thicker by the thickening.
            float thickness = Thickness(pace);
            SetRate(dust, rate * pace);
            ParticleSystem.EmissionModule emission = dust.emission;
            emission.rateOverTimeMultiplier = dustPerSecond * thickness;
            float stretch = 1f + (rushStretch - 1f) * rush;
            dustRenderer.velocityScale = dustStreak * pace * stretch;

            SetRate(nearDust, rate * pace);
            nearDustRenderer.velocityScale = nearDustStreak * pace * stretch;
            nearDue += nearDustPerSecond * thickness * pace * (1f + (rushNearDust - 1f) * rush) * deltaTime;
            for (; nearDue >= 1f; nearDue -= 1f)
                EmitNearDust(dustAhead);

            Vent(deltaTime, pace);
        }

        /// <summary>
        /// Starts the hull venting from <paramref name="point"/> on <paramref name="hull"/>, in its own space, for a
        /// moment after a hit; a later hit starts it over from there.
        /// </summary>
        public void StartVent(Transform hull, Vector3 point)
        {
            ventFrom = hull;
            ventPoint = point;
            ventLeft = ventSeconds;
        }

        // Vapor and the odd spark from the vent, thinning out as it closes, streaming back at the world's pace.
        void Vent(float deltaTime, float pace)
        {
            if (ventLeft <= 0f || ventFrom == null) return;

            ventLeft -= deltaTime;
            float strength = ventSeconds > 0f ? Mathf.Clamp01(ventLeft / ventSeconds) : 0f;
            Vector3 at = ventFrom.TransformPoint(ventPoint);
            Vector3 back = -transform.forward * (ventDrift * pace);

            ventDue += ventPerSecond * strength * deltaTime;
            var emit = new ParticleSystem.EmitParams { startColor = Color.white };
            for (; ventDue >= 1f; ventDue -= 1f)
            {
                emit.position = at + Random.insideUnitSphere * 0.02f;
                emit.velocity = back + Random.insideUnitSphere * 0.3f;
                emit.startSize = ventSize * Random.Range(0.6f, 1.3f);
                emit.startLifetime = Random.Range(0.4f, 0.8f);
                vapor.Emit(emit, 1);
            }

            ventSparkDue += ventSparksPerSecond * strength * strength * deltaTime;
            for (; ventSparkDue >= 1f; ventSparkDue -= 1f)
            {
                emit.position = at;
                emit.velocity = back * 0.5f + Random.onUnitSphere * (sparkSpeed * 0.4f);
                emit.startSize = sparkSize * Random.Range(0.5f, 1f);
                emit.startLifetime = sparkSeconds * Random.Range(0.3f, 0.7f);
                sparks.Emit(emit, 1);
            }
        }

        float Thickness(float pace)
        {
            return 1f + dustThickening * Mathf.Max(0f, pace - 1f);
        }

        // A near speck at <paramref name="ahead"/>, out where the stage leaves room, flying straight past.
        void EmitNearDust(float ahead)
        {
            Vector2 across = stage != null ? stage.ClearPoint(nearDustSize) : new Vector2(dustSpread.x * 0.5f, 0f);
            float speed = flightSpeed * nearDustSpeedUp;
            var emit = new ParticleSystem.EmitParams
            {
                position = new Vector3(across.x, across.y, ahead),
                velocity = new Vector3(0f, 0f, -speed),
                startSize = nearDustSize * Random.Range(0.6f, 1.4f),
                startLifetime = (ahead + 8f) / speed,
                startColor = new Color(1f, 1f, 1f, Random.Range(0.3f, 0.8f)),
            };
            nearDust.Emit(emit, 1);
        }

        /// <summary>
        /// Sparks splashing off the shield where a shot struck it at <paramref name="at"/>, the shield facing
        /// <paramref name="outward"/> there: out along the surface and a little off it, never through it. The larger
        /// the impact, its <paramref name="size"/> 1 for a bolt's, the more of them and the faster.
        /// </summary>
        public void Sparks(Vector3 at, Vector3 outward, float size)
        {
            if (sparks == null) return;

            var emit = new ParticleSystem.EmitParams();
            int count = Mathf.RoundToInt(sparkCount * size);
            float speed = sparkSpeed * (0.5f + 0.5f * size);
            for (int i = 0; i < count; i++)
            {
                Vector3 sideways = Vector3.ProjectOnPlane(Random.onUnitSphere, outward).normalized;
                Vector3 heading = (sideways + outward * Random.Range(0.1f, 0.9f)).normalized;
                emit.position = at + heading * 0.02f;
                emit.velocity = heading * (speed * Random.Range(0.4f, 1.2f));
                emit.startSize = sparkSize * Random.Range(0.6f, 1.4f);
                emit.startLifetime = sparkSeconds * Random.Range(0.5f, 1.1f);
                emit.startColor = Color.white;
                sparks.Emit(emit, 1);
            }
        }

        /// <summary>Golden motes bursting out of <paramref name="at"/>, swept a little <paramref name="along"/>.</summary>
        public void OrbBurst(Vector3 at, Vector3 along)
        {
            if (motes == null) return;

            var emit = new ParticleSystem.EmitParams();
            for (int i = 0; i < moteCount; i++)
            {
                Vector3 heading = Random.onUnitSphere;
                emit.position = at + heading * 0.05f;
                emit.velocity = heading * (moteSpeed * Random.Range(0.4f, 1f)) + along * (moteSpeed * 0.5f);
                emit.startSize = moteSize * Random.Range(0.5f, 1.2f);
                emit.startLifetime = moteSeconds * Random.Range(0.6f, 1.1f);
                emit.startColor = Color.white;
                motes.Emit(emit, 1);
            }
        }

        static void SetRate(ParticleSystem system, float rate)
        {
            ParticleSystem.MainModule main = system.main;
            main.simulationSpeed = rate;
        }

        // ------------------------------------------------------------------ building

        // A system that only emits when told, its particles fading out and growing by <paramref name="growth"/>.
        ParticleSystem Burst(string name, Color tint, int max, bool stretched, float growth)
        {
            ParticleSystem system = NewSystem(name, tint, stretched);
            ParticleSystem.MainModule main = system.main;
            main.loop = false;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;

            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, growth));

            if (stretched)
            {
                ParticleSystem.LimitVelocityOverLifetimeModule limit = system.limitVelocityOverLifetime;
                limit.enabled = true;
                limit.drag = 4f;
            }

            system.Play();
            return system;
        }

        // The dust: specks streaming toward the camera from a box ahead of the Dart, already flowing at the start.
        ParticleSystem Dust()
        {
            ParticleSystem system = NewSystem("Space Dust", dustColor, true);
            system.transform.SetLocalPositionAndRotation(new Vector3(0f, -dustSpread.y * 0.25f, dustAhead), Quaternion.Euler(0f, 180f, 0f));

            float seconds = (dustAhead + 8f) / Mathf.Max(0.1f, flightSpeed);
            ParticleSystem.MainModule main = system.main;
            main.loop = true;
            main.prewarm = true;
            main.duration = seconds;
            main.startLifetime = seconds;
            main.startSpeed = flightSpeed;
            main.startSize = new ParticleSystem.MinMaxCurve(dustSize * 0.5f, dustSize * 1.4f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 0.25f), Color.white);
            // Room for the dust as thick as the cap's pace, twice the base, makes it.
            main.maxParticles = Mathf.CeilToInt(dustPerSecond * Thickness(2f) * seconds) + 16;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = true;
            emission.rateOverTime = dustPerSecond;

            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(dustSpread.x, dustSpread.y, 0.5f);

            system.Play();
            return system;
        }

        // The near dust: specks emitted one by one where the stage leaves room, so nothing streams on its own.
        ParticleSystem NearDust()
        {
            ParticleSystem system = NewSystem("Near Dust", nearDustColor, true);
            float seconds = (dustAhead + 8f) / Mathf.Max(0.1f, flightSpeed * nearDustSpeedUp);
            ParticleSystem.MainModule main = system.main;
            main.loop = true;
            main.duration = seconds;
            main.maxParticles = Mathf.CeilToInt(nearDustPerSecond * Thickness(2f) * seconds) + 8;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            system.Play();
            return system;
        }

        ParticleSystem NewSystem(string name, Color tint, bool stretched)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.SetActive(false); // configured before it first plays
            var system = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.useUnscaledTime = true;
            main.startSpeed = 0f;
            main.gravityModifier = 0f;

            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;

            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.6f, 0.5f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Glow(tint);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.renderMode = stretched ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            renderer.velocityScale = stretched ? 0.04f : 0f;
            renderer.lengthScale = stretched ? 2f : 1f;
            go.SetActive(true);
            return system;
        }
    }
}
