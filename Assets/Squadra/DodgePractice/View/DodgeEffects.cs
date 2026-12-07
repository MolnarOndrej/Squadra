using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// Dodge Practice's passing effects, as particles: thruster gas puffed out as each move begins, sparks thrown off
    /// a hit, golden motes burst out of a last-call dodge or a caught Orb, and the dust streaming past that makes the
    /// Dart's flight felt. They glow through one additive material, each system with its own tint, round soft dots
    /// from a texture made here.
    ///
    /// The dust comes in two layers: far specks filling the view, and fewer, larger, faster ones passing close round
    /// the frame's edges where the stage leaves room, so they never cross a lane's line or a hint. Both stream past
    /// at the world's pace: faster, thicker and with longer streaks as the drill speeds up.
    ///
    /// The systems run at the drill's own rate, set every frame: still under the pause menu, slowed with the drill
    /// after a last-call dodge. Everything is made when the run starts; emitting allocates nothing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DodgeEffects : MonoBehaviour
    {
        const int DotSize = 64;
        static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Tooltip("An additive particle material; each effect tints its own copy.")]
        [SerializeField] Material glowMaterial;

        [Header("Thruster puffs")]
        [SerializeField] int puffCount = 14;
        [SerializeField] float puffSpeed = 1.6f;
        [SerializeField] float puffSize = 0.07f;
        [SerializeField] float puffSeconds = 0.4f;
        [SerializeField, ColorUsage(false, true)] Color puffColor = new Color(0.55f, 0.7f, 1f);

        [Header("Hit sparks")]
        [SerializeField] int sparkCount = 40;
        [SerializeField] float sparkSpeed = 3.5f;
        [SerializeField] float sparkSize = 0.025f;
        [SerializeField] float sparkSeconds = 0.45f;
        [SerializeField, ColorUsage(false, true)] Color sparkColor = new Color(5f, 1.8f, 0.4f);

        [Header("Orb burst")]
        [SerializeField] int moteCount = 28;
        [SerializeField] float moteSpeed = 1.8f;
        [SerializeField] float moteSize = 0.045f;
        [SerializeField] float moteSeconds = 0.6f;
        [SerializeField, ColorUsage(false, true)] Color moteColor = new Color(5f, 3.4f, 0.9f);

        [Header("Space dust")]
        [Tooltip("How fast the dust streams past, as the Dart's speed through it.")]
        [SerializeField] float flightSpeed = 9f;
        [SerializeField] float dustPerSecond = 70f;
        [SerializeField] float dustSize = 0.018f;
        [Tooltip("The box ahead of the Dart the dust comes out of, across and up.")]
        [SerializeField] Vector2 dustSpread = new Vector2(14f, 9f);
        [Tooltip("How far ahead of the Dart the dust comes from.")]
        [SerializeField] float dustAhead = 14f;
        [SerializeField, ColorUsage(false, true)] Color dustColor = new Color(0.7f, 0.8f, 1.1f);
        [Tooltip("How much thicker the dust gets for each step of the world's pace above the base: 0 keeps it as it is.")]
        [SerializeField, Range(0f, 2f)] float dustThickening = 0.6f;

        [Header("Near dust")]
        [SerializeField] float nearDustPerSecond = 14f;
        [SerializeField] float nearDustSize = 0.045f;
        [Tooltip("How much faster than the far dust the near dust passes.")]
        [SerializeField] float nearDustSpeedUp = 1.4f;
        [SerializeField, ColorUsage(false, true)] Color nearDustColor = new Color(0.55f, 0.65f, 0.9f);

        ParticleSystem puffs;
        ParticleSystem sparks;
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

            dot = BuildDot();
            puffs = Burst("Thruster Puffs", puffColor, puffCount * 4, false, 3f);
            sparks = Burst("Hit Sparks", sparkColor, sparkCount * 2, true, 0.6f);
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
            var material = new Material(glowMaterial) { name = glowMaterial.name + " Dot" };
            material.SetTexture(BaseMapId, dot);
            material.SetColor(BaseColorId, color);
            return material;
        }

        /// <summary>
        /// Runs every effect at <paramref name="rate"/> times real time, 0 holding them still, and streams the dust
        /// at the world's <paramref name="pace"/>, 1 at the base, through <paramref name="deltaTime"/> seconds of
        /// the drill.
        /// </summary>
        public void Flow(float deltaTime, float rate, float pace)
        {
            if (dust == null) return;

            SetRate(puffs, rate);
            SetRate(sparks, rate);
            SetRate(motes, rate);

            // Faster dust is the same dust moving on faster: its own clock runs at the pace, and it comes out
            // as much more often, so it stays as thick, then thicker by the thickening.
            float thickness = Thickness(pace);
            SetRate(dust, rate * pace);
            ParticleSystem.EmissionModule emission = dust.emission;
            emission.rateOverTimeMultiplier = dustPerSecond * thickness;
            dustRenderer.velocityScale = dustStreak * pace;

            SetRate(nearDust, rate * pace);
            nearDustRenderer.velocityScale = nearDustStreak * pace;
            nearDue += nearDustPerSecond * thickness * pace * deltaTime;
            for (; nearDue >= 1f; nearDue -= 1f)
                EmitNearDust(dustAhead);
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

        /// <summary>Thruster gas puffed out from <paramref name="at"/>, blown <paramref name="away"/>.</summary>
        public void Puff(Vector3 at, Vector3 away)
        {
            if (puffs == null) return;

            var emit = new ParticleSystem.EmitParams();
            for (int i = 0; i < puffCount; i++)
            {
                emit.position = at + Random.insideUnitSphere * 0.12f + away * 0.08f;
                emit.velocity = away * (puffSpeed * Random.Range(0.6f, 1.2f)) + Random.insideUnitSphere * (puffSpeed * 0.3f);
                emit.startSize = puffSize * Random.Range(0.7f, 1.3f);
                emit.startLifetime = puffSeconds * Random.Range(0.7f, 1.1f);
                emit.startColor = new Color(1f, 1f, 1f, Random.Range(0.35f, 0.6f));
                puffs.Emit(emit, 1);
            }
        }

        /// <summary>Sparks thrown off a hit at <paramref name="at"/> by a bolt flying <paramref name="along"/>.</summary>
        public void Sparks(Vector3 at, Vector3 along)
        {
            if (sparks == null) return;

            var emit = new ParticleSystem.EmitParams();
            for (int i = 0; i < sparkCount; i++)
            {
                Vector3 heading = (along * 0.7f + Random.onUnitSphere).normalized;
                emit.position = at + heading * 0.05f;
                emit.velocity = heading * (sparkSpeed * Random.Range(0.4f, 1.2f));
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

        // A soft round dot: white, its alpha falling off smoothly from the middle to nothing at the edge.
        static Texture2D BuildDot()
        {
            var texture = new Texture2D(DotSize, DotSize, TextureFormat.RGBA32, false)
            {
                name = "Dodge Glow Dot",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };

            var pixels = new Color32[DotSize * DotSize];
            float half = (DotSize - 1) * 0.5f;
            for (int y = 0; y < DotSize; y++)
                for (int x = 0; x < DotSize; x++)
                {
                    float r = Mathf.Clamp01(new Vector2(x - half, y - half).magnitude / half);
                    float a = 1f - r;
                    pixels[y * DotSize + x] = new Color32(255, 255, 255, (byte)(255f * a * a * a));
                }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}
