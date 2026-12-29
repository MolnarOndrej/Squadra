using System.Collections.Generic;
using UnityEngine;

namespace Squadra
{
    /// <summary>Short-lived battle effects and the separate round sparks of landings and captures.</summary>
    sealed class DartEffects
    {
        const int MaxSparks = 700;
        // A final explosion can add its debris after reaching the cap. Leave space
        // for landing and capture bursts too.
        const int SparkCapacity = MaxSparks + 64;
        public const int QuadCapacity = SparkCapacity * 3 + DartBolts.QuadCapacity;

        public readonly DartBolts Bolts = new DartBolts();

        /// <summary>For how long the hull of a Dart that is shot down still shows. By then the fireball covers it.</summary>
        public const float HullSeconds = 0.15f;

        // A loss: the shot strikes, the hull catches fire a moment later, the fireball swallows it and leaves a glow.
        const float StrikeSeconds = 0.09f;
        const float Ignites = 0.05f;
        const float FireSeconds = 0.32f;
        const float GlowSeconds = 0.75f;
        const float LossSeconds = Ignites + GlowSeconds;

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
        const float LightStrength = 0.3f;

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
            for (int i = sparks.Count - 1; i >= 0 && lightCount < lights.Length; i--)
            {
                Spark spark = sparks[i];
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
        public static float HullLight(float burnt) => Mathf.Min(0.8f, 0.3f + 5f * burnt);

        /// <summary>Destroys a Dart, or tears a little off its hull. Either goes on the way the ship flew.</summary>
        /// <param name="incoming">The way the shot flew.</param>
        /// <param name="paint">The owner's color, linear. Some of what is left of a ship shows whose it was.</param>
        public void Explode(Vector2 position, Vector2 velocity, Vector2 incoming, Color paint, bool visibleLoss, float dotRadius)
        {
            if (sparks.Count >= MaxSparks) return;
            float scale = visibleLoss ? 1f : 0.7f;
            sparks.Add(new Spark
            {
                Kind = visibleLoss ? Kind.Loss : Kind.Aggregate,
                Position = position,
                Velocity = velocity,
                Hit = incoming,
                Life = visibleLoss ? LossSeconds : 0.22f,
                Size = dotRadius * (visibleLoss ? 1f : 1.1f),
            });
            Vector2 blast = KeptSpeed * velocity + (visibleLoss ? Push * incoming : default);
            float longer = visibleLoss ? Mathf.Lerp(Longer, 1f, 2f * sparks.Count / MaxSparks) : 1f;
            float ignites = visibleLoss ? Ignites : 0f;
            var tint = new Vector4(3f * paint.r, 3f * paint.g, 3f * paint.b, 1f);

            // Preserve the number and order of the random samples. Changes to zoom,
            // illumination or spray density must never change subsequent casualty or audio draws.
            int pieces = Mathf.RoundToInt(6f * scale);
            for (int i = 0; i < pieces; i++)
            {
                float angle = (Random.value - 0.5f) * 2.65f;
                Vector2 ray = incoming * Mathf.Cos(angle) + Vector2.Perpendicular(incoming) * Mathf.Sin(angle);
                if (i % 3 == 0) ray = -ray;
                sparks.Add(new Spark
                {
                    Kind = Kind.Streak,
                    Position = position + velocity * ignites,
                    Velocity = blast + ray * (Random.Range(0.6f, 2.2f) * scale * Spread),
                    Age = -ignites,
                    Life = Random.Range(0.28f, 0.55f) * longer,
                    Size = dotRadius * Random.Range(0.6f, 1.2f) * scale,
                    Color = visibleLoss && i % 3 == 0 ? tint : default,
                });
            }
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
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                Spark spark = sparks[i];
                spark.Age += deltaTime;
                if (spark.Age >= spark.Life)
                {
                    sparks[i] = sparks[sparks.Count - 1];
                    sparks.RemoveAt(sparks.Count - 1);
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
                    float step = Mathf.Min(deltaTime, spark.Age);
                    spark.Position += spark.Velocity * Slowed(step, StreakDrag);
                    spark.Velocity *= Mathf.Exp(-StreakDrag * step);
                }
                sparks[i] = spark;
            }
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
            float strike = 1f - loss.Age / StrikeSeconds;
            if (strike > 0f)
                batch.Flare(center, loss.Hit, loss.Size * 1.36f, loss.Size * 1.36f, new Vector4(6f, 5.5f, 4.5f, strike * strike));

            float burning = loss.Age - Ignites;
            if (burning <= 0f) return;
            Vector2 way = loss.Velocity.sqrMagnitude > 1e-4f ? loss.Velocity.normalized : loss.Hit;
            float fire = burning / FireSeconds;
            if (fire < 1f)
            {
                // It opens at once and cools from white to a deep orange, drawn out along the way it flies.
                float hot = 3f * Mathf.Exp(-6f * fire);
                float size = loss.Size * 2.1f * (0.55f + 0.45f * Mathf.SmoothStep(0f, 1f, fire / 0.18f) + 0.35f * fire);
                float shown = Mathf.Pow(1f - fire, 1.7f) * Mathf.SmoothStep(0f, 1f, fire / 0.12f);
                batch.Flare(center, way, size * 1.35f, size * 0.9f, new Vector4(5f, 1.5f + hot, 0.3f + hot, shown));
            }

            float glow = burning / GlowSeconds;
            float left = 0.45f * (1f - glow) * (1f - glow) * Mathf.SmoothStep(0f, 1f, glow / 0.15f);
            float wide = loss.Size * (1.8f + 1.3f * glow);
            batch.Spark(center - way * (0.55f * loss.Size), way, wide * 1.5f, wide * 0.8f, new Vector4(0.9f, 0.22f, 0.05f, left));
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
                        new Vector4(5.5f, 1.6f, 0.34f, flash));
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
