using Squadra.Simulation;

namespace Squadra.Tests
{
    /// <summary>
    /// A battle timing for tests that count the seconds: from one second to five, with pairs that fall at even intervals.
    /// They hold whatever the game's own timing is.
    /// </summary>
    static class EvenBattles
    {
        public static BattleTiming Timing => new BattleTiming { ShortestDuration = 1, LongestDuration = 5, Taper = 1 };

        public static double Seconds(int first, int second) => Timing.Duration(first, second);
    }
}
