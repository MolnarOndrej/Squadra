using System.Collections.Generic;
using Squadra.Simulation;
using Squadra.Visuals;
using UnityEngine;
using Point = System.Numerics.Vector2;

namespace Squadra
{
    /// <summary>Shots in flight across all battles. Only opposing hulls in the original battle can intercept one.</summary>
    sealed class DartBolts
    {
        const int MaxShots = 160;
        const float SparkSeconds = 0.13f;
        const float FlashSeconds = 0.055f;

        // A bolt is as long as the way it flies in this time, but no shorter or longer than so many dot radii. The
        // shortest one is a little shorter than a hull. It leaves the muzzle bit by bit.
        const float TrailSeconds = 0.045f;
        const float ShortestTrail = 3.6f;
        const float LongestTrail = 6.5f;
        const float TrailWidth = 0.38f;

        // By how much a shot and the loss it is meant for may miss each other: a loss is drawn a frame late.
        const float MarkSlack = 0.09f;
        public const int QuadCapacity = MaxShots * 6;

        struct Shot
        {
            public Battle Battle;
            public bool FromStationed;
            public DartBolt Path;
            public float Age;
            public Vector2 Direction;
            public float Speed;
            public Vector2 Strike;
            public int Hit;

            /// <summary>Where it left the muzzle, and how fast whom it lights up moves: whoever fired it, then whoever it hit.</summary>
            public Vector2 Muzzle;
            public Vector2 Moves;

            /// <summary>The Dart that is to fall as this shot gets to it, or 0, and when it does.</summary>
            public int Mark;
            public float Arrives;

            /// <summary>That Dart, for as long as it is still the same one, and where its world is.</summary>
            public FlownDart Target;
            public Vector2 World;
        }

        struct Target
        {
            public Point Previous;
            public Point Center;
            public float Heading;
            public float Length;
            public float Roll;
            public int Id;
        }

        // A bolt usually crosses only a few rows. Reject whole runs of hulls before
        // calculating their orientation, including both ends of each sidestep.
        const int Group = 16;
        readonly Vector4[] bounds = new Vector4[(DartDisplay.MostDotsAllowed + Group - 1) / Group];
        readonly List<Shot> shots = new List<Shot>(MaxShots);
        readonly Target[] side = new Target[DartDisplay.MostDotsAllowed];
        readonly Vector3[] muzzles = new Vector3[2];
        readonly Vector3[] directions = new Vector3[2];
        Vector4 emission;
        float brightness;
        int contacts;

        public int ShotsInFlight => shots.Count - contacts;

        public void Configure(DartLook look)
        {
            for (int i = 0; i < 2; i++) look.TryGetMuzzle(i, out muzzles[i], out directions[i]);
            emission = look.ChargeGlowColor.linear;
            brightness = look.ChargeGlowBrightness;
        }

        public Vector4 Charge(DartGuns guns, float light)
        {
            // Positive RGB charges the left plate, negative the right. W is local blast light.
            Vector4 glow = emission * (brightness * guns.Charge * (guns.Barrel == 0 ? 1f : -1f));
            glow.w = light;
            return glow;
        }

        public void DrawCharge(DotBatch batch, Vector2 center, Quaternion pose, float size, DartGuns guns)
        {
            // The plate itself is subpixel at strategic zoom. Let a little light spill along the barrel.
            Vector2 point = center + (Vector2)(pose * muzzles[guns.Barrel]) * size;
            Vector2 axis = (Vector2)(pose * directions[guns.Barrel]);
            Vector4 tint = emission * 1.5f;
            tint.w = guns.Charge;
            batch.Flare(point - axis * (size * 0.07f), axis, size * 0.15f, size * 0.085f, tint);
        }

        /// <summary>Fires a shot that gets to a point after some seconds, and goes on from there as it fades.</summary>
        /// <param name="velocity">How fast whoever fires it moves. The flash at the muzzle goes along.</param>
        /// <param name="world">Where the world is that they fight at.</param>
        /// <param name="mark">The Dart that is to fall there and then, or null. Until then the shot hits nobody else.</param>
        public void Shoot(Battle battle, bool stationed, Vector2 center, Vector2 velocity, Quaternion pose, float size,
            int barrel, Vector2 world, Vector2 aim, float takes, FlownDart mark)
        {
            if (shots.Count >= MaxShots && (mark == null || !MakeRoom())) return;
            Vector2 start = center + (Vector2)(pose * muzzles[barrel]) * size;
            Vector2 way = aim - start;
            float speed = way.magnitude / takes;
            shots.Add(new Shot
            {
                Battle = battle,
                FromStationed = stationed,
                Path = new DartBolt(ToPoint(start), ToPoint(way / takes), takes),
                Direction = way.normalized,
                Speed = speed,
                Muzzle = start,
                Moves = velocity,
                Mark = mark?.Id ?? 0,
                Arrives = takes,
                Target = mark,
                World = world,
            });
        }

