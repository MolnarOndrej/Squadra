using System.Collections.Generic;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The short-lived dots of the fleet layer: the shots of a battle, the explosion of a destroyed
    /// dot and the sparks of a landing or a capture. They decide nothing and stand for no Darts; each
    /// one only ages and fades. Both kinds have a cap, so a huge battle cannot flood the frame.
    /// </summary>
    sealed class DartEffects
    {
        const int MaxSparks = 700;
        // A final explosion can add its debris after reaching the cap. Leave space
        // for landing and capture bursts too.
        const int SparkCapacity = MaxSparks + 64;
        public const int QuadCapacity = SparkCapacity + DartBolts.QuadCapacity;

        public readonly DartBolts Bolts = new DartBolts();

        struct Spark
        {
            public Vector2 Position;
            public Vector2 Velocity;
            public float Age;
            public float Life;
            public float Size;
            public Vector4 Color;
        }

        readonly List<Spark> sparks = new List<Spark>(SparkCapacity);
        /// <summary>Sparks alive right now: explosions, landings and captures.</summary>
        public int SparkCount => sparks.Count;

        /// <summary>A white-hot flash that shrinks on the spot, and debris in the fleet's color.</summary>
        public void Explode(Vector2 position, Color color, float scale, float dotRadius)
        {
            if (sparks.Count >= MaxSparks) return;

            sparks.Add(new Spark
            {
                Position = position,
                Life = 0.22f,
                Size = dotRadius * 1.7f * scale,
                Color = Palette.Hdr(Palette.Bright(color, 0.6f), 3.6f, 1f),
            });

            Vector4 debris = Palette.Hdr(Palette.Bright(color, 0.2f), 3.2f, 1f);
            int pieces = Mathf.RoundToInt(6f * scale);
            for (int i = 0; i < pieces; i++)
            {
                float angle = Random.value * Mathf.PI * 2f;
                sparks.Add(new Spark
                {
                    Position = position,
                    Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(0.6f, 2.2f) * scale,
                    Life = Random.Range(0.28f, 0.55f),
                    Size = dotRadius * Random.Range(0.6f, 1.2f),
                    Color = debris,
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

        /// <summary>Ages and draws every shot, then every spark. With no time passing nothing ages.</summary>
        /// <summary>Drops every shot and spark at once, as when the battlefield is laid down afresh.</summary>
        public void Clear()
        {
            Bolts.Clear();
            sparks.Clear();
        }

        public void Draw(DotBatch batch, float deltaTime, float dotRadius)
        {
            Bolts.Draw(batch, deltaTime, dotRadius);
            DrawSparks(batch, deltaTime);
        }

        void DrawSparks(DotBatch batch, float deltaTime)
        {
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

                spark.Velocity *= Mathf.Exp(-3.2f * deltaTime);
                spark.Position += spark.Velocity * deltaTime;
                sparks[i] = spark;

                float remaining = 1f - spark.Age / spark.Life;
                Vector4 color = spark.Color;
                color.w = remaining;
                batch.Add(spark.Position, spark.Size * 2f * (0.35f + 0.65f * remaining), color);
            }
        }
    }
}
