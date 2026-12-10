using Squadra.Visuals;
using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// A Dart's exhaust as particles, as its <see cref="DartLook"/> sets it: hot streaks thrown out of each
    /// positioning thruster's jet while it fires, with a flash at the port as it lights, and a stream of hot streaks
    /// out of the main engine with its plume's brightness. The particles are left in space as they leave, keeping only
    /// part of the Dart's motion, so they trail behind a Dart that moves and bend away as it turns. They leave
    /// white-hot and turn to the owner's color as they fade, through the look's one additive material, which each
    /// part tints.
    ///
    /// They run on the steps the close-up model takes, on its clock: still while a drill pauses, slow while it
    /// slows. Everything is made with the model, and stays switched off until its first step, so a scene that
    /// measures the model as it comes in measures the Dart, not empty particle systems; a step allocates nothing.
    /// </summary>
    public sealed class DartExhaust
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");

        // How many particles each part can show at once: far more than its rates and lifetimes keep alive.
        const int MostStreaks = 1000;
        const int MostFlashes = 64;
        const int MostStream = 1000;

        readonly Transform owner;
        readonly DartLook look;
        readonly Transform[] jets;
        readonly Transform nozzle;
        readonly GameObject root;
        readonly Texture2D dot;
        readonly ParticleSystem streaks;
        readonly ParticleSystem flashes;
        readonly ParticleSystem stream;
        readonly ExhaustTally[] jetTallies;
        readonly ExhaustTally streamTally = new ExhaustTally();
        readonly float[] lastFiring;
        Vector3 lastPosition;
        bool placed;
        Color paint;
        bool painted;

        /// <summary>
        /// The exhaust of the model at <paramref name="owner"/>, out of its thrusters'
        /// <paramref name="thrusterJets"/> (each streams along its +X) and its engine's mount point at the
        /// <paramref name="nozzle"/> (which streams along its -X), painted <paramref name="paint"/>.
        /// </summary>
        public DartExhaust(Transform owner, DartLook look, Renderer[] thrusterJets, Transform nozzle, Color paint)
        {
            this.owner = owner;
            this.look = look;
            this.nozzle = nozzle;
            jets = new Transform[thrusterJets.Length];
            jetTallies = new ExhaustTally[thrusterJets.Length];
            lastFiring = new float[thrusterJets.Length];
            for (int i = 0; i < thrusterJets.Length; i++)
            {
                jets[i] = thrusterJets[i] != null ? thrusterJets[i].transform : null;
                jetTallies[i] = new ExhaustTally();
            }

            root = new GameObject("Exhaust") { layer = owner.gameObject.layer };
            root.SetActive(false);
            root.transform.SetParent(owner, false);
            dot = GlowDot.Make("Dart Exhaust Dot");
            var block = new MaterialPropertyBlock();
            streaks = NewSystem("Jet Streaks", MostStreaks, look.JetStreakStretch, look.JetStreakBrightness, Fading(1f, 0.4f), block);
            flashes = NewSystem("Jet Flashes", MostFlashes, 0f, look.FlashBrightness, Fading(0.7f, 1.4f), block);
            stream = NewSystem("Engine Stream", MostStream, look.StreamStretch, look.StreamBrightness, Fading(1f, 0.35f), block);
            Paint(paint);
        }

        /// <summary>Tints what leaves from now on, and what is out already, in the owner's color.</summary>
        public void Paint(Color color)
        {
            if (painted && color == paint) return;
            paint = color;
            painted = true;

            // White as it leaves, then the owner's color warmed toward white, fading out.
            Color hot = Color.Lerp(color, Color.white, 0.25f);
            hot.a = 1f;
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(hot, 0.35f), new GradientColorKey(hot, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.6f, 0.4f), new GradientAlphaKey(0f, 1f) });
            SetFade(streaks, fade);
            SetFade(flashes, fade);
            SetFade(stream, fade);
        }

        /// <summary>
        /// Moves on by <paramref name="deltaTime"/> seconds of the model's clock (zero holds everything still), with
        /// each jet firing as hard as <paramref name="jetFiring"/> says, from 0 to 1, in the jets' order, and the
        /// engine's plume as bright as <paramref name="plumeBrightness"/>.
        /// </summary>
        public void Step(float deltaTime, float[] jetFiring, float plumeBrightness)
        {
            if (root.layer != owner.gameObject.layer) SetLayer(owner.gameObject.layer);
            if (!root.activeSelf) root.SetActive(true);

            Vector3 position = owner.position;
            Vector3 motion = Vector3.zero;
            if (placed && deltaTime > 0f) motion = (position - lastPosition) / deltaTime;
            if (deltaTime > 0f || !placed)
            {
                lastPosition = position;
                placed = true;
            }

            if (deltaTime > 0f)
            {
                float scale = owner.lossyScale.x;
                Vector3 back = nozzle != null ? -nozzle.right : -owner.right;
                FireJets(deltaTime, jetFiring, motion, back, scale);
                FireEngine(deltaTime, plumeBrightness, motion, scale);
            }

            streaks.Simulate(deltaTime, false, false, false);
            flashes.Simulate(deltaTime, false, false, false);
            stream.Simulate(deltaTime, false, false, false);
        }

        /// <summary>Destroys the particles and what they were made with.</summary>
        public void Destroy()
        {
            Object.Destroy(root);
            Object.Destroy(dot);
        }

        // Streaks out along each firing jet, and a flash and a handful at once as one lights.
        void FireJets(float deltaTime, float[] jetFiring, Vector3 motion, Vector3 back, float scale)
        {
            Vector3 carried = motion * look.JetKeepsMotion + back * (look.JetDrift * scale);
            int count = Mathf.Min(jets.Length, jetFiring.Length);
            for (int i = 0; i < count; i++)
            {
                float firing = jetFiring[i];
                bool lights = firing > look.JetLightsAt && lastFiring[i] <= look.JetLightsAt;
                lastFiring[i] = firing;
                Transform jet = jets[i];
                if (jet == null) continue;

                Vector3 along = jet.right;
                Vector3 port = jet.position;
                if (lights) Emit(flashes, port + along * (0.012f * scale), carried, look.FlashSeconds, look.FlashSize * scale, 1f, Random.value * 360f);

                if (firing <= look.JetStreaksFrom)
                {
                    jetTallies[i].Clear();
                    continue;
                }

                int streakCount = jetTallies[i].Take(look.JetStreaksPerSecond * firing, deltaTime, MostStreaks);
                if (lights) streakCount += look.JetStreaksAtLighting;
                float alpha = 0.63f + 0.37f * firing;
                for (int s = 0; s < streakCount; s++)
                {
                    Vector3 direction = Cone(along, look.JetSpread);
                    Emit(streaks, port + direction * (0.01f * scale * Random.value),
                        carried + direction * (Between(look.JetStreakSpeed) * scale),
                        Between(look.JetStreakSeconds), Between(look.JetStreakSize) * scale, alpha, 0f);
                }
            }
        }

        // The engine's stream straight out of the nozzle, as thick as the plume is bright.
        void FireEngine(float deltaTime, float plumeBrightness, Vector3 motion, float scale)
        {
            if (nozzle == null || plumeBrightness <= 0f)
            {
                streamTally.Clear();
                return;
            }

            Vector3 back = -nozzle.right;
            Vector3 mouth = nozzle.position + back * (0.05f * scale);
            Vector3 carried = motion * look.StreamKeepsMotion;
            int count = streamTally.Take(look.StreamPerBrightness * plumeBrightness, deltaTime, MostStream);
            for (int s = 0; s < count; s++)
            {
                Vector3 direction = Cone(back, look.StreamSpread);
                Vector3 across = (nozzle.up * (Random.value * 2f - 1f) + nozzle.forward * (Random.value * 2f - 1f)) * (0.015f * scale);
                Emit(stream, mouth + across, carried + direction * (Between(look.StreamSpeed) * scale),
                    Between(look.StreamSeconds), Between(look.StreamSize) * scale, 0.63f, 0f);
            }
        }

        ParticleSystem NewSystem(string name, int most, float stretch, float brightness, AnimationCurve size, MaterialPropertyBlock block)
        {
            var go = new GameObject(name) { layer = root.layer };
            go.transform.SetParent(root.transform, false);
            go.SetActive(false); // configured before it first runs
            var system = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = most;
            main.startSpeed = 0f;
            main.gravityModifier = 0f;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;
            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = true;
            ParticleSystem.SizeOverLifetimeModule sizes = system.sizeOverLifetime;
            sizes.enabled = true;
            sizes.size = new ParticleSystem.MinMaxCurve(1f, size);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = look.Exhaust;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.renderMode = stretch > 0f ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            renderer.velocityScale = stretch;
            renderer.lengthScale = 1f;
            renderer.GetPropertyBlock(block);
            block.SetColor(BaseColorId, new Color(brightness, brightness, brightness, 1f));
            block.SetTexture(BaseMapId, dot);
            renderer.SetPropertyBlock(block);
            go.SetActive(true);
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return system;
        }

        void SetLayer(int layer)
        {
            root.layer = layer;
            streaks.gameObject.layer = layer;
            flashes.gameObject.layer = layer;
            stream.gameObject.layer = layer;
        }

        static void SetFade(ParticleSystem system, Gradient fade)
        {
            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.color = fade;
        }

        static AnimationCurve Fading(float from, float to)
        {
            return AnimationCurve.Linear(0f, from, 1f, to);
        }

        static void Emit(ParticleSystem system, Vector3 position, Vector3 velocity, float seconds, float size, float alpha, float rotation)
        {
            var particle = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startLifetime = seconds,
                startSize = size,
                rotation = rotation,
                startColor = new Color(1f, 1f, 1f, alpha),
            };
            system.Emit(particle, 1);
        }

        static float Between(Vector2 range)
        {
            return Mathf.Lerp(range.x, range.y, Random.value);
        }

        // A direction within <paramref name="degrees"/> of <paramref name="axis"/> (a unit vector), spread evenly
        // over the cone's disc.
        static Vector3 Cone(Vector3 axis, float degrees)
        {
            Vector3 side = Vector3.Cross(axis, Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            Vector3 up = Vector3.Cross(axis, side);
            float reach = Mathf.Tan(degrees * Mathf.Deg2Rad) * Mathf.Sqrt(Random.value);
            float turn = Random.value * 2f * Mathf.PI;
            return (axis + (side * Mathf.Cos(turn) + up * Mathf.Sin(turn)) * reach).normalized;
        }
    }
}
