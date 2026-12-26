using System;

namespace Squadra.Simulation
{
    /// <summary>
    /// A fight under way at one map object between the force stationed there and a force that arrived.
    /// Each casualty step removes one Dart from each side. The counts here are the live ones; nothing is
    /// decided before a side has actually run out. State is read-only outside the simulation.
    /// </summary>
    public sealed class Battle
    {
        internal Battle(int nodeId, Faction stationed, int stationedDarts, Faction arriving, int arrivingDarts)
        {
            NodeId = nodeId;
            Stationed = stationed;
            StationedDarts = stationedDarts;
            Arriving = arriving;
            ArrivingDarts = arrivingDarts;
        }

        public int NodeId { get; }

        /// <summary>
        /// The side that held the object when the battle began: whoever's Darts were actually there, a
        /// capturing force or neutral guards included, rather than the formal owner.
        /// </summary>
        public Faction Stationed { get; }

        /// <summary>The side that arrived and started the battle.</summary>
        public Faction Arriving { get; }

        public int StationedDarts { get; private set; }
        public int ArrivingDarts { get; private set; }

        /// <summary>Darts each side has lost in this battle so far. Reinforcements never give them back.</summary>
        public int LossesPerSide { get; private set; }

        /// <summary>Seconds of fighting so far.</summary>
        public double Elapsed { get; private set; }

        /// <summary>True once a side has run out and the outcome has been applied to the object.</summary>
        public bool IsOver { get; private set; }

        /// <summary>
        /// Seconds until the battle ends if nobody reinforces it. A reinforcement replaces it with a
        /// fresh duration for the forces then present, so the battle as a whole can last longer.
        /// </summary>
        public double Remaining => IsOver ? 0 : Math.Max(0, scheduleDuration - scheduleClock);

        public bool Involves(Faction faction) => faction == Stationed || faction == Arriving;

        /// <summary>Darts this side still has in the battle. Zero for anyone not fighting in it.</summary>
        public int DartsOf(Faction faction)
        {
            if (faction == Arriving) return ArrivingDarts;
            return faction == Stationed ? StationedDarts : 0;
        }

        // The casualty schedule: schedulePairs pairs spread over scheduleDuration seconds as the timing has it,
        // the last one at the end. It is fixed until a reinforcement replaces it. Pairs are timed from the start
        // of the schedule rather than from the previous pair, so rounding does not add up.
        BattleTiming schedule;
        double scheduleClock;
        double scheduleDuration;
        int schedulePairs = 1;
        int pairsDone;

        // A reinforcement has joined at this instant and the schedule has not been replaced yet.
        bool reinforced;

        /// <summary>True once a side has run out. The match then applies the outcome to the object.</summary>
        internal bool IsDecided => ArrivingDarts == 0 || StationedDarts == 0;

        /// <summary>
        /// Seconds until the next pair falls, one Dart from each side, if nobody reinforces the battle before. Zero
        /// once it is over.
        /// </summary>
        public double TimeToNextPair => IsOver ? 0 : TimeToPair(1);

        /// <summary>
        /// Goes up whenever a side gets another number of Darts other than by losing them, as when a fleet joins. As long
        /// as it stays the same, what <see cref="TimeToLoss"/> and <see cref="SurvivorsOf"/> say holds.
        /// </summary>
        public int Reckonings { get; private set; } = 1;

        /// <summary>
        /// Seconds until a side has lost so many Darts more, if nobody reinforces the battle before. Infinity if it
        /// never does. Whoever draws the battle goes by this for each side on its own, not by pairs.
        /// </summary>
        public double TimeToLoss(Faction faction, int darts)
        {
            if (IsOver || !Involves(faction) || darts > schedulePairs - pairsDone) return double.PositiveInfinity;
            return Math.Max(0, TimeToPair(darts));
        }

        /// <summary>How many Darts a side has left once the battle is over, if nobody reinforces it.</summary>
        public int SurvivorsOf(Faction faction)
        {
            return Involves(faction) ? Survivors(DartsOf(faction), DartsOf(faction == Arriving ? Stationed : Arriving)) : 0;
        }

        /// <summary>How many of so many Darts a battle against so many others leaves.</summary>
        public static int Survivors(int darts, int enemies) => Math.Max(0, darts - enemies);

        double TimeToPair(int pairs)
        {
            return scheduleDuration * schedule.ShareOver((double)(pairsDone + pairs) / schedulePairs) - scheduleClock;
        }

        /// <summary>Spreads the pairs still to be lost over a fresh duration for the forces now present.</summary>
        internal void Schedule(BattleTiming timing)
        {
            schedule = timing;
            scheduleClock = 0;
            scheduleDuration = timing.Duration(ArrivingDarts, StationedDarts);
            schedulePairs = Math.Max(1, Math.Min(ArrivingDarts, StationedDarts));
            pairsDone = 0;
        }

        internal void Advance(double seconds)
        {
            scheduleClock += seconds;
            Elapsed += seconds;
        }

        /// <summary>
        /// Adds a fleet to the side it belongs to. The schedule is replaced by the next
        /// <see cref="TakeDueCasualties"/>, once every arrival of this instant has been counted.
        /// </summary>
        internal void Reinforce(Faction faction, int darts)
        {
            if (faction == Stationed) StationedDarts += darts;
            else ArrivingDarts += darts;

            reinforced = true;
            Reckonings++;
        }

        /// <summary>
        /// Removes the pairs that are due now and returns how many fell. After a reinforcement, a pair
        /// that was already due still falls, against the reinforced forces, and whatever fighting is
        /// left gets a fresh schedule.
        /// </summary>
        internal int TakeDueCasualties(BattleTiming timing)
        {
            int pairs = 0;

            if (reinforced)
            {
                reinforced = false;
                if (TimeToNextPair <= Match.Epsilon) pairs += LosePair();
                if (!IsDecided) Schedule(timing);
            }

            while (!IsDecided && TimeToNextPair <= Match.Epsilon)
                pairs += LosePair();

            return pairs;
        }

        /// <summary>
        /// Replaces the stationed side's count by hand, as a sandbox edit does. Nobody is lost or credited;
        /// the caller gives the battle a fresh schedule, or ends it when the side is gone.
        /// </summary>
        internal void SetStationedDarts(int darts)
        {
            StationedDarts = darts;
            Reckonings++;
        }

        internal void End()
        {
            IsOver = true;
        }

        // One Dart from each side, at the same moment.
        int LosePair()
        {
            ArrivingDarts--;
            StationedDarts--;
            LossesPerSide++;
            pairsDone++;
            return 1;
        }
    }
}
