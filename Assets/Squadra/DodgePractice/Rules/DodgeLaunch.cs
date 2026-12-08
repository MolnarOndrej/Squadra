using System;

namespace Squadra.DodgePractice
{
    /// <summary>
    /// What the next launch sends: along which lane, what kind of thing, and for a salvo the one spot it leaves
    /// open.
    /// </summary>
    public readonly struct DodgeLaunch
    {
        /// <exception cref="ArgumentException">
        /// A bar off the lane ahead, or a salvo whose <paramref name="gap"/> its lane does not allow.
        /// </exception>
        public DodgeLaunch(DodgeLane lane, IncomingKind kind, DodgeSpot gap = DodgeSpot.Center)
        {
            if (kind == IncomingKind.Bar && lane != DodgeLane.Front)
                throw new ArgumentException("Only the lane ahead sends a bar.", nameof(kind));

            bool salvo = kind == IncomingKind.Salvo;
            if (salvo && !DodgeControls.AllowsGap(lane, gap))
                throw new ArgumentException("A salvo along " + lane + " cannot leave " + gap + " open.", nameof(gap));

            Lane = lane;
            Kind = kind;
            Gap = salvo ? gap : DodgeSpot.Center;
        }

        public DodgeLane Lane { get; }

        public IncomingKind Kind { get; }

        /// <summary>The one spot a salvo leaves open; <see cref="DodgeSpot.Center"/> for anything else.</summary>
        public DodgeSpot Gap { get; }
    }
}
