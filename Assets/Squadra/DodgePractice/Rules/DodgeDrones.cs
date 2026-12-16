using System;
using System.Collections.Generic;

namespace Squadra.DodgePractice
{
    /// <summary>
    /// A run's training drones: how many fly, which lane each holds, and when they move, join and leave. The level
    /// and the streak decide how many; each takes the first free lane of the tour as it joins, sends its launches
    /// and then, once its last threat or Orb has reached the Dart, moves to the next free lane of the tour after its
    /// own, flying for the tuning's drone seconds; with no lane free it stays. When the count drops, the drone that
    /// joined last sends nothing more and leaves once it is free. Without drone levels there are no drones and
    /// every lane is open.
    ///
    /// Drones change only at the run's own moments, as a launch goes out or an outcome is decided, and their flights
    /// are timed from those, so they come out the same however time is stepped.
    /// </summary>
    internal sealed class DodgeDrones
    {
        // The order the drones take the lanes in: ahead first, which any move escapes, then one lane after another,
        // turn and turn about between those lifting or lowering escapes and those rolling escapes.
        static readonly DodgeLane[] Tour = { DodgeLane.Front, DodgeLane.Left, DodgeLane.Below, DodgeLane.Right };

        readonly DodgeTuning tuning;
        readonly DodgeDrone[] drones;
        readonly List<DodgeLane> ready = new List<DodgeLane>();
        int joined;

        /// <summary>The drones a run starts with at <paramref name="level"/>, at their lanes already.</summary>
        internal DodgeDrones(DodgeTuning tuning, int level)
        {
            this.tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));

            // Room for a full count and as many again still flying out of the drill.
            drones = new DodgeDrone[DodgeControls.Lanes.Count * 2];
            for (int i = 0; i < drones.Length; i++) drones[i] = new DodgeDrone(i);
            if (!tuning.HasDrones) return;

            int wanted = tuning.DronesAt(level, 0);
            for (int i = 0; i < wanted; i++) Join(0d, 0d);
        }

        internal IReadOnlyList<DodgeDrone> All => drones;

        /// <summary>
        /// The lanes a launch may come along at <paramref name="time"/>, in the lanes' order: those held by a drone
        /// ready to fire, or every lane without drones.
        /// </summary>
        internal IReadOnlyList<DodgeLane> ReadyLanes(double time)
        {
            if (!tuning.HasDrones) return DodgeControls.Lanes;

            ready.Clear();
            IReadOnlyList<DodgeLane> lanes = DodgeControls.Lanes;
            for (int i = 0; i < lanes.Count; i++)
            {
                DodgeLane lane = lanes[i];
                DodgeDrone drone = At(lane);
                if (drone != null && Ready(drone, time)) ready.Add(lane);
            }

            return ready;
        }

        /// <summary>
        /// The earliest a drone can be ready to fire, from <paramref name="time"/> on: when one flying to its lane
        /// gets there, or when one due to move will have done so.
        /// </summary>
        internal double ReadyAt(double time)
        {
            double earliest = double.PositiveInfinity;
            foreach (DodgeDrone drone in drones)
            {
                if (!drone.InUse || !drone.HasLane || drone.Dismissed) continue;

                double at;
                if (drone.Arrives > time) at = drone.Arrives;
                else if (Due(drone)) at = Math.Max(drone.BusyUntil, time) + tuning.DroneMoveSeconds;
                else at = time;
                earliest = Math.Min(earliest, at);
            }

            return earliest;
        }

        /// <summary>The drone at or flying to <paramref name="lane"/>; null when none, or without drones.</summary>
        internal DodgeDrone At(DodgeLane lane)
        {
            foreach (DodgeDrone drone in drones)
                if (drone.InUse && drone.HasLane && drone.Lane == lane)
                    return drone;
            return null;
        }

        /// <summary>Counts a launch along <paramref name="lane"/> that reaches the Dart at <paramref name="crossing"/>.</summary>
        internal DodgeDrone Send(DodgeLane lane, double crossing)
        {
            DodgeDrone drone = At(lane);
            if (drone == null) return null;

            drone.Sent++;
            drone.BusyUntil = Math.Max(drone.BusyUntil, crossing);
            return drone;
        }

        /// <summary>
        /// Brings the drones in line with an outcome decided at <paramref name="time"/>: <paramref name="wanted"/>
        /// of them, those to leave or move going once they are free.
        /// </summary>
        internal void Settle(double time, int wanted)
        {
            if (!tuning.HasDrones) return;

            foreach (DodgeDrone drone in drones) drone.Retire(time);

            int staying = 0;
            foreach (DodgeDrone drone in drones)
                if (drone.InUse && drone.HasLane && !drone.Dismissed)
                    staying++;

            // More are wanted: those about to leave stay after all, the last dismissed first, then new ones join.
            while (staying < wanted)
            {
                DodgeDrone recalled = Latest(true);
                if (recalled != null) recalled.Dismissed = false;
                else if (!Join(time, tuning.DroneMoveSeconds)) break;
                staying++;
            }

            // Fewer are wanted: the last to join go first.
            while (staying > wanted)
            {
                Latest(false).Dismissed = true;
                staying--;
            }

            // Those leaving go first, so the drones moving on find the lanes they free.
            foreach (DodgeDrone drone in drones)
                if (drone.InUse && drone.HasLane && drone.Dismissed && Free(drone, time))
                    drone.Leave(time, tuning.DroneMoveSeconds);

            foreach (DodgeDrone drone in drones)
            {
                if (!drone.InUse || !drone.HasLane || drone.Dismissed || !Free(drone, time)) continue;
                if (drone.Sent < tuning.DroneVolleys) continue;

                if (NextFree(drone.Lane, out DodgeLane lane)) drone.Move(lane, time, tuning.DroneMoveSeconds);
            }
        }

        // At its lane with nothing of its own still on the way.
        static bool Free(DodgeDrone drone, double time)
        {
            return drone.HoldsAt(time) && drone.BusyUntil <= time;
        }

        bool Ready(DodgeDrone drone, double time)
        {
            return drone.HoldsAt(time) && !drone.Dismissed && !Due(drone);
        }

        // It has sent its share and has a lane to move to, so it sends nothing more where it is.
        bool Due(DodgeDrone drone)
        {
            return drone.Sent >= tuning.DroneVolleys && NextFree(drone.Lane, out _);
        }

        // The first lane of the tour after `after` with no drone at it or flying to it.
        bool NextFree(DodgeLane after, out DodgeLane lane)
        {
            int start = Array.IndexOf(Tour, after);
            for (int i = 1; i < Tour.Length; i++)
            {
                lane = Tour[(start + i) % Tour.Length];
                if (At(lane) == null) return true;
            }

            lane = after;
            return false;
        }

        // A new drone flies in to the first free lane of the tour, if there is one and a slot for it.
        bool Join(double time, double seconds)
        {
            foreach (DodgeLane lane in Tour)
            {
                if (At(lane) != null) continue;

                foreach (DodgeDrone drone in drones)
                {
                    if (drone.InUse) continue;

                    drone.Join(lane, ++joined, time, seconds);
                    return true;
                }

                return false;
            }

            return false;
        }

        // The drone that joined last, among those dismissed or among those staying.
        DodgeDrone Latest(bool dismissed)
        {
            DodgeDrone latest = null;
            foreach (DodgeDrone drone in drones)
            {
                if (!drone.InUse || !drone.HasLane || drone.Dismissed != dismissed) continue;
                if (latest == null || drone.Joined > latest.Joined) latest = drone;
            }

            return latest;
        }
    }
}
