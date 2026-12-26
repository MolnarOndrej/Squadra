using System;

namespace Squadra.HomeBase
{
    /// <summary>
    /// How somebody of the ground crew looks after the pair on watch while it stands: a while after it has touched down they
    /// go from the edge of the platform to the Darts, stay there, and are back at the edge well before it sets off again.
    /// </summary>
    public readonly struct ServiceCall
    {
        readonly double leaves;
        readonly double ride;
        readonly double back;

        /// <param name="stands">How long the pair stands, in seconds.</param>
        /// <param name="after">So long after it has touched down they leave the edge.</param>
        /// <param name="before">So long before it sets off they are back there.</param>
        /// <param name="ride">How long they take to the Darts, and back again.</param>
        public ServiceCall(double stands, double after, double before, double ride)
        {
            if (!(after >= 0.0) || !(before >= 0.0) || !(ride > 0.0)) throw new ArgumentOutOfRangeException(nameof(ride));
            if (!(after + 2.0 * ride + before <= stands)) throw new ArgumentException("The pair doesn't stand long enough.", nameof(stands));

            leaves = after;
            this.ride = ride;
            back = stands - before;
        }

        /// <summary>How far they are from the edge to the Darts, from 0 to 1. At rest at both ends.</summary>
        /// <param name="standing">Seconds since the pair has touched down; negative while it is out.</param>
        public float At(double standing)
        {
            double share = Math.Clamp(Math.Min(standing - leaves, back - standing) / ride, 0.0, 1.0);
            return (float)(share * share * (3.0 - 2.0 * share));
        }

        /// <summary>Whether they are done there: on their way back, or back already.</summary>
        public bool Done(double standing) => standing >= back - ride;
    }
}
