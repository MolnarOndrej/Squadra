namespace Squadra.DodgePractice
{
    /// <summary>
    /// One training drone of a run: the lane it holds and fires along, or the flight it is on, into the drill,
    /// from one lane to another, or out of the drill. A flight runs from <see cref="Departs"/> to
    /// <see cref="Arrives"/>; it starts at the lane <see cref="From"/> when <see cref="FromLane"/>, else from outside
    /// the drill, and ends at the lane <see cref="Lane"/> when <see cref="HasLane"/>, else outside the drill. Each
    /// drone keeps its <see cref="Slot"/> for as long as it is in the drill, so it can be drawn by it.
    /// </summary>
    public sealed class DodgeDrone
    {
        internal DodgeDrone(int slot)
        {
            Slot = slot;
            Arrives = double.NegativeInfinity;
        }

        /// <summary>Its place among the run's drones, from 0, kept while it is in the drill.</summary>
        public int Slot { get; }

        /// <summary>True while it holds a lane or flies to one; false once it has been sent out of the drill.</summary>
        public bool HasLane { get; private set; }

        /// <summary>The lane it holds or flies to; the one it left, while it flies out of the drill.</summary>
        public DodgeLane Lane { get; private set; }

        /// <summary>True when its flight starts at a lane, <see cref="From"/>; false when it flew in from outside.</summary>
        public bool FromLane { get; private set; }

        /// <summary>The lane its flight starts at, when <see cref="FromLane"/>.</summary>
        public DodgeLane From { get; private set; }

        /// <summary>When its latest flight began.</summary>
        public double Departs { get; private set; }

        /// <summary>When its latest flight ends: at its lane, or out of the drill.</summary>
        public double Arrives { get; private set; }

        /// <summary>True when it is in the drill at <paramref name="time"/>: at a lane, or flying.</summary>
        public bool InDrillAt(double time)
        {
            return HasLane ? time >= Departs : time < Arrives;
        }

        /// <summary>True when it is at its lane at <paramref name="time"/>, its flight there over.</summary>
        public bool HoldsAt(double time)
        {
            return HasLane && time >= Arrives;
        }

        /// <summary>How far through its latest flight it is at <paramref name="time"/>, from 0 to 1.</summary>
        public double FlightAt(double time)
        {
            if (time >= Arrives) return 1d;
            if (time <= Departs || Arrives <= Departs) return 0d;
            return (time - Departs) / (Arrives - Departs);
        }

        // The order it joined the drill in: the last to join is the first to leave.
        internal int Joined { get; private set; }

        // Launches it has sent from its lane since it got there.
        internal int Sent { get; set; }

        // When the last threat or Orb it sent reaches the Dart: until then it stays at its lane.
        internal double BusyUntil { get; set; }

        // True once a hit has lowered the count and it is to leave as soon as it is free, sending nothing more.
        internal bool Dismissed { get; set; }

        // True from its joining until it has flown out of the drill.
        internal bool InUse { get; private set; }

        internal void Join(DodgeLane lane, int joined, double time, double seconds)
        {
            InUse = true;
            HasLane = true;
            Lane = lane;
            FromLane = false;
            Joined = joined;
            Sent = 0;
            BusyUntil = time;
            Dismissed = false;
            Departs = time;
            Arrives = time + seconds;
        }

        internal void Move(DodgeLane lane, double time, double seconds)
        {
            FromLane = true;
            From = Lane;
            Lane = lane;
            Sent = 0;
            Departs = time;
            Arrives = time + seconds;
        }

        internal void Leave(double time, double seconds)
        {
            HasLane = false;
            FromLane = true;
            From = Lane;
            Dismissed = false;
            Departs = time;
            Arrives = time + seconds;
        }

        // Frees its slot once its flight out of the drill is over.
        internal void Retire(double time)
        {
            if (InUse && !HasLane && time >= Arrives) InUse = false;
        }
    }
}
