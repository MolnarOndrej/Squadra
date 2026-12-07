using System;

namespace Squadra.DodgePractice
{
    /// <summary>
    /// The drill's launches: any lane, an Orb with the tuning's Orb chance, otherwise a salvo with its salvo
    /// chance, leaving any gap its lane allows. Otherwise ahead sends a bar with the bar chance, and any lane a
    /// bolt.
    /// </summary>
    public sealed class RandomLaunches : IDodgeLaunches
    {
        readonly Random random;

        public RandomLaunches(int seed)
        {
            random = new Random(seed);
        }

        public DodgeLaunch Next(DodgeTuning tuning)
        {
            var lane = (DodgeLane)random.Next(DodgeControls.Lanes.Count);
            if (random.NextDouble() < tuning.OrbChance) return new DodgeLaunch(lane, IncomingKind.Orb);
            if (random.NextDouble() < tuning.SalvoChance)
            {
                var gaps = DodgeControls.GapsFor(lane);
                return new DodgeLaunch(lane, IncomingKind.Salvo, gaps[random.Next(gaps.Count)]);
            }

            if (lane == DodgeLane.Front && random.NextDouble() < tuning.BarChance)
                return new DodgeLaunch(lane, IncomingKind.Bar);
            return new DodgeLaunch(lane, IncomingKind.Bolt);
        }
    }
}
