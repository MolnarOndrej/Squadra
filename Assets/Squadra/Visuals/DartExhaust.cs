using Squadra.Visuals;
using UnityEngine;
using UnityEngine.Rendering;

namespace Squadra
{
    /// <summary>
    /// Sparks and slow, glowing motes round the main engine's flame (<see cref="EngineFlame"/>), as many
    /// and as far as the flame reaches, with a burst of sparks as the engine is opened up.
    /// The particles keep part of the Dart's motion, so they trail behind it and bend away as it turns.
    /// They leave white-hot and turn to the owner's color as they fade.
    ///
    /// They run on the steps the close-up model takes, on its clock: still while a drill pauses, slow while it
    /// slows. Each particle given in a step is shown as old as it is at the step's end, where it has flown since it
    /// was due (<see cref="ExhaustTally.AgeOf"/>), so a slow frame rate shows the same exhaust as a fast one.
    /// Both systems stay inactive until the first step so the scene measures the Dart alone.
    /// </summary>
    public sealed class DartExhaust
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");

        // How many particles each part can show at once: far more than its rates and lifetimes keep alive.
        const int MostSparks = 600;
        const int MostMotes = 300;

        readonly Transform owner;
        readonly DartLook look;
        readonly Transform nozzle;
        readonly GameObject root;
        readonly Texture2D dot;
        readonly ParticleSystem sparks;
        readonly ParticleSystem motes;
        readonly ExhaustTally sparkTally = new ExhaustTally();
        readonly ExhaustTally moteTally = new ExhaustTally();
        readonly Births sparkBirths;
        readonly Births moteBirths;
        Vector3 lastPosition;
        bool placed;
        Color paint;
        bool painted;

        /// <summary>
        /// The engine exhaust streams along the mount's -X and takes the owner's color.
        /// </summary>
        public DartExhaust(Transform owner, DartLook look, Transform nozzle, Color paint)
        {
            this.owner = owner;
            this.look = look;
            this.nozzle = nozzle;
            root = new GameObject("Exhaust") { layer = owner.gameObject.layer };
            root.SetActive(false);
            root.transform.SetParent(owner, false);
            dot = GlowDot.Make("Dart Exhaust Dot");
            var block = new MaterialPropertyBlock();
            sparks = NewSystem("Engine Sparks", MostSparks, look.SparkStretch, look.SparkBrightness, Fading(1f, 0.3f), block);
            motes = NewSystem("Engine Motes", MostMotes, 0f, look.MoteBrightness, Fading(1f, 0.2f), block);
            ParticleSystem.LimitVelocityOverLifetimeModule drag = motes.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.limit = 0.3f;
            drag.dampen = 0.06f;
            sparkBirths = new Births(sparks, MostSparks);
            moteBirths = new Births(motes, MostMotes);
            Paint(paint);
        }

        /// <summary>How the owner moved over the last step, in units a second.</summary>
        public Vector3 Motion { get; private set; }

