using System;

namespace Squadra.HomeBase
{
    /// <summary>
    /// The timetable of a drone at a plate: it settles, tacks the plate on where it holds it, and then runs along the seam
    /// in a few tacks of uneven length, lifting the arc for longer than it burns: many drones weld at the base, and their
    /// arcs should catch the eye now and then, not fill it.
    /// </summary>
    public static class WeldRun
    {
        // The arc takes this long to come up and to go out, so it never flickers on and off within a frame.
        const float Rise = 0.05f;
        const float Fall = 0.14f;

        static readonly float[] Starts = { 0.6f, 1.8f, 3.1f, 4.2f, 5.6f };
        static readonly float[] Ends = { 1.1f, 2.4f, 3.5f, 4.9f, 6f };

        /// <summary>From arriving to leaving.</summary>
        public const float Seconds = 6.6f;

        /// <summary>When the first tack is done: from then on the plate holds without the drone.</summary>
        public const float Held = 1.1f;

        /// <summary>How brightly the arc burns, from 0 to 1.</summary>
        /// <param name="along">How far along the seam it is: 0 until the plate holds, 1 at the end of the last tack.</param>
        public static float Arc(float seconds, out float along)
        {
            // The torch moves on only while it burns.
            float burnt = 0f;
            float all = 0f;
            float arc = 0f;
            for (int i = 0; i < Starts.Length; i++)
            {
                if (i > 0)
                {
                    all += Ends[i] - Starts[i];
                    burnt += Math.Min(Math.Max(seconds - Starts[i], 0f), Ends[i] - Starts[i]);
                }

                if (seconds <= Starts[i] || seconds >= Ends[i] + Fall) continue;

                arc = Math.Min((seconds - Starts[i]) / Rise, 1f) * Math.Min(1f - (seconds - Ends[i]) / Fall, 1f);
            }

            along = burnt / all;
            return arc;
        }
    }
}
