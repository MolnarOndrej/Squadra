using System.Collections.Generic;
using Squadra.HomeBase;
using Unity.Scripting.LifecycleManagement;

namespace Squadra
{
    /// <summary>
    /// How far every building site of the base has got in this game session, so the base has grown a little each time the
    /// player comes back to it. Nothing here is saved: closing the game, or ending Play Mode in the Editor, starts over.
    /// </summary>
    [AutoStaticsCleanup]
    static partial class SiteProgress
    {
        static Dictionary<string, SiteWork> sites;

        /// <summary>The work at a place whose model has this many points of work.</summary>
        public static SiteWork At(string place, int points)
        {
            sites ??= new Dictionary<string, SiteWork>();
            if (!sites.TryGetValue(place, out SiteWork work) || work.Points != points) sites[place] = work = new SiteWork(points);
            work.Resume();
            return work;
        }
    }
}
