using System.Collections.Generic;
using Squadra.DodgePractice;

namespace Squadra.Tests
{
    /// <summary>Launches in a fixed order, starting over at the end: lanes, kinds and salvo gaps a test chooses.</summary>
    public sealed class ScriptedLaunches : IDodgeLaunches
    {
        readonly IReadOnlyList<DodgeLaunch> script;
        int next;

        public ScriptedLaunches(params DodgeLaunch[] script)
        {
            this.script = script;
        }

        public DodgeLaunch Next(DodgeTuning tuning)
        {
            DodgeLaunch launch = script[next];
            next = (next + 1) % script.Count;
            return launch;
        }

        public static DodgeLaunch Bolt(DodgeLane lane)
        {
            return new DodgeLaunch(lane, IncomingKind.Bolt);
        }

        public static DodgeLaunch Salvo(DodgeLane lane, DodgeSpot gap)
        {
            return new DodgeLaunch(lane, IncomingKind.Salvo, gap);
        }

        /// <summary>A bar, from ahead: the only lane that sends one.</summary>
        public static DodgeLaunch Bar()
        {
            return new DodgeLaunch(DodgeLane.Front, IncomingKind.Bar);
        }

        public static DodgeLaunch Orb(DodgeLane lane)
        {
            return new DodgeLaunch(lane, IncomingKind.Orb);
        }
    }
}
