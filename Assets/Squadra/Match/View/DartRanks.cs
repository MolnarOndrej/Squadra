using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace Squadra
{
    /// <summary>Assigns nearby places around a world when a formation changes shape.</summary>
    sealed class DartRanks
    {
        struct Place
        {
            public float Angle;
            public float Radius;
            public bool Low;

            public float Cost(Place target)
            {
                float arc = Mathf.DeltaAngle(Angle, target.Angle) * Mathf.Deg2Rad * Radius;
                float across = Radius - target.Radius;
                return arc * arc + across * across + (Low == target.Low ? 0f : 0.04f);
            }
        }

        NativeArray<Place> starts;
        NativeArray<Place> targets;
        NativeArray<int> slots;
        NativeArray<float> costs;

        public void Prepare()
        {
            if (slots.IsCreated) return;
            starts = new NativeArray<Place>(DartDisplay.MostDotsAllowed, Allocator.Persistent);
            targets = new NativeArray<Place>(DartDisplay.MostDotsAllowed, Allocator.Persistent);
            slots = new NativeArray<int>(DartDisplay.MostDotsAllowed, Allocator.Persistent);
            costs = new NativeArray<float>(DartDisplay.MostDotsAllowed, Allocator.Persistent);
        }

        public void Dispose()
        {
            if (!slots.IsCreated) return;
            starts.Dispose();
            targets.Dispose();
            slots.Dispose();
            costs.Dispose();
        }

        public void Start(int i, float angle, float radius, bool low)
        {
            starts[i] = new Place { Angle = angle * Mathf.Rad2Deg, Radius = radius, Low = low };
            slots[i] = i;
        }

        public void Target(int i, float angle, float radius, bool low)
        {
            targets[i] = new Place { Angle = angle * Mathf.Rad2Deg, Radius = radius, Low = low };
        }

        public int Slot(int i) => slots[i];

        // Prefer short arcs to chords through the planet. Exchange crossing routes only on a
        // change of layout, never in response to a sidestep. Bound work for Sandbox overrides.
        public void Assign(int count)
        {
            new Exchanges { Starts = starts, Targets = targets, Slots = slots, Costs = costs, Count = count }.Run();
        }

        // Each swap changes just two costs. Keep their exact float values and the original
        // traversal order so a tie never changes which ship takes the next place.
        [BurstCompile(FloatMode = FloatMode.Strict)]
        struct Exchanges : IJob
        {
            [ReadOnly] public NativeArray<Place> Starts;
            [ReadOnly] public NativeArray<Place> Targets;
            public NativeArray<int> Slots;
            public NativeArray<float> Costs;
            public int Count;

            public void Execute()
            {
                for (int i = 0; i < Count; i++) Costs[i] = Starts[i].Cost(Targets[Slots[i]]);
                for (int pass = 0; pass < 4; pass++)
                {
                    bool changed = false;
                    for (int i = 0; i < Count; i++)
                    {
                        int end = Mathf.Min(Count, i + 96);
                        Place start = Starts[i];
                        int slot = Slots[i];
                        float cost = Costs[i];
                        for (int j = i + 1; j < end; j++)
                        {
                            float limit = cost + Costs[j];
                            int other = Slots[j];
                            float next = start.Cost(Targets[other]);
                            if (next >= limit) continue;
                            float back = Starts[j].Cost(Targets[slot]);
                            if (next + back >= limit) continue;
                            Slots[j] = slot;
                            Costs[j] = back;
                            slot = other;
                            cost = next;
                            changed = true;
                        }
                        Slots[i] = slot;
                        Costs[i] = cost;
                    }
                    if (!changed) break;
                }
            }
        }
    }
}
