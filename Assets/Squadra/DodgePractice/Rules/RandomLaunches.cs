using System;
using System.Collections.Generic;

namespace Squadra.DodgePractice
{
    /// <summary>
    /// The drill's launches: any lane it may come along; outside a rush, an Orb with the tuning's Orb chance; otherwise a salvo with
    /// its salvo chance, leaving any gap its lane allows, else ahead sends a bar with the bar chance and any lane a
    /// bolt. A rush sends threats only. From the crossfire's starting streak, outside a rush, a threat comes as a
    /// crossfire with the crossfire chance: a second threat along another of its lanes, drawn the same way until
    /// one shares an escape with the first; after a few draws without one, or with no other lane, the first comes
    /// alone.
    /// </summary>
    public sealed class RandomLaunches : IDodgeLaunches
    {
        // Second threats drawn for a crossfire before the first is sent alone. Every threat has some partner it
        // shares an escape with, so this many draws almost always find one.
        const int CrossfireDraws = 8;

        readonly Random random;

        public RandomLaunches(int seed)
        {
            random = new Random(seed);
        }

        public DodgeVolley Next(DodgeTuning tuning, int streak, bool rush, IReadOnlyList<DodgeLane> lanes)
        {
            if (lanes == null || lanes.Count == 0) throw new ArgumentException("A launch needs a lane to come along.", nameof(lanes));

            int index = random.Next(lanes.Count);
            DodgeLane lane = lanes[index];
            if (!rush && random.NextDouble() < tuning.OrbChance)
                return new DodgeVolley(new DodgeLaunch(lane, IncomingKind.Orb));

            DodgeLaunch first = Threat(lane, tuning);
            if (rush || streak < tuning.CrossfireFromStreak || !(random.NextDouble() < tuning.CrossfireChance))
                return new DodgeVolley(first);
            if (lanes.Count < 2) return new DodgeVolley(first);

            for (int i = 0; i < CrossfireDraws; i++)
            {
                int other = random.Next(lanes.Count - 1);
                if (other >= index) other++;
                DodgeLaunch second = Threat(lanes[other], tuning);
                if (DodgeVolley.HaveCommonEscape(first, second)) return new DodgeVolley(first, second);
            }

            return new DodgeVolley(first);
        }

        DodgeLaunch Threat(DodgeLane lane, DodgeTuning tuning)
        {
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
