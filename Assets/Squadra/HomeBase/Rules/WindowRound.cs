using System;

namespace Squadra.HomeBase
{
    /// <summary>
    /// The round of the drone that keeps the bridge's windows clean: pane by pane to the last and back again, forever. It
    /// wipes each from the top down in strokes from side to side, ends on the side it goes on from, and never jolts.
    /// </summary>
    public sealed class WindowRound
    {
        // Odd, so that it ends on the other side than it began on.
        const int Strokes = 3;
        // How far to both sides of a pane's middle it wipes, in panes.
        const double Wide = 0.3;

        readonly int panes;
        readonly double wipe;
        readonly double move;

        public WindowRound(int panes, float wipeSeconds, float moveSeconds)
        {
            if (panes < 2) throw new ArgumentOutOfRangeException(nameof(panes));
            if (!(wipeSeconds > 0f)) throw new ArgumentOutOfRangeException(nameof(wipeSeconds));
            if (!(moveSeconds > 0f)) throw new ArgumentOutOfRangeException(nameof(moveSeconds));

            this.panes = panes;
            wipe = wipeSeconds;
            move = moveSeconds;
        }

        /// <summary>Until it is back at the first pane.</summary>
        public double Seconds => 2.0 * (panes - 1) * (wipe + move);

        /// <param name="along">Where it is, in panes from the middle of the first.</param>
        /// <param name="high">How high up the pane, from 0 at its foot to 1 at its top.</param>
        /// <returns>Whether it is wiping, not on its way to the next pane.</returns>
        public bool At(double seconds, out float along, out float high)
        {
            double at = seconds % Seconds;
            if (at < 0.0) at += Seconds;

            int step = Math.Min((int)(at / (wipe + move)), 2 * (panes - 1) - 1);
            int pane = Pane(step);
            // The way it goes on from this one, and the way it came.
            int next = Pane(step + 1) - pane;
            int came = step == 0 ? -1 : pane - Pane(step - 1);
            double gone = at - step * (wipe + move);
            if (gone < wipe)
            {
                Wiping(pane, came, next, gone / wipe, out along, out high);
                return true;
            }

            Wiping(pane, came, next, 1.0, out float fromAlong, out float fromHigh);
            int after = Pane(step + 2) - Pane(step + 1);
            Wiping(pane + next, next, after, 0.0, out float toAlong, out float toHigh);
            float share = GentleFlight.At((float)((gone - wipe) / move), out _);
            along = fromAlong + (toAlong - fromAlong) * share;
            high = fromHigh + (toHigh - fromHigh) * share;
            return false;
        }

        // Out to the last pane and back.
        int Pane(int step)
        {
            int last = panes - 1;
            int at = step % (2 * last);
            return at <= last ? at : 2 * last - at;
        }

        static void Wiping(int pane, int came, int next, double share, out float along, out float high)
        {
            // Where it turns round, at both ends, one stroke more brings it back to the side it goes on from.
            int strokes = came == next ? Strokes : Strokes + 1;
            along = (float)(pane - came * Wide * Math.Cos(Math.PI * strokes * share));
            high = (float)(1.0 - share * share * (3.0 - 2.0 * share));
        }
    }
}
