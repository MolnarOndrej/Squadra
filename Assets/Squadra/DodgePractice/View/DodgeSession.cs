using System.Collections.Generic;
using Squadra.Audio;
using Squadra.DodgePractice;
using Squadra.Training;
using Unity.Scripting.LifecycleManagement;

namespace Squadra
{
    /// <summary>
    /// Dodge practice's progress for this game session: the dodge experience and challenge credit every run adds
    /// to. Each entry into practice is a fresh run on the same progress. Nothing here is saved, so closing the game,
    /// or ending Play Mode in the Editor, starts it over. The levels come from the first entry's tuning and stay for
    /// the session, so a change to the levels in the tuning shows from the next Play Mode. It also remembers how long the
    /// player still waits after failing practice, whichever scene is open meanwhile, and which orders to abort have been
    /// heard, so practicing again brings another one.
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class DodgeSession
    {
        static DodgeProgress progress;
        static Grounding grounding;
        static MusicPlaylist<int> orders;
        static int orderCount;

        /// <summary>The session's progress, made with <paramref name="xpPerLevel"/> on the first entry.</summary>
        public static DodgeProgress ProgressWith(IReadOnlyList<int> xpPerLevel)
        {
            return progress ??= new DodgeProgress(xpPerLevel);
        }

        /// <summary>Practice's own wait after the session's last failed run, on the <see cref="TrainingClock"/>.</summary>
        public static Grounding Grounding => grounding ??= new Grounding();

        /// <summary>
        /// Takes the next order from <paramref name="pool"/>, in a shuffled order in which each comes once before any
        /// comes again. False when the pool is empty.
        /// </summary>
        public static bool TryTakeOrder(SpokenLine[] pool, out SpokenLine order)
        {
            order = null;
            // By place in the pool: each run has the scene's own copy of it.
            if (orders == null || orderCount != pool.Length)
            {
                orderCount = pool.Length;
                int[] places = new int[orderCount];
                for (int i = 0; i < orderCount; i++) places[i] = i;
                orders = new MusicPlaylist<int>(places, new System.Random());
            }

            if (!orders.TryTakeNext(out int place)) return false;

            order = pool[place];
            return true;
        }
    }
}
