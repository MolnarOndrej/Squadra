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

        enum Kind { Burst, Loss, Aggregate, Streak }

        struct Spark
        {
            public Kind Kind;
            public Vector2 Position;
            public Vector2 Velocity;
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
                float light = 1f - spark.Age / 0.12f;
                if (light > 0f)
                    lights[lightCount++] = new Vector3(spark.Position.x, spark.Position.y, light * light);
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
                float falloff = 1f - (dx * dx + dy * dy) * 3.2f;
                if (falloff <= 0f) continue;
                strongest = Mathf.Max(strongest, falloff * falloff * light.z);
            }
            return strongest * 0.43f;
        }

        public void Explode(Vector2 position, Vector2 incoming, bool visibleLoss, float dotRadius)
        {
            if (sparks.Count >= MaxSparks) return;
            float scale = visibleLoss ? 1f : 0.7f;
            sparks.Add(new Spark
            {
                Kind = visibleLoss ? Kind.Loss : Kind.Aggregate,
                Position = position,
                Velocity = incoming,
                Life = 0.22f,
                Size = dotRadius * (visibleLoss ? 2.45f : 1.1f),
            });

            // Preserve the number, order and lifetime of the old samples. Changes to zoom,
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
                    Position = position,
                    Velocity = ray * Random.Range(0.6f, 2.2f) * scale,
                    Life = Random.Range(0.28f, 0.55f),
                    Size = dotRadius * Random.Range(0.6f, 1.2f) * scale,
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
            float drag = Mathf.Exp(-3.2f * deltaTime);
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

                if (spark.Kind == Kind.Burst || spark.Kind == Kind.Streak)
                {
                    spark.Velocity *= drag;
                    spark.Position += spark.Velocity * deltaTime;
                }
                sparks[i] = spark;
            }
        }

        public void Draw(DotBatch batch, float dotRadius)
        {
            Bolts.Draw(batch, dotRadius);
            float density = 180f / Mathf.Max(180, sparks.Count);
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                Spark spark = sparks[i];
                float remaining = 1f - spark.Age / spark.Life;
                if (spark.Kind == Kind.Loss || spark.Kind == Kind.Aggregate)
                {
                    float flash = remaining * remaining;
                    float size = spark.Size * (1.3f - 0.5f * flash);
                    batch.Flare(spark.Position, spark.Velocity, size, size,
                        new Vector4(5.5f, 1.6f, 0.34f, flash));
                    if (spark.Kind == Kind.Loss)
                    {
                        batch.Flare(spark.Position, spark.Velocity, size * 0.66f, size * 0.6f,
                            new Vector4(6f, 6f, 5f, flash * flash));
                        batch.Flare(spark.Position, Vector2.Perpendicular(spark.Velocity), size * 2.2f, size * 0.15f,
                            new Vector4(3f, 1.5f, 0.62f, flash * flash));
                    }
                    continue;
                }

                if (spark.Kind == Kind.Streak)
                {
                    batch.Spark(spark.Position, spark.Velocity.normalized, spark.Size * remaining, spark.Size * 0.16f,
                        new Vector4(6f, 2.8f * remaining, 0.7f, remaining * remaining * density));
                    continue;
                }

                Vector4 color = spark.Color;
                color.w = remaining;
                batch.Add(spark.Position, spark.Size * 2f * (0.35f + 0.65f * remaining), color);
            }
        }
    }
}
