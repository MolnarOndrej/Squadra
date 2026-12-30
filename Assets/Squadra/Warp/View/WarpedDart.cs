using Squadra.Visuals;
using Squadra.Warp;
using UnityEngine;

namespace Squadra
{
    /// <summary>One Dart's model as it warps: whether it is there, how its engine burns, and where it pierced space.</summary>
    sealed class WarpedDart
    {
        // The model opens its engine wide at a sixteenth of its thrust, so that its flame follows the root of it.
        const float Wide = 16f;
        // A flame that has changed by less than this looks the same, and a model draws itself anew for every push.
        const float LeastChange = 0.01f;

        readonly GameObject model;
        readonly bool leaves;
        readonly IFlightControl engine;
        readonly IClockControl clock;
        readonly IPaintControl paint;
        float flame = -1f;
        WarpPlace now;
        WarpPlace jump;
        Color painted = Palette.Blue;
        bool jumped;
        bool runsClock;

        public WarpedDart(GameObject model, WarpWay way)
        {
            this.model = model;
            leaves = way == WarpWay.Leaving;
            engine = model.GetComponentInChildren<IFlightControl>(true);
            clock = model.GetComponentInChildren<IClockControl>(true);
            paint = model.GetComponentInChildren<IPaintControl>(true);
        }

        public Color Paint => painted;

        /// <summary>
        /// Whether there is nothing to show of it: its model is there no longer, destroyed with its scene or by its owner. One
        /// that had left before has its light finish without it.
        /// </summary>
        public bool Lost => model == null && !(jumped && leaves);

        public int Layer => model.layer;

        /// <summary>Where it is, or was last.</summary>
        public WarpPlace Now => now;

        /// <summary>Where it jumps or jumped. What it leaves behind stays there.</summary>
        public WarpPlace Jump => jump;

        /// <summary>
        /// Puts the model's effects on the warp's clock, unless its owner runs them already and goes on to.
        /// </summary>
        public void Begin()
        {
            runsClock = clock != null && !clock.ClockTaken;
            if (runsClock) clock.TakeClock();
            Look();
            jump = now;
        }

        /// <summary>Gives the model its clock back.</summary>
        public void End()
        {
            if (runsClock && model != null) clock.ReturnClock();
            runsClock = false;
        }

        void Look()
        {
            now = WarpPlace.Of(model.transform);
            if (paint != null) painted = paint.Paint;
        }

        public void Show(in WarpMoment moment, float passed)
        {
            bool here = model != null;
            if (here) Look();
            // Until the jump the place moves with the Dart. Played backward past it, it does again.
            if (moment.Since <= 0.0 || !jumped) jump = now;
            jumped = moment.Since > 0.0;
            if (!here) return;

            if (model.activeSelf != moment.Hull) model.SetActive(moment.Hull);
            if (!moment.Hull) return;

            if (engine != null && Changed(moment.Flame))
            {
                flame = moment.Flame;
                engine.ShowThrust(new DartThrust(0, 0, 0, flame * flame / Wide), flame);
            }

            if (runsClock) clock.Advance(passed);
        }

        // Going out, it goes out all the way.
        bool Changed(float wanted) => wanted == 0f ? flame != 0f : Mathf.Abs(wanted - flame) >= LeastChange;
    }
}
