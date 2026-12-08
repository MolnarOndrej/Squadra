using System.Collections.Generic;
using Squadra.DodgePractice;
using Unity.Scripting.LifecycleManagement;

namespace Squadra
{
    /// <summary>
    /// Dodge practice's progress for this game session: the dodge experience and challenge credit every run adds
    /// to. Each entry into practice is a fresh run on the same progress. Nothing here is saved, so closing the game,
    /// or ending Play Mode in the Editor, starts it over. The levels come from the first entry's tuning and stay for
    /// the session, so a change to the levels in the tuning shows from the next Play Mode.
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class DodgeSession
    {
        static DodgeProgress progress;

        /// <summary>The session's progress, made with <paramref name="xpPerLevel"/> on the first entry.</summary>
        public static DodgeProgress ProgressWith(IReadOnlyList<int> xpPerLevel)
        {
            return progress ??= new DodgeProgress(xpPerLevel);
        }
    }
}
