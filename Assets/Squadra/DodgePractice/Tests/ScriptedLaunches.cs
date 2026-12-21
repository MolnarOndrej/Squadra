using System.Collections.Generic;
using Squadra.DodgePractice;

namespace Squadra.Tests
{
    /// <summary>
    /// Launches in a fixed order, starting over at the end: lanes, kinds, salvo gaps and crossfires a test chooses,
    /// whatever the streak, the wave and the lanes the drones hold.
    /// </summary>
    public sealed class ScriptedLaunches : IDodgeLaunches
    {
        readonly IReadOnlyList<DodgeVolley> script;
        int next;

        public ScriptedLaunches(params DodgeLaunch[] script)
        {
            var volleys = new DodgeVolley[script.Length];
            for (int i = 0; i < script.Length; i++) volleys[i] = new DodgeVolley(script[i]);
            this.script = volleys;
        }

        public ScriptedLaunches(params DodgeVolley[] script)
        {
            this.script = script;
        }

        public DodgeVolley Next(DodgeTuning tuning, int streak, bool rush, IReadOnlyList<DodgeLane> lanes)
        {
            DodgeVolley launch = script[next];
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

        /// <summary>Two threats at once: a crossfire.</summary>
        public static DodgeVolley Crossfire(DodgeLaunch first, DodgeLaunch second)
        {
            return new DodgeVolley(first, second);
        }
    }
}
