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
    /// slows. Each particle given in a step is shown as old as it is at the step's end, where it has flown since it
    /// was due (<see cref="ExhaustTally.AgeOf"/>), so a slow frame rate shows the same exhaust as a fast one, short
    /// streaks included. Everything is made with the model, and stays switched off until its first step, so a scene that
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
        readonly Births streakBirths;
        readonly Births streamBirths;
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
            streakBirths = new Births(streaks, MostStreaks);
            streamBirths = new Births(stream, MostStream);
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

            // The engine's streaks come in once clear of the bell, their tails drawn back along their flight with
            // them, rather than at their birth inside it: seen from behind, the newest of them lie over one another
            // on the nozzle and, at full, pile up into one white disc that hides the bell's glow and the plume's
            // core. They stay white-hot longer instead.
            var streamFade = new Gradient();
            streamFade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 0.3f), new GradientColorKey(hot, 0.6f), new GradientColorKey(hot, 1f) },
                new[] { new GradientAlphaKey(0f, 0.1f), new GradientAlphaKey(1f, 0.35f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
            SetFade(stream, streamFade);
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

            // What is out moves on first; what the step gives comes out after, as old as it is by the step's end.
            streaks.Simulate(deltaTime, false, false, false);
            flashes.Simulate(deltaTime, false, false, false);
            stream.Simulate(deltaTime, false, false, false);
            if (deltaTime <= 0f) return;

            float scale = owner.lossyScale.x;
            Vector3 back = nozzle != null ? -nozzle.right : -owner.right;
            streakBirths.Begin();
            streamBirths.Begin();
            FireJets(deltaTime, jetFiring, motion, back, scale);
            FireEngine(deltaTime, plumeBrightness, motion, scale);
            streakBirths.Finish();
            streamBirths.Finish();

            // Emitting wakes a system, and an awake one moves on by itself every frame: only the model's clock may.
            streaks.Pause(false);
            flashes.Pause(false);
            stream.Pause(false);
        }

        /// <summary>
        /// Takes away everything out and forgets where the owner was, as when it has been put somewhere new without
        /// flying there: the next step starts afresh wherever it is then, as the first did, instead of reading the
        /// jump as speed and flinging a streak along it.
        /// </summary>
        public void Clear()
        {
            streaks.Clear(false);
            flashes.Clear(false);
            stream.Clear(false);
            streamTally.Clear();
            for (int i = 0; i < jetTallies.Length; i++)
            {
                jetTallies[i].Clear();
                lastFiring[i] = 0f;
            }

            placed = false;
        }

        /// <summary>Destroys the particles and what they were made with.</summary>
        public void Destroy()
        {
            Object.Destroy(root);
            Object.Destroy(dot);
        }

        // Streaks out along each firing jet, and a flash and a handful at once as one lights: as it shows lit at the
        // step's end, those are new then.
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
                if (lights) flashes.Emit(Particle(port + along * (0.012f * scale), carried, look.FlashSeconds, look.FlashSize * scale, 1f, Random.value * 360f), 1);

                if (firing <= look.JetStreaksFrom)
                {
                    jetTallies[i].Clear();
                    continue;
                }

                ExhaustTally tally = jetTallies[i];
                int due = tally.Take(look.JetStreaksPerSecond * firing, deltaTime, MostStreaks);
                int streakCount = due + (lights ? look.JetStreaksAtLighting : 0);
                float alpha = 0.63f + 0.37f * firing;
                for (int s = 0; s < streakCount; s++)
                {
                    float age = s < due ? (float)tally.AgeOf(s) : 0f;
                    Vector3 direction = Cone(along, look.JetSpread);
                    Vector3 velocity = carried + direction * (Between(look.JetStreakSpeed) * scale);
                    streakBirths.Add(Particle(port + direction * (0.01f * scale * Random.value) + (velocity - motion) * age,
                        velocity, Between(look.JetStreakSeconds), Between(look.JetStreakSize) * scale, alpha, 0f), age);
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
                float age = (float)streamTally.AgeOf(s);
                Vector3 direction = Cone(back, look.StreamSpread);
                Vector3 across = (nozzle.up * (Random.value * 2f - 1f) + nozzle.forward * (Random.value * 2f - 1f)) * (0.015f * scale);
                Vector3 velocity = carried + direction * (Between(look.StreamSpeed) * scale);
                streamBirths.Add(Particle(mouth + across + (velocity - motion) * age, velocity,
                    Between(look.StreamSeconds), Between(look.StreamSize) * scale, 0.63f, 0f), age);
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

        // A new particle at <paramref name="position"/>: where it is by the step's end, it having left from where the
        // model then stood and flown since.
        static ParticleSystem.EmitParams Particle(Vector3 position, Vector3 velocity, float seconds, float size, float alpha, float rotation)
        {
            return new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startLifetime = seconds,
                startSize = size,
                rotation = rotation,
                startColor = new Color(1f, 1f, 1f, alpha),
            };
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

        // The particles one system is given in a step, each set as old as it is once they are all out: a system
        // takes a new particle at no age, and adds it after those it has, so the step's births are its last ones.
        sealed class Births
        {
            readonly ParticleSystem system;
            readonly ParticleSystem.Particle[] particles;
            readonly float[] ages;
            int first;
            int count;

            public Births(ParticleSystem system, int most)
            {
                this.system = system;
                particles = new ParticleSystem.Particle[most];
                ages = new float[most];
            }

            public void Begin()
            {
                first = system.particleCount;
                count = 0;
            }

            // A particle due <paramref name="age"/> seconds before the step's end; one already gone by then is not
            // given.
            public void Add(ParticleSystem.EmitParams particle, float age)
            {
                if (count == ages.Length || age >= particle.startLifetime) return;
                system.Emit(particle, 1);
                ages[count++] = age;
            }

            public void Finish()
            {
                // A full system takes no more, so only the first ones given made it in.
                int added = Mathf.Min(system.particleCount - first, count);
                if (added <= 0) return;
                system.GetParticles(particles, added, first);
                for (int i = 0; i < added; i++)
                    particles[i].remainingLifetime = particles[i].startLifetime - ages[i];
                system.SetParticles(particles, added, first);
            }
        }
    }
}
