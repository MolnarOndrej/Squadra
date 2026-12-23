using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace Squadra
{
    /// <summary>Keeps the Darts of one side from flying through each other. Runs synchronously, in fleet order.</summary>
    sealed class DartContacts
    {
        struct Ship
        {
            public Vector2 Position;
            public Vector2 Separation;
            public bool Low;
        }

        // Nearby slots usually occupy a small area. Skip a whole range when its
        // nearest possible point cannot improve the result, without reordering ties.
        const int Group = 16;

        struct Area
        {
            public Vector2 Min;
            public Vector2 Max;

            public void Include(Vector2 point)
            {
                Min = Vector2.Min(Min, point);
                Max = Vector2.Max(Max, point);
            }

            public float DistanceSquared(Vector2 point)
            {
                Vector2 closest = Vector2.Min(Max, Vector2.Max(Min, point));
                return (closest - point).sqrMagnitude;
            }
        }

        NativeArray<Ship> ships;
        NativeArray<Area> areas;

        public void Prepare()
        {
            if (ships.IsCreated) return;
            ships = new NativeArray<Ship>(DartDisplay.MostDotsAllowed, Allocator.Persistent);
            areas = new NativeArray<Area>((DartDisplay.MostDotsAllowed + Group - 1) / Group, Allocator.Persistent);
        }

        public void Dispose()
        {
            if (!ships.IsCreated) return;
            ships.Dispose();
            areas.Dispose();
        }

        public void Set(int i, Vector2 position, Vector2 separation, bool low)
        {
            ships[i] = new Ship { Position = position, Separation = separation, Low = low };
        }

        public void Read(int i, out Vector2 position, out Vector2 separation)
        {
            Ship ship = ships[i];
            position = ship.Position;
            separation = ship.Separation;
        }

        /// <param name="rate">How fast overlapping hulls give way, per second.</param>
        public void Separate(int count, float length, float rate, float deltaTime)
        {
            new Spacing
            {
                Ships = ships,
                Areas = areas,
                Count = count,
                Same = length * 0.90f,
                Cross = length * 0.51f,
                Share = 0.5f * (1f - Mathf.Exp(-rate * deltaTime))
            }.Run();
        }

        [BurstCompile(FloatMode = FloatMode.Strict)]
        struct Spacing : IJob
        {
            public NativeArray<Ship> Ships;
            public NativeArray<Area> Areas;
            public int Count;
            public float Same;
            public float Cross;
            public float Share;

            public void Execute()
            {
                for (int i = 0; i < Count; i++)
                {
                    Ship a = Ships[i];
                    for (int first = 0; first < i; first += Group)
                    {
                        Area area = Areas[first / Group];
                        if (area.DistanceSquared(a.Position) >= Same * Same) continue;
                        int end = Mathf.Min(i, first + Group);
                        for (int j = first; j < end; j++)
                        {
                            Ship b = Ships[j];
                            Vector2 apart = a.Position - b.Position;
                            float gap = a.Low == b.Low ? Same : Cross;
                            if (apart.sqrMagnitude >= gap * gap) continue;
                            float distance = apart.magnitude;
                            Vector2 axis = distance > 0.0001f ? apart / distance : Vector2.up;
                            Vector2 shift = axis * ((gap - distance) * Share);
                            a.Position += shift;
                            a.Separation += shift;
                            b.Position -= shift;
                            b.Separation -= shift;
                            Ships[j] = b;
                            // Earlier ships can move during this pass. Widen their bounds
                            // immediately so later ships never miss a newly close neighbour.
                            area.Include(b.Position);
                        }
                        Areas[first / Group] = area;
                    }
                    Ships[i] = a;
                    Area current = i % Group == 0 ? new Area { Min = a.Position, Max = a.Position } : Areas[i / Group];
                    current.Include(a.Position);
                    Areas[i / Group] = current;
                }
            }
        }
    }
}
