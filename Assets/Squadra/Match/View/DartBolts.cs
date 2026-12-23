using System.Collections.Generic;
using UnityEngine;

namespace Squadra
{
    /// <summary>Shots in flight across all battles, held apart from landing and capture bursts.</summary>
    sealed class DartBolts
    {
        const int MaxShots = 160;
        public const int QuadCapacity = MaxShots * 3;

        struct Shot
        {
            public Vector2 From;
            public Vector2 To;
            public float Age;
            public float Life;
            public Vector4 Color;
        }

        readonly List<Shot> shots = new List<Shot>(MaxShots);

        /// <summary>Shots in flight across all battles.</summary>
        public int ShotsInFlight => shots.Count;

        /// <summary>A shot from one dot toward another, in the shooter's color. Dropped when too many are in flight.</summary>
        public void Shoot(Vector2 from, Vector2 to, Color shooterColor)
        {
            if (shots.Count >= MaxShots) return;

            shots.Add(new Shot
            {
                From = from,
                To = to,
                Life = Mathf.Max(0.07f, Vector2.Distance(from, to) / Random.Range(4.5f, 6.5f)),
                Color = Palette.Hdr(Palette.Bright(shooterColor, 0.55f), 4.2f, 1f),
            });
        }

        public void Clear() => shots.Clear();

        public void Draw(DotBatch batch, float deltaTime, float dotRadius)
        {
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                Shot shot = shots[i];
                shot.Age += deltaTime;
                if (shot.Age >= shot.Life)
                {
                    shots[i] = shots[shots.Count - 1];
                    shots.RemoveAt(shots.Count - 1);
                    continue;
                }

                shots[i] = shot;

                // A bright head with a short tail behind it.
                Vector2 path = shot.To - shot.From;
                Vector2 direction = path.sqrMagnitude > 1e-6f ? path.normalized : Vector2.right;
                Vector2 head = Vector2.Lerp(shot.From, shot.To, shot.Age / shot.Life);
                Vector4 color = shot.Color;
                batch.Add(head, dotRadius * 1.15f, color);
                color.w = 0.5f;
                batch.Add(head - direction * 0.06f, dotRadius * 0.95f, color);
                color.w = 0.22f;
                batch.Add(head - direction * 0.12f, dotRadius * 0.75f, color);
            }
        }

    }
}