        // Nobody may fall without its shot, so one that is only for show makes way for it.
        bool MakeRoom()
        {
            for (int i = 0; i < shots.Count; i++)
            {
                if (shots[i].Mark != 0) continue;
                Remove(i);
                return true;
            }
            return false;
        }

        public void Clear()
        {
            shots.Clear();
            contacts = 0;
        }

        public void Advance(float dt)
        {
            if (dt <= 0f) return;
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                Shot shot = shots[i];
                shot.Age += dt;
                if (shot.Hit != 0 && shot.Age >= SparkSeconds)
                {
                    Remove(i);
                    continue;
                }
                if (shot.Mark != 0 && shot.Hit == 0 && shot.Age < shot.Arrives && shot.Target.Id == shot.Mark) Follow(ref shot, dt);
                shots[i] = shot;
            }
        }

        // Its target may turn off a little after the shot has left.
        static void Follow(ref Shot shot, float dt)
        {
            float before = shot.Age - dt, left = shot.Arrives - before;
            if (!shot.Target.WillBe(left, out Point there)) return;
            shot.Path = shot.Path.To(ToPoint(shot.World) + there, before, left);
            Vector2 way = ToVector(shot.Path.Velocity);
            shot.Speed = way.magnitude;
            shot.Direction = way.normalized;
        }

        // Reuse the same target buffer for each side. Store only this step, never a pooled Dart.
        public void Track(int index, int id, Vector2 previous, Vector2 current, float heading, float roll, float length)
        {
            float radius = length * 0.6f;
            ref Vector4 box = ref bounds[index / Group];
            if (index % Group == 0)
                box = new Vector4(float.PositiveInfinity, float.PositiveInfinity, float.NegativeInfinity, float.NegativeInfinity);
            box.x = Mathf.Min(box.x, Mathf.Min(previous.x, current.x) - radius);
            box.y = Mathf.Min(box.y, Mathf.Min(previous.y, current.y) - radius);
            box.z = Mathf.Max(box.z, Mathf.Max(previous.x, current.x) + radius);
            box.w = Mathf.Max(box.w, Mathf.Max(previous.y, current.y) + radius);
            side[index] = new Target
            {
                Id = id,
                Previous = ToPoint(previous),
                Center = ToPoint(current),
                Heading = heading,
                Roll = roll,
                Length = length,
            };
        }

        public void Trace(Battle battle, bool stationed, int count, float dt)
        {
            for (int i = 0; i < shots.Count; i++)
            {
                Shot shot = shots[i];
                if (shot.Hit != 0 || shot.Battle != battle || shot.FromStationed == stationed) continue;
                if (shot.Mark != 0 && shot.Age < shot.Arrives + MarkSlack) continue;
                float age = shot.Age - dt;
                float duration = Mathf.Min(dt, shot.Path.Lifetime - age);
                if (duration <= 0f) continue;
                Point start = shot.Path.At(age);
                Point end = shot.Path.At(age + duration);
                float first = float.PositiveInfinity;
                Point min = Point.Min(start, end);
                Point max = Point.Max(start, end);
                for (int k = 0; k < count; k++)
                {
                    if (k % Group == 0)
                    {
                        ref Vector4 box = ref bounds[k / Group];
                        if (min.X > box.z || min.Y > box.w || max.X < box.x || max.Y < box.y)
                        {
                            k += Group - 1;
                            continue;
                        }
                    }
                    ref Target hull = ref side[k];
                    Point center = duration == dt ? hull.Center : Point.Lerp(hull.Previous, hull.Center, duration / dt);
                    float at = DartBolt.Contact(start, end, hull.Previous, center, hull.Heading, hull.Length, hull.Roll);
                    if (at >= first) continue;
                    first = at;
                    shot.Hit = hull.Id;
                    shot.Moves = ToVector(hull.Center - hull.Previous) / dt;
                }
                if (shot.Hit == 0) continue;
                shot.Strike = ToVector(Point.Lerp(start, end, first));
                shot.Age = dt - first * duration;
                shots[i] = shot;
                contacts++;
            }
        }

