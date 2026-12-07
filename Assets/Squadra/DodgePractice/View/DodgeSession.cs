using Squadra.DodgePractice;
using Unity.Scripting.LifecycleManagement;

namespace Squadra
{
    /// <summary>
    /// Dodge practice's progress for this game session: the dodge experience and challenge credit every run adds
    /// to. Each entry into practice is a fresh run on the same progress. Nothing here is saved, so closing the game,
    /// or ending Play Mode in the Editor, starts it over.
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class DodgeSession
    {
        static DodgeProgress progress;

        public static DodgeProgress Progress => progress ??= new DodgeProgress();
    }
}
