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
        readonly IFlightControl engine;
        readonly IClockControl clock;
        readonly IPaintControl paint;
        float flame = -1f;
        WarpPlace jump;
        bool jumped;

        public WarpedDart(GameObject model)
        {
            this.model = model;
            engine = model.GetComponentInChildren<IFlightControl>(true);
            clock = model.GetComponentInChildren<IClockControl>(true);
            paint = model.GetComponentInChildren<IPaintControl>(true);
        }

        public Color Paint => paint != null ? paint.Paint : Palette.Blue;

        /// <summary>Whether the model is there no longer, destroyed with its scene or by its owner.</summary>
        public bool Lost => model == null;

        /// <summary>Where it is now.</summary>
        public WarpPlace Now => WarpPlace.Of(model.transform);

        /// <summary>Where it jumps or jumped. What it leaves behind stays there.</summary>
        public WarpPlace Jump => jump;

        /// <summary>Forgets an earlier jump and puts the model's effects on the warp's clock.</summary>
        public void Begin()
        {
            clock?.TakeClock();
            jumped = false;
            flame = -1f;
            jump = Now;
        }

        public void Show(in WarpMoment moment, float passed)
        {
            // Until the jump the place moves with the Dart. Played backward past it, it does again.
            if (moment.Since <= 0.0 || !jumped) jump = Now;
            jumped = moment.Since > 0.0;

            if (model.activeSelf != moment.Hull) model.SetActive(moment.Hull);
            if (!moment.Hull) return;

            if (engine != null && Changed(moment.Flame))
            {
                flame = moment.Flame;
                engine.ShowThrust(new DartThrust(0, 0, 0, flame * flame / Wide), flame);
            }

            clock?.Advance(passed);
        }

        // Going out, it goes out all the way.
        bool Changed(float wanted) => wanted == 0f ? flame != 0f : Mathf.Abs(wanted - flame) >= LeastChange;
    }
}
