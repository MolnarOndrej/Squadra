using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Squadra
{
    /// <summary>Short-lived battle effects and the separate round sparks of landings and captures.</summary>
    sealed class DartEffects
    {
        const int MaxSparks = 700;
        // Every loss burns, however many there are: a hull that is gone without a fire has vanished. So many can burn at
        // once in the largest battles a sandbox can have. Leave space for landing and capture bursts too.
        const int MostLosses = 400;
        const int SparkCapacity = MaxSparks + MostLosses + 64;
        public const int QuadCapacity = SparkCapacity * 3 + DartBolts.QuadCapacity;

        public readonly DartBolts Bolts = new DartBolts();

        /// <summary>
        /// For how long the hull of a Dart that is shot down still shows. It has to go while the fire is white-hot: against
        /// one that has cooled, everybody sees it vanish.
        /// </summary>
        public const float HullSeconds = 0.13f;

        // A loss: the shot strikes, the hull catches fire a moment later, the fire swallows it and leaves a glow.
        const float StrikeSeconds = 0.075f;
        const float Ignites = 0.04f;
        const float GlowSeconds = 0.75f;
        const float LossSeconds = Ignites + GlowSeconds;

        // The fire opens, stays white-hot until the hull is gone, and cools to orange. Its heart goes out first. By then
        // tongues of it have come apart, each on its way with what was torn off there, so that no two look alike.
        const float OpenSeconds = 0.08f;
        const float HotSeconds = 0.09f;
        const float CoolSeconds = 0.052f;
        const float HeartSeconds = 0.21f;
        const float TongueSeconds = 0.22f;
        const int Tongues = 3;

        // Where many fall at once, their fires would flow together to one cloud over the Darts that fight on. So each that
        // still burns close by takes from a new one, but only once its own hull is gone: that one it still has to hide.
        const float CrowdSeconds = 0.4f;
        const float CrowdReach = 0.45f;
        const float CrowdShare = 0.35f;
        const int MostOthers = 4;
        const float CalmSeconds = 0.07f;
        const float CalmSize = 0.7f;

        // Everything flies on as the ship did. From here on the blast keeps most of that speed, is pushed the way the
        // shot flew, in units a second, and slows down.
        const float FliesOn = 0.1f;
        const float KeptSpeed = 0.85f;
        const float Push = 0.55f;
        const float BlastDrag = 2.4f;

        // What is torn off spreads around the way of the blast at this share of its own speed, and lasts longer unless
        // there is a lot of it already.
        const float Spread = 0.55f;
        const float Longer = 1.6f;
        const float StreakDrag = 2f;
        const float BurstDrag = 3.2f;
        const float Dense = 260f;

        // The light a loss casts on the hulls close by.
        const float LightSeconds = 0.22f;
        const float LightFalloff = 6f;
        const float LightStrength = 0.12f;

        enum Kind { Burst, Loss, Aggregate, Streak }

        struct Spark
        {
            public Kind Kind;
            public Vector2 Position;  // of a loss, where it was hit
            public Vector2 Velocity;  // of a loss, the ship's
            public Vector2 Hit;       // the way the shot flew
            public float Age;
            public float Life;
            public float Size;
            public Vector4 Color;

            /// <summary>How much of the fire of a loss is left once its hull is gone, from 0 to 1. Less among others.</summary>
            public float Calm;

            /// <summary>What the first pieces of a loss drew, from 0 to 1 each: which way they fly and how large they are.</summary>
            public Vector4 Ways;
            public Vector4 Sizes;
        }

        // Only the freshest full losses cast light. Keep the work per hull bounded even in a rout.
        readonly Vector3[] lights = new Vector3[12];
        int lightCount;
        readonly List<Spark> sparks = new List<Spark>(SparkCapacity);
        /// <summary>Sparks alive right now: explosions, landings and captures.</summary>
        public int SparkCount => sparks.Count;

        public void Begin(float dt)
        {
            Bolts.Advance(dt);
            // Finish swap-removals before drawing. Rebuilding a paused frame must submit
            // the same lights and transparent quads in the same order as the live frame.
            if (dt > 0f) AdvanceSparks(dt);
            lightCount = 0;
            System.Span<Spark> all = CollectionsMarshal.AsSpan(sparks);
            for (int i = all.Length - 1; i >= 0 && lightCount < lights.Length; i--)
            {
                ref Spark spark = ref all[i];
                if (spark.Kind != Kind.Loss) continue;
                float light = 1f - spark.Age / LightSeconds;
                if (light <= 0f) continue;
                Vector2 center = Blasted(spark);
                lights[lightCount++] = new Vector3(center.x, center.y, light * light);
            }
        }

        public float Illumination(Vector2 point)
        {
            float strongest = 0f;
            for (int i = 0; i < lightCount; i++)
            {
                Vector3 light = lights[i];
                float dx = point.x - light.x;
                float dy = point.y - light.y;
                float falloff = 1f - (dx * dx + dy * dy) * LightFalloff;
                if (falloff <= 0f) continue;
                strongest = Mathf.Max(strongest, falloff * falloff * light.z);
            }
            return strongest * LightStrength;
        }

        /// <summary>The light of its own fire on a hull, some seconds after it was shot down.</summary>
        public static float HullLight(float burnt) => 0.3f * Mathf.Exp(-burnt / 0.05f);

        /// <summary>Destroys a Dart, or tears a little off its hull. Either goes on the way the ship flew.</summary>
        /// <param name="incoming">The way the shot flew.</param>
        /// <param name="paint">The owner's color, linear. Some of what is left of a ship shows whose it was.</param>
        public void Explode(Vector2 position, Vector2 velocity, Vector2 incoming, Color paint, bool visibleLoss, float dotRadius)
        {
            // Only what is torn off is left out.
            bool full = sparks.Count >= MaxSparks;
            if (full && !visibleLoss) return;
            float scale = visibleLoss ? 1f : 0.7f;
            int first = sparks.Count;
            var loss = new Spark
            {
                Kind = visibleLoss ? Kind.Loss : Kind.Aggregate,
                Position = position,
                Velocity = velocity,
                Hit = incoming,
                Life = visibleLoss ? LossSeconds : 0.22f,
                Size = dotRadius * (visibleLoss ? 1f : 1.1f),
                Calm = visibleLoss ? CalmAmongOthers(position) : 1f,
            };
            sparks.Add(loss);
            Vector2 blast = KeptSpeed * velocity + (visibleLoss ? Push * incoming : default);
            float longer = visibleLoss ? Mathf.Lerp(Longer, 1f, 2f * sparks.Count / MaxSparks) : 1f;
            float ignites = visibleLoss ? Ignites : 0f;
            var tint = new Vector4(3f * paint.r, 3f * paint.g, 3f * paint.b, 1f);

            // Preserve the number and order of the random samples. Changes to zoom,
            // illumination or spray density must never change subsequent casualty or audio draws.
            int pieces = Mathf.RoundToInt(6f * scale);
            for (int i = 0; i < pieces; i++)
            {
                float way = Random.value;
                float speed = Random.Range(0.6f, 2.2f);
                float life = Random.Range(0.28f, 0.55f);
                float size = Random.Range(0.6f, 1.2f);
                if (!full) sparks.Add(new Spark
                {
                    Kind = Kind.Streak,
                    Position = position + velocity * ignites,
                    Velocity = blast + Thrown(incoming, way, i) * (speed * scale * Spread),
                    Age = -ignites,
                    Life = life * longer,
                    Size = dotRadius * size * scale,
                    Color = visibleLoss && i % 3 == 0 ? tint : default,
                });
                if (i >= 4) continue;
                loss.Ways[i] = way;
                loss.Sizes[i] = (size - 0.6f) / 0.6f;
            }
            sparks[first] = loss;
        }

        float CalmAmongOthers(Vector2 position)
        {
            int others = 0;
            for (int i = sparks.Count - 1; i >= 0 && others < MostOthers; i--)
            {
                Spark spark = sparks[i];
                if (spark.Kind != Kind.Loss || spark.Age > CrowdSeconds) continue;
                if ((Blasted(spark) - position).sqrMagnitude < CrowdReach * CrowdReach) others++;
            }
            return 1f / (1f + CrowdShare * others);
        }

        // Which way a piece flies off: most of them on with the shot, every third one back toward where it came from.
        static Vector2 Thrown(Vector2 hit, float way, int piece)
        {
            float angle = (way - 0.5f) * 2.65f;
            Vector2 ray = hit * Mathf.Cos(angle) + Vector2.Perpendicular(hit) * Mathf.Sin(angle);
            return piece % 3 == 0 ? -ray : ray;
        }

        /// <summary>Throws a ring of short-lived sparks outward from a circle around <paramref name="center"/>.</summary>
        public void Burst(Vector2 center, float spawnRadius, Color color, int count, float speed, float life,
            float dotRadius)
        {
            Vector4 hdr = Palette.Hdr(color, 3f, 1f);
            for (int i = 0; i < count; i++)
            {
                float angle = Random.value * Mathf.PI * 2f;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 scatter = Random.insideUnitCircle * 0.5f;
                sparks.Add(new Spark
                {
                    Position = center + direction * spawnRadius,
                    Velocity = (direction + scatter) * (speed * Random.Range(0.45f, 1.15f)),
                    Age = 0f,
                    Life = life * Random.Range(0.6f, 1.2f),
                    Size = dotRadius * Random.Range(0.7f, 1.5f),
                    Color = hdr,
                });
            }
        }

        /// <summary>Drops every shot and spark at once, as when the battlefield is laid down afresh.</summary>
        public void Clear()
        {
            Bolts.Clear();
            sparks.Clear();
        }

        void AdvanceSparks(float deltaTime)
        {
            float drag = Mathf.Exp(-BurstDrag * deltaTime);
            float streakDrag = Mathf.Exp(-StreakDrag * deltaTime), flies = Slowed(deltaTime, StreakDrag);
            // There are hundreds of them in a large battle, and each is large. So they are changed in place.
            System.Span<Spark> all = CollectionsMarshal.AsSpan(sparks);
            int left = all.Length;
            for (int i = left - 1; i >= 0; i--)
            {
                ref Spark spark = ref all[i];
                spark.Age += deltaTime;
                if (spark.Age >= spark.Life)
                {
                    spark = all[--left];
                    continue;
                }

                if (spark.Kind == Kind.Burst)
                {
                    spark.Velocity *= drag;
                    spark.Position += spark.Velocity * deltaTime;
                }
                else if (spark.Kind == Kind.Streak && spark.Age > 0f)
                {
                    // It may have been torn off only in the course of this step.
                    bool whole = spark.Age >= deltaTime;
                    spark.Position += spark.Velocity * (whole ? flies : Slowed(spark.Age, StreakDrag));
                    spark.Velocity *= whole ? streakDrag : Mathf.Exp(-StreakDrag * spark.Age);
                }
            }
            sparks.RemoveRange(left, sparks.Count - left);
        }

        // For how long something would have flown at its first speed that has slowed down for some seconds since.
        static float Slowed(float seconds, float drag) => (1f - Mathf.Exp(-drag * seconds)) / drag;

        // Where the fire of a loss is by now.
        static Vector2 Blasted(in Spark loss)
        {
            float on = Mathf.Min(loss.Age, FliesOn);
            return loss.Position + loss.Velocity * on
                + (KeptSpeed * loss.Velocity + Push * loss.Hit) * Slowed(loss.Age - on, BlastDrag);
        }

        static void DrawLoss(DotBatch batch, in Spark loss)
        {
            Vector2 center = Blasted(loss);
            float radius = loss.Size;
            float strike = 1f - loss.Age / StrikeSeconds;
            if (strike > 0f)
            {
                // A splash drawn out along the shot, a little on the side it came from. Only its heart may be brighter
                // than the screen can show: anything larger would be cut off to a flat white disc.
                float flash = strike * strike;
                batch.Spark(center - loss.Hit * (0.6f * radius), loss.Hit, 2.2f * radius, 1.6f * radius,
                    new Vector4(0.16f, 0.08f, 0.035f, flash));
                batch.Flare(center - loss.Hit * (0.3f * radius), loss.Hit, 2f * radius, 0.8f * radius,
                    new Vector4(4f, 2.7f, 1.7f, flash));
            }

            float burning = loss.Age - Ignites;
            if (burning <= 0f) return;
            Vector2 way = loss.Velocity.sqrMagnitude > 1e-4f ? loss.Velocity.normalized : loss.Hit;
            float calm = Mathf.Lerp(1f, loss.Calm, Mathf.SmoothStep(0f, 1f, (loss.Age - HullSeconds) / CalmSeconds));
            float size = radius * Mathf.Lerp(CalmSize, 1f, calm);
            DrawFire(batch, loss, center - way * (0.35f * radius), way, burning, size, calm);

            float glow = burning / GlowSeconds;
            float left = 0.42f * calm * (1f - glow) * (1f - glow) * Mathf.SmoothStep(0f, 1f, 4f * glow - 0.2f);
            float wide = size * (1.7f + 1.4f * glow);
            batch.Spark(center - way * (0.55f * radius), way, wide * (1.35f + 0.4f * loss.Sizes.y), wide * 0.8f,
                new Vector4(0.9f, 0.22f, 0.05f, left));
        }

        static void DrawFire(DotBatch batch, in Spark loss, Vector2 center, Vector2 way, float burning, float radius, float calm)
        {
            float open = Mathf.SmoothStep(0f, 1f, burning / OpenSeconds);
            float shown = open * calm;
            float grown = 0.5f + 0.5f * open;
            float large = radius * (0.85f + 0.35f * loss.Sizes.w);
            float heat = Mathf.Exp(-Mathf.Max(0f, burning - HotSeconds) / CoolSeconds) * (0.7f + 0.6f * loss.Sizes.w);
            float heart = 1f - burning / HeartSeconds;
            if (heart > 0f)
            {
                float size = 1.7f * large * grown;
                batch.Flare(center, way, size * (1.35f + 0.35f * loss.Sizes.x), size * 0.95f,
                    new Vector4(3.2f, 0.95f + 1.35f * heat, 0.13f + 1.1f * heat, Mathf.Pow(heart, 1.6f) * shown));
            }

            for (int i = 0; i < Tongues; i++)
            {
                float size = loss.Sizes[i];
                float left = 1f - burning / (TongueSeconds * (1f + 0.65f * size));
                if (left <= 0f) continue;
                Vector2 ray = Thrown(loss.Hit, loss.Ways[i], i);
                float reach = radius * (0.5f + (4.3f + 2.7f * loss.Sizes[(i + 1) % Tongues]) * Slowed(burning, 6f));
                batch.Spark(center + ray * reach, (ray + 0.35f * way).normalized,
                    large * (1.5f + 0.6f * size) * (grown + 1.4f * burning), large * (0.95f + 0.4f * size) * (grown + 1.8f * burning),
                    new Vector4(1.9f, 0.4f + 0.7f * heat, 0.05f + 0.42f * heat, left * Mathf.Sqrt(left) * shown));
            }
        }

        public void Draw(DotBatch batch, float dotRadius)
        {
            Bolts.Draw(batch, dotRadius);
            float density = Dense / Mathf.Max(Dense, sparks.Count);
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                Spark spark = sparks[i];
                float remaining = 1f - spark.Age / spark.Life;
                if (spark.Kind == Kind.Loss)
                {
                    DrawLoss(batch, spark);
                    continue;
                }

                if (spark.Kind == Kind.Aggregate)
                {
                    float flash = remaining * remaining;
                    float size = spark.Size * (1.3f - 0.5f * flash);
                    batch.Flare(spark.Position + spark.Velocity * spark.Age, spark.Hit, size, size,
                        new Vector4(3f, 1.2f, 0.35f, flash));
                    continue;
                }

                if (spark.Kind == Kind.Streak)
                {
                    if (spark.Age < 0f) continue;
                    float speed = spark.Velocity.magnitude;
                    float length = Mathf.Max(0.45f * spark.Size, Mathf.Min(1.8f * dotRadius, 0.03f * speed));
                    Vector4 ember = spark.Color.w > 0f
                        ? spark.Color + new Vector4(1.5f, 1f, 0.8f) * remaining
                        : new Vector4(6f, 2.6f * remaining, 0.5f);
                    ember.w = remaining * Mathf.Sqrt(remaining) * density;
                    batch.Spark(spark.Position, spark.Velocity / Mathf.Max(speed, 1e-4f), length, spark.Size * 0.24f, ember);
                    continue;
                }

                Vector4 color = spark.Color;
                color.w = remaining;
                batch.Add(spark.Position, spark.Size * 2f * (0.35f + 0.65f * remaining), color);
            }
        }
    }
}