        /// <summary>Tints what leaves from now on, and what is out already, in the owner's color.</summary>
        public void Paint(Color color)
        {
            if (painted && color == paint) return;
            paint = color;
            painted = true;

            // White as it leaves, then the owner's color warmed toward white, fading out.
            Color hot = Color.Lerp(color, Color.white, 0.25f);
            hot.a = 1f;

            // The engine's sparks come in once clear of the bell, their tails drawn back along their flight with
            // them, rather than at their birth inside it: seen from behind, the newest of them lie over one another on
            // the nozzle and pile up into one white disc that hides the bell and the flame's core.
            var sparkFade = new Gradient();
            sparkFade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(hot, 0.45f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(0f, 0.08f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
            SetFade(sparks, sparkFade);

            // The motes come in later still, as the flame thins out, and wink out.
            var moteFade = new Gradient();
            moteFade.SetKeys(
                new[] { new GradientColorKey(hot, 0f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(0f, 0.12f), new GradientAlphaKey(1f, 0.35f), new GradientAlphaKey(0.35f, 0.55f), new GradientAlphaKey(0.8f, 0.7f), new GradientAlphaKey(0f, 1f) });
            SetFade(motes, moteFade);
        }

        /// <summary>
        /// Advances the engine particles on the model's clock. Flame length is relative to the pushing
        /// state. Ignition is the increase in thrust on opening the engine, zero otherwise.
        /// </summary>
        public void Step(float deltaTime, float flame, float ignition)
        {
            if (root.layer != owner.gameObject.layer) SetLayer(owner.gameObject.layer);
            if (!root.activeSelf) root.SetActive(true);

            Vector3 position = owner.position;
            Vector3 motion = Vector3.zero;
            if (placed && deltaTime > 0f) motion = (position - lastPosition) / deltaTime;
            Motion = motion;
            if (deltaTime > 0f || !placed)
            {
                lastPosition = position;
                placed = true;
            }

            // What is out moves on first; what the step gives comes out after, as old as it is by the step's end.
            sparks.Simulate(deltaTime, false, false, false);
            motes.Simulate(deltaTime, false, false, false);
            if (deltaTime <= 0f) return;

            float scale = owner.lossyScale.x;
            sparkBirths.Begin();
            moteBirths.Begin();
            FireEngine(deltaTime, flame, ignition, motion, scale);
            sparkBirths.Finish();
            moteBirths.Finish();

            // Emitting wakes a system, and an awake one moves on by itself every frame: only the model's clock may.
            sparks.Pause(false);
            motes.Pause(false);
        }

        /// <summary>
        /// Takes away everything out and forgets where the owner was, as when it has been put somewhere new without
        /// flying there: the next step starts afresh wherever it is then, as the first did, instead of reading the
        /// jump as speed and flinging a spark along it.
        /// </summary>
        public void Clear()
        {
            sparks.Clear(false);
            motes.Clear(false);
            sparkTally.Clear();
            moteTally.Clear();
            placed = false;
        }

        /// <summary>Destroys the particles and what they were made with.</summary>
        public void Destroy()
        {
            Object.Destroy(root);
            Object.Destroy(dot);
        }

        // Sparks and motes round the flame, as many and lasting as long as it reaches; and as the engine is opened up, a
        // burst of sparks, wider than the rest.
        void FireEngine(float deltaTime, float flame, float ignition, Vector3 motion, float scale)
        {
            if (nozzle == null || flame <= 0f)
            {
                sparkTally.Clear();
                moteTally.Clear();
                return;
            }

            Vector3 back = -nozzle.right;
            Vector3 mouth = nozzle.position + back * (0.05f * scale);
            Vector3 carried = motion * look.SparksKeepMotion;
            float life = Mathf.Min(1f, 0.25f + 0.75f * flame);
            int due = sparkTally.Take(look.SparksPerSecond * flame * flame, deltaTime, MostSparks);
            int count = due + Mathf.RoundToInt(look.SparksAtIgnition * ignition);
            for (int i = 0; i < count; i++)
            {
                bool burst = i >= due;
                float age = burst ? 0f : (float)sparkTally.AgeOf(i);
                Leave(sparkBirths, mouth, back, look.SparkSpread * (burst ? 2.2f : 1f), 0.024f * scale, carried, motion,
                    Between(look.SparkSpeed) * scale, Between(look.SparkSeconds) * life, Between(look.SparkSize) * scale, age);
            }

            count = moteTally.Take(look.MotesPerSecond * flame * flame, deltaTime, MostMotes);
            for (int i = 0; i < count; i++)
                Leave(moteBirths, mouth, back, look.SparkSpread * 1.6f, 0.02f * scale, carried, motion,
                    Between(look.MoteSpeed) * scale, Between(look.MoteSeconds) * life, Between(look.MoteSize) * scale,
                    (float)moteTally.AgeOf(i));
        }

        // One spark or mote out of the engine's mouth, from anywhere on a disc of <paramref name="radius"/>.
        static void Leave(Births births, Vector3 mouth, Vector3 back, float spread, float radius, Vector3 carried,
            Vector3 motion, float speed, float seconds, float size, float age)
        {
            Vector3 direction = Cone(back, spread);
            Vector3 velocity = carried + direction * speed;
            Vector3 across = Vector3.ProjectOnPlane(Random.insideUnitSphere, back) * radius;
            births.Add(Particle(mouth + across + (velocity - motion) * age, velocity, seconds, size, 0.4f + 0.6f * Random.value, 0f), age);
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
            sparks.gameObject.layer = layer;
            motes.gameObject.layer = layer;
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
