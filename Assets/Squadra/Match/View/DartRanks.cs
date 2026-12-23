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

        readonly Place[] starts = new Place[DartDisplay.MostDotsAllowed];
        readonly Place[] targets = new Place[DartDisplay.MostDotsAllowed];
        readonly int[] slots = new int[DartDisplay.MostDotsAllowed];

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
            int reach = Mathf.Min(count, 96);
            for (int pass = 0; pass < 4; pass++)
            {
                bool changed = false;
                for (int i = 0; i < count; i++)
                {
                    int end = Mathf.Min(count, i + reach);
                    float cost = starts[i].Cost(targets[slots[i]]);
                    for (int j = i + 1; j < end; j++)
                    {
                        float next = starts[i].Cost(targets[slots[j]]);
                        if (next + starts[j].Cost(targets[slots[i]]) >= cost + starts[j].Cost(targets[slots[j]]))
                            continue;
                        (slots[i], slots[j]) = (slots[j], slots[i]);
                        cost = next;
                        changed = true;
                    }
                }
                if (!changed) break;
            }
        }
    }
}