        /// <summary>The hull of a side that was struck last, a moment ago, or 0.</summary>
        public int LastStruck(Battle battle, bool stationed)
        {
            int struck = 0;
            float least = 0.12f;
            foreach (Shot shot in shots)
            {
                if (shot.Hit == 0 || shot.Age > least || shot.Battle != battle || shot.FromStationed == stationed) continue;
                least = shot.Age;
                struck = shot.Hit;
            }
            return struck;
        }

        /// <summary>
        /// Whether a shot has just got to a Dart that falls, and which way it flew. The loss takes the place of its small
        /// impact.
        /// </summary>
        public bool TakeKill(int id, out Vector2 direction)
        {
            direction = default;
            bool shotDown = false;
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                Shot shot = shots[i];
                bool here = shot.Hit == id ? shot.Age <= 0.04f : shot.Hit == 0 && shot.Mark == id && shot.Arrives - shot.Age < MarkSlack;
                if (!here) continue;
                direction = shot.Direction;
                shotDown = true;
                Remove(i);
            }
            return shotDown;
        }

        void Remove(int index)
        {
            if (shots[index].Hit != 0) contacts--;
            shots[index] = shots[shots.Count - 1];
            shots.RemoveAt(shots.Count - 1);
        }

        public void Draw(DotBatch batch, float radius)
        {
            for (int i = shots.Count - 1; i >= 0; i--)
                if (shots[i].Hit == 0 && shots[i].Age >= shots[i].Path.Lifetime) Remove(i);

            for (int i = shots.Count - 1; i >= 0; i--)
            {
                Shot shot = shots[i];
                if (shot.Hit != 0)
                {
                    Impact(batch, shot, radius);
                    continue;
                }

                Vector4 light = emission * 4f;
                Vector2 direction = shot.Direction;
                if (shot.Age < FlashSeconds)
                {
                    light.w = 1f - shot.Age / FlashSeconds;
                    Vector2 tip = shot.Muzzle + shot.Moves * shot.Age;
                    batch.Flare(tip, direction, radius * 0.85f, radius * 0.6f, light);
                    batch.Flare(tip, Vector2.Perpendicular(direction), radius, radius * 0.16f,
                        new Vector4(3f, 1.8f, 3f, light.w));
                }
                if (shot.Age == 0f) continue;
                Vector2 head = ToVector(shot.Path.At(shot.Age));
                float trail = Mathf.Clamp(shot.Speed * TrailSeconds, radius * ShortestTrail, radius * LongestTrail);
                trail = Mathf.Min(trail, shot.Speed * shot.Age);
                light.w = shot.Path.Brightness(shot.Age);
                batch.Bolt(head - direction * trail, head, radius * TrailWidth, light);
            }
        }

        void Impact(DotBatch batch, Shot shot, float radius)
        {
            float t = Mathf.Clamp01(shot.Age / SparkSeconds);
            float fade = (1f - t) * (1f - t);
            Vector4 glow = emission * 3f;
            glow.w = fade;
            Vector2 strike = shot.Strike + shot.Moves * shot.Age;
            batch.Flare(strike, shot.Direction, radius * 0.75f, radius, glow);
            int pieces = contacts > 16 ? 2 : 5;
            for (int j = 0; j < pieces; j++)
            {
                float angle = (j * 3 % 5 - 2) * 0.59f + 0.16f * Mathf.Sin(shot.Hit + j);
                Vector2 ray = shot.Direction * Mathf.Cos(angle) + Vector2.Perpendicular(shot.Direction) * Mathf.Sin(angle);
                float reach = radius * (1.7f + 0.45f * j);
                batch.Spark(strike + ray * (reach * t), ray, radius * 0.65f, radius * 0.135f,
                    new Vector4(5f, 2.6f, 1.6f, fade));
            }
        }

        static Point ToPoint(Vector2 v) => new Point(v.x, v.y);
        static Vector2 ToVector(Point p) => new Vector2(p.X, p.Y);
    }
}
