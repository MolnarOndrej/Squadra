using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// Fighting far off, beyond the rocks, that grows with the Dodge level, so the war the drill trains for comes
    /// nearer as the player gets better: none at the first level, a quiet training ground; from the second, flights
    /// of Darts crossing the sky in formation now and then; from the fourth, skirmishes too, a flight of Darts and
    /// one of the enemy's passing each other and trading tracer fire, now and then one of them lost in a brief flash
    /// with a spray of debris; more of both with every level up to the eighth.
    ///
    /// It keeps to the upper corners of the view, either side of the lane from ahead and above the side lanes,
    /// clear of the display's card and the pause button, so none of it crosses a lane or a hint; it is small, far
    /// and cool, Darts white-blue and the enemy violet, so none of it can pass for a threat or an Orb, and a ship's
    /// loss is a white flash, small and short. It runs on the drill's time: still under the pause menu, slowed with
    /// a last call. Everything is made when the run starts; nothing it does allocates.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DodgeSkirmish : MonoBehaviour
    {
        const int MaxPending = 96;
        const byte FriendTracer = 0;
        const byte EnemyTracer = 1;
        const byte Loss = 2;

        [Tooltip("Lends its glow material and dot to the ships, the fire and the flashes.")]
        [SerializeField] DodgeEffects effects;

        [Header("Growth")]
        [Tooltip("The Dodge level from which flights of Darts pass.")]
        [SerializeField] int patrolFromLevel = 2;
        [Tooltip("The Dodge level from which flights meet the enemy's and fight.")]
        [SerializeField] int fightFromLevel = 4;
        [Tooltip("The Dodge level from which there is as much as there gets.")]
        [SerializeField] int fullFromLevel = 8;
        [Tooltip("Passing flights a minute: at the level they start, and from the fullest level.")]
        [SerializeField] Vector2 patrolsPerMinute = new Vector2(5f, 10f);
        [Tooltip("Skirmishes a minute: at the level they start, and from the fullest level.")]
        [SerializeField] Vector2 fightsPerMinute = new Vector2(4f, 16f);

        [Header("Where")]
        [Tooltip("How far ahead of the camera the fighting is, nearest and farthest: beyond the rocks and the jump's "
            + "veil, short of the planet.")]
        [SerializeField] Vector2 depth = new Vector2(33f, 42f);
        [Tooltip("The patch of the view on the right it keeps to, in shares of the view across and up.")]
        [SerializeField] Rect rightPatch = new Rect(0.57f, 0.6f, 0.36f, 0.3f);
        [Tooltip("The patch of the view on the left it keeps to, clear of the display's card.")]
        [SerializeField] Rect leftPatch = new Rect(0.23f, 0.6f, 0.21f, 0.3f);

        [Header("Ships")]
        [SerializeField] float shipSize = 0.2f;
        [Tooltip("How fast the ships fly, in units a second at their distance.")]
        [SerializeField] float shipSpeed = 5f;
        [Tooltip("How far apart the ships of a flight fly.")]
        [SerializeField] float spacing = 0.9f;
        [SerializeField, ColorUsage(false, true)] Color friendColor = new Color(1.4f, 2.4f, 4.5f);
        [SerializeField, ColorUsage(false, true)] Color enemyColor = new Color(2.6f, 1.1f, 4f);

        [Header("Fire")]
        [SerializeField] float tracerSize = 0.07f;
        [Tooltip("How fast tracers fly, in units a second at their distance.")]
        [SerializeField] float tracerSpeed = 28f;
        [Tooltip("Tracers each side fires through a skirmish.")]
        [SerializeField] int tracersPerSide = 7;
        [Tooltip("The chance that a skirmish costs a ship.")]
        [SerializeField, Range(0f, 1f)] float lossChance = 0.6f;
        [SerializeField] float flashSize = 1.4f;
        [SerializeField] float flashSeconds = 0.45f;
        [SerializeField, ColorUsage(false, true)] Color flashColor = new Color(5f, 5f, 5.5f);
        [SerializeField] int debrisCount = 10;
        [SerializeField, ColorUsage(false, true)] Color debrisColor = new Color(2.2f, 2f, 2.6f);

        Camera view;
        ParticleSystem friends;
        ParticleSystem enemies;
        ParticleSystem friendFire;
        ParticleSystem enemyFire;
        ParticleSystem flashes;
        ParticleSystem debris;
        readonly float[] pendingAt = new float[MaxPending];
        readonly Vector3[] pendingFrom = new Vector3[MaxPending];
        readonly Vector3[] pendingTo = new Vector3[MaxPending];
        readonly byte[] pendingKind = new byte[MaxPending];
        int pending;
        float clock;
        float patrolDue = -1f;
        float fightDue = -1f;

        /// <summary>Makes the ships, the fire and the flashes, placed in <paramref name="stage"/>'s view.</summary>
        public void Build(DodgeStage stage)
        {
            view = stage != null ? stage.View : null;
            if (effects == null || view == null)
            {
                Debug.LogError("Squadra: Dodge Practice's skirmish is missing its effects or view. "
                    + "Run Squadra > Build Dodge Practice Scene.", this);
                enabled = false;
                return;
            }

            friends = NewSystem("Friendly Flights", friendColor, 64, true, 0.25f, 1f);
            enemies = NewSystem("Enemy Flights", enemyColor, 64, true, 0.25f, 1f);
            friendFire = NewSystem("Friendly Fire", friendColor, 128, true, 0.035f, 1f);
            enemyFire = NewSystem("Enemy Fire", enemyColor, 128, true, 0.035f, 1f);
            flashes = NewSystem("Losses", flashColor, 16, false, 0f, 2.5f);
            debris = NewSystem("Debris", debrisColor, 160, true, 0.06f, 1f);
        }

        /// <summary>Clears every ship and shot, as the Dart leaves a sector.</summary>
        public void Clear()
        {
            if (friends == null) return;

            friends.Clear();
            enemies.Clear();
            friendFire.Clear();
            enemyFire.Clear();
            flashes.Clear();
            debris.Clear();
            pending = 0;
        }

        /// <summary>
        /// Moves the fighting on by <paramref name="deltaTime"/> seconds of the drill, running at
        /// <paramref name="rate"/> times real time, as much of it as the Dodge <paramref name="level"/> brings.
        /// </summary>
        public void Advance(float deltaTime, float rate, int level)
        {
            if (friends == null) return;

            SetRate(friends, rate);
            SetRate(enemies, rate);
            SetRate(friendFire, rate);
            SetRate(enemyFire, rate);
            SetRate(flashes, rate);
            SetRate(debris, rate);

            clock += deltaTime;
            for (int i = pending - 1; i >= 0; i--)
            {
                if (pendingAt[i] > clock) continue;

                Fire(pendingKind[i], pendingFrom[i], pendingTo[i]);
                pending--;
                pendingAt[i] = pendingAt[pending];
                pendingFrom[i] = pendingFrom[pending];
                pendingTo[i] = pendingTo[pending];
                pendingKind[i] = pendingKind[pending];
            }

            float patrols = PerSecond(level, patrolFromLevel, patrolsPerMinute);
            float fights = PerSecond(level, fightFromLevel, fightsPerMinute);
            if (Due(ref patrolDue, patrols, deltaTime)) Patrol(level >= fightFromLevel && Random.value < 0.3f);
            if (Due(ref fightDue, fights, deltaTime)) Skirmish();
        }

        // How many a second come at <paramref name="level"/>, from <paramref name="from"/> on, growing to the fullest.
        float PerSecond(int level, int from, Vector2 perMinute)
        {
            if (level < from) return 0f;

            float share = fullFromLevel > from ? Mathf.Clamp01((level - from) / (float)(fullFromLevel - from)) : 1f;
            return Mathf.Lerp(perMinute.x, perMinute.y, share) / 60f;
        }

        // True when the next is due; spaced at random about 1 / rate apart, the first after a share of that.
        static bool Due(ref float due, float rate, float deltaTime)
        {
            if (rate <= 0f)
            {
                due = -1f;
                return false;
            }

            if (due < 0f) due = Random.Range(0.3f, 1f) / rate;
            due -= deltaTime;
            if (due > 0f) return false;

            due = Random.Range(0.5f, 1.5f) / rate;
            return true;
        }

        // A flight crossing one patch on a slant, in a V.
        void Patrol(bool enemy)
        {
            Rect patch = Random.value < 0.5f ? leftPatch : rightPatch;
            float far = Random.Range(depth.x, depth.y);
            bool rightward = Random.value < 0.5f;
            Vector3 from = Point(patch, rightward ? 0f : 1f, Random.value, far);
            Vector3 to = Point(patch, rightward ? 1f : 0f, Random.value, far);
            Flight(enemy ? enemies : friends, from, to, Random.Range(3, 6), -1, out _, out _);
        }

        // A flight of Darts and one of the enemy's crossing one patch the opposite ways, trading fire as they pass.
        void Skirmish()
        {
            Rect patch = Random.value < 0.5f ? leftPatch : rightPatch;
            float far = Random.Range(depth.x, depth.y);
            float high = Random.Range(0.55f, 1f);
            float low = Random.Range(0f, 0.45f);
            bool friendsRight = Random.value < 0.5f;
            Vector3 friendFrom = Point(patch, friendsRight ? 0f : 1f, high, far);
            Vector3 friendTo = Point(patch, friendsRight ? 1f : 0f, low, far);
            Vector3 enemyFrom = Point(patch, friendsRight ? 1f : 0f, Random.Range(0f, 1f), far + Random.Range(-2f, 2f));
            Vector3 enemyTo = Point(patch, friendsRight ? 0f : 1f, Random.Range(0f, 1f), far + Random.Range(-2f, 2f));

            // One side may lose its lead ship partway, in a flash.
            bool loses = Random.value < lossChance;
            bool friendLost = Random.value < 0.4f;
            float seconds = Vector3.Distance(friendFrom, friendTo) / Mathf.Max(0.1f, shipSpeed);
            float lostAt = Random.Range(0.45f, 0.75f) * seconds;
            Flight(friends, friendFrom, friendTo, Random.Range(2, 4), loses && friendLost ? lostAt : -1f, out Vector3 friendAt, out Vector3 friendVelocity);
            Flight(enemies, enemyFrom, enemyTo, Random.Range(2, 4), loses && !friendLost ? lostAt : -1f, out Vector3 enemyAt, out Vector3 enemyVelocity);

            float speed = Mathf.Max(1f, tracerSpeed);
            for (int i = 0; i < tracersPerSide * 2; i++)
            {
                bool friendly = i % 2 == 0;
                float at = Random.Range(0.15f, 0.8f) * seconds;
                Vector3 shooter = friendly ? friendAt + friendVelocity * at : enemyAt + enemyVelocity * at;
                Vector3 aim = friendly ? enemyAt + enemyVelocity * at : friendAt + friendVelocity * at;
                // Fired a little wide, as fire at that range mostly is.
                aim += Random.insideUnitSphere * spacing;
                Vector3 way = aim - shooter;
                Schedule(at, shooter, shooter + way.normalized * Mathf.Min(way.magnitude, speed * 0.5f), friendly ? FriendTracer : EnemyTracer);
            }

            if (loses)
            {
                Vector3 where = friendLost ? friendAt + friendVelocity * lostAt : enemyAt + enemyVelocity * lostAt;
                Schedule(lostAt, where, Vector3.zero, Loss);
            }
        }

        // Sends <paramref name="count"/> ships from <paramref name="from"/> to <paramref name="to"/> in a V, the lead
        // ending early at <paramref name="lostAt"/> seconds when that is not negative; gives the lead's start and velocity.
        void Flight(ParticleSystem ships, Vector3 from, Vector3 to, int count, float lostAt, out Vector3 lead, out Vector3 velocity)
        {
            Vector3 way = to - from;
            float length = way.magnitude;
            Vector3 heading = length > 1e-4f ? way / length : Vector3.right;
            Vector3 side = Vector3.Cross(heading, view.transform.forward).normalized;
            float seconds = length / Mathf.Max(0.1f, shipSpeed);
            velocity = heading * shipSpeed;
            lead = from;

            var emit = new ParticleSystem.EmitParams { velocity = velocity, startColor = Color.white };
            for (int i = 0; i < count; i++)
            {
                int rank = (i + 1) / 2;
                float wing = i == 0 ? 0f : (i % 2 == 0 ? 1f : -1f);
                emit.position = from - heading * (rank * spacing) + side * (wing * rank * spacing * 0.7f);
                emit.startSize = shipSize * (i == 0 ? 1.15f : Random.Range(0.85f, 1f));
                emit.startLifetime = i == 0 && lostAt >= 0f ? lostAt : seconds + rank * spacing / Mathf.Max(0.1f, shipSpeed);
                ships.Emit(emit, 1);
            }
        }

        void Schedule(float after, Vector3 from, Vector3 to, byte kind)
        {
            if (pending >= MaxPending) return;

            pendingAt[pending] = clock + after;
            pendingFrom[pending] = from;
            pendingTo[pending] = to;
            pendingKind[pending] = kind;
            pending++;
        }

        void Fire(byte kind, Vector3 from, Vector3 to)
        {
            if (kind == Loss)
            {
                var flash = new ParticleSystem.EmitParams
                {
                    position = from,
                    startSize = flashSize,
                    startLifetime = flashSeconds,
                    startColor = Color.white,
                };
                flashes.Emit(flash, 1);

                var bit = new ParticleSystem.EmitParams { startColor = Color.white };
                for (int i = 0; i < debrisCount; i++)
                {
                    bit.position = from;
                    bit.velocity = Random.onUnitSphere * Random.Range(1f, 3.5f);
                    bit.startSize = shipSize * Random.Range(0.3f, 0.6f);
                    bit.startLifetime = Random.Range(0.4f, 1f);
                    debris.Emit(bit, 1);
                }

                return;
            }

            Vector3 way = to - from;
            float speed = Mathf.Max(1f, tracerSpeed);
            var tracer = new ParticleSystem.EmitParams
            {
                position = from,
                velocity = way.normalized * speed,
                startSize = tracerSize,
                startLifetime = way.magnitude / speed,
                startColor = Color.white,
            };
            (kind == FriendTracer ? friendFire : enemyFire).Emit(tracer, 1);
        }

        // A point at shares <paramref name="across"/> and <paramref name="up"/> of <paramref name="patch"/>,
        // <paramref name="far"/> ahead of the camera.
        Vector3 Point(Rect patch, float across, float up, float far)
        {
            return view.ViewportToWorldPoint(new Vector3(patch.x + patch.width * across, patch.y + patch.height * up, far));
        }

        static void SetRate(ParticleSystem system, float rate)
        {
            ParticleSystem.MainModule main = system.main;
            main.simulationSpeed = rate;
        }

        // A system that emits only when told, in world space, its particles fading in and out quickly, or for
        // <paramref name="growth"/> above 1, swelling as they fade, as a flash does.
        ParticleSystem NewSystem(string name, Color tint, int max, bool stretched, float streak, float growth)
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
                growth > 1f
                    ? new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.5f, 0.3f), new GradientAlphaKey(0f, 1f) }
                    : new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(1f, 0.9f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;

            if (growth > 1f)
            {
                ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.4f, 1f, growth));
            }

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = effects.Glow(tint);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.renderMode = stretched ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            renderer.velocityScale = streak;
            renderer.lengthScale = stretched ? 1.5f : 1f;
            go.SetActive(true);
            system.Play();
            return system;
        }
    }
}
