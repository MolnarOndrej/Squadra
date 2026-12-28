using System.Numerics;

namespace Squadra.HomeBase
{
    /// <summary>
    /// The room a builder drone's middle keeps to while it works at one place: a small triangle, from where it holds the
    /// plate to both ends of the seam it follows. A single point where it only hovers.
    /// </summary>
    public readonly struct WorkRoom
    {
        readonly Vector3 hold;
        readonly Vector3 first;
        readonly Vector3 last;

        public WorkRoom(Vector3 hold, Vector3 first, Vector3 last)
        {
            this.hold = hold;
            this.first = first;
            this.last = last;
        }

        public WorkRoom(Vector3 at)
            : this(at, at, at)
        {
        }

        /// <summary>Whether its corners are this far from a point. The triangle is so small that its sides are hardly nearer.</summary>
        public bool Keeps(float berth, Vector3 from)
        {
            float squared = berth * berth;
            return Vector3.DistanceSquared(hold, from) >= squared
                && Vector3.DistanceSquared(first, from) >= squared
                && Vector3.DistanceSquared(last, from) >= squared;
        }

        public bool Keeps(float berth, in WorkRoom from) =>
            Keeps(berth, from.hold) && Keeps(berth, from.first) && Keeps(berth, from.last);
    }
}
