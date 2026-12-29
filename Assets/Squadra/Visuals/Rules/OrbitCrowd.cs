using System;
using System.Collections.Generic;
using System.Numerics;

namespace Squadra.Visuals
{
    /// <summary>
    /// How full the orbit of a world is, place by place: with those who circle there in no flight, and with the flights that
    /// are on their way to it. All of them go round about equally fast, so a place here is one that goes round with them: how
    /// far along the orbit it would have been at the time zero, as <see cref="FlightPlan.Place"/> has it.
    /// </summary>
    sealed class OrbitCrowd
    {
        /// <summary>The places it tells apart.</summary>
        public const int Around = 36;

        // So near to each other two are in one crowd, as they are seen. The two ends of the orbit bring the near and the far side
        // of it together.
        const float Near = 0.7f;

        // For which seconds from now on it counts how many are near a place.
        const int From = 2;
        const int To = 7;

        // Over how many units a flight stretches.
        const float Depth = 0.6f;

        readonly byte[] neighbours = new byte[Around * Around];
        readonly int[] counts = new int[Around];
        readonly float[] living = new float[Around];
        readonly float[] taken = new float[Around];
        readonly float[] crowds = new float[Around];
        float round, way, pace;

        /// <summary>Gets to know an orbit, in which nobody circles yet.</summary>
        public void Know(in FlightSpace space)
        {
            round = 2f * MathF.PI * space.Ring;
            way = space.Way;
            pace = space.Pace;
            Array.Clear(counts, 0, Around);
            for (int k = 0; k < Around; k++)
            {
                Vector2 place = Seen(space, k);
                for (int i = 0; i < Around; i++)
                    if (Vector2.DistanceSquared(Seen(space, i), place) < Near * Near) neighbours[k * Around + counts[k]++] = (byte)i;
            }
            // Without knowing better, they are spread evenly.
            Array.Fill(living, (float)space.Residents / Around);
        }

        /// <summary>Tells who circles there in no flight, by their angles.</summary>
        public void Reside(IReadOnlyList<float> angles, float clock)
        {
            Array.Clear(living, 0, Around);
            for (int i = 0; i < angles.Count; i++) Add(living, way * angles[i] * round / (2f * MathF.PI) - pace * clock, 1f);
        }

        /// <summary>Looks who is going to circle where, but for one flight.</summary>
        public void Look(in FlightSpace space, List<DartFlight> side, DartFlight self, float clock)
        {
            Array.Copy(living, taken, Around);
            foreach (DartFlight flight in side)
            {
                if (flight == self || flight.Count == 0 || flight.Task != FlightTask.Home && !flight.Circles) continue;
                float place = flight.Task == FlightTask.Home ? flight.Plan.Place(space, flight.Along, clock)
                    : way * space.Ring * flight.Plan.Route.AngleAt(flight.Along) - pace * clock;
                for (int i = 0; i < 3; i++) Add(taken, place - 0.5f * i * Depth, flight.Count / 3f);
            }
            for (int k = 0; k < Around; k++)
            {
                float near = 0f;
                for (int after = From; after <= To; after++) near += At(taken, k, clock + after);
                crowds[k] = near / (To - From + 1);
            }
        }

        /// <summary>How many of those who are in no flight are seen near a place at one moment.</summary>
        public float At(float place, float clock) => At(living, (int)MathF.Round(Slot(place)), clock);

        float At(float[] places, int slot, float clock)
        {
            // All of them have gone on by then, along the orbit.
            int gone = (int)MathF.Round(Slot(pace * clock)), here = Wrap(slot + gone);
            int at = way > 0f ? here : Wrap(-here);
            float near = 0f;
            for (int i = 0; i < counts[at]; i++)
            {
                int other = neighbours[at * Around + i];
                near += places[Wrap((way > 0f ? other : -other) - gone)];
            }
            return near;
        }

        /// <summary>How many others are seen near a place, in the time to come.</summary>
        public float At(float place)
        {
            float slot = Slot(place);
            int k = (int)MathF.Floor(slot);
            return crowds[Wrap(k)] + (slot - k) * (crowds[Wrap(k + 1)] - crowds[Wrap(k)]);
        }

        /// <summary>How many circle between two places, whom somebody passes who flies on from one to the other.</summary>
        public float Between(float from, float to)
        {
            float passed = 0f;
            for (float slot = MathF.Ceiling(Slot(from)); slot < Slot(to); slot++) passed += taken[Wrap((int)slot)];
            return passed;
        }

        void Add(float[] places, float place, float darts)
        {
            float slot = Slot(place);
            int k = (int)MathF.Floor(slot);
            places[Wrap(k)] += (1f - slot + k) * darts;
            places[Wrap(k + 1)] += (slot - k) * darts;
        }

        float Slot(float place) => place * Around / round;

        static int Wrap(int slot) => (slot % Around + Around) % Around;

        static Vector2 Seen(in FlightSpace space, int slot)
        {
            float angle = 2f * MathF.PI * slot / Around;
            return space.Orbit.Seen(space.Ring * new Vector2(MathF.Cos(angle), MathF.Sin(angle)), 1f);
        }
    }
}
