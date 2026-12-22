using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Squadra.DodgePractice;

namespace Squadra.Tests
{
    /// <summary>
    /// The training drones: launches only along the lanes they hold, the first drone ahead, each moving on after its
    /// launches along the tour and sending nothing while it flies, drones joining with the level and the streak and
    /// the streak's leaving after a hit, no crossfire from one drone, and the same drones however time is stepped.
    /// </summary>
    public class DodgeDroneTests
    {
        // One drone that stays at level 1, with no Orbs, so every launch is a threat to dodge.
        static DodgeTuning OneDrone() => new DodgeTuning
        {
            DroneLevels = new[] { 1 },
            OrbChance = 0d,
            XpPerLevel = new[] { 100000 },
        };

        // Pressed this long before a threat's last call opens: a safe dodge that adds one to the streak.
        static double Safely(Incoming incoming) => incoming.LastCallOpens - 0.1d;

        static DodgeDriver Driver(DodgeTuning tuning, int seed)
        {
            return new DodgeDriver(tuning, new DodgeProgress(tuning.XpPerLevel), new RandomLaunches(seed));
        }

        static int InDrill(DodgeRun run)
        {
            return run.Drones.Count(drone => drone.InDrillAt(run.Time));
        }

        [Test]
        public void The_drones_come_with_the_level_and_the_streak_at_most_one_a_lane()
        {
            var tuning = new DodgeTuning { DroneLevels = new[] { 1, 3, 5, 7 }, DroneStreaks = new[] { 10, 25 } };

            Assert.AreEqual(0, new DodgeTuning().DronesAt(9, 50), "none without drone levels");
            Assert.AreEqual(1, tuning.DronesAt(1, 0));
            Assert.AreEqual(1, tuning.DronesAt(2, 9));
            Assert.AreEqual(2, tuning.DronesAt(2, 10));
            Assert.AreEqual(3, tuning.DronesAt(1, 25));
            Assert.AreEqual(2, tuning.DronesAt(3, 0));
            Assert.AreEqual(4, tuning.DronesAt(5, 10));
            Assert.AreEqual(4, tuning.DronesAt(9, 30), "one for each lane at most");
            CollectionAssert.IsEmpty(tuning.Problems());
        }

        [Test]
        public void Without_drone_levels_no_drone_flies_and_every_lane_is_open()
        {
            var tuning = new DodgeTuning { OrbChance = 0d };
            DodgeDriver driver = Driver(tuning, 3);

            driver.Play(60, Safely);

            Assert.AreEqual(0, InDrill(driver.Run));
            Assert.IsTrue(driver.Launches.All(incoming => incoming.Drone == null));
            Assert.AreEqual(4, driver.Launches.Select(incoming => incoming.Lane).Distinct().Count());
        }

        [Test]
        public void The_first_drone_holds_the_lane_ahead_and_sends_every_launch_along_it()
        {
            DodgeDriver driver = Driver(OneDrone(), 5);

            Assert.AreEqual(1, InDrill(driver.Run));
            driver.Play(3, Safely);

            DodgeDrone drone = driver.Launches[0].Drone;
            Assert.IsNotNull(drone);
            Assert.IsTrue(driver.Launches.All(incoming => incoming.Lane == DodgeLane.Front && incoming.Drone == drone));
        }

        [Test]
        public void A_drone_tours_the_lanes_three_launches_at_a_time_and_sends_nothing_while_it_flies()
        {
            DodgeTuning tuning = OneDrone();
            DodgeDriver driver = Driver(tuning, 7);

            driver.Play(12, Safely);

            DodgeLane[] tour = { DodgeLane.Front, DodgeLane.Left, DodgeLane.Below, DodgeLane.Right };
            for (int i = 0; i < 12; i++)
                Assert.AreEqual(tour[i / 3], driver.Launches[i].Lane, "launch " + (i + 1));

            // Each move starts once the drone's last threat has reached the Dart and takes the drone's seconds.
            for (int i = 3; i < 12; i += 3)
            {
                Incoming last = driver.Launches[i - 1];
                Assert.That(driver.Launches[i].LaunchTime, Is.GreaterThanOrEqualTo(last.CrossingTime + tuning.DroneMoveSeconds - 1e-9),
                    "launch " + (i + 1) + " waits for the drone to get to its lane");
            }

            // Its third launch from the right has passed, so it is on its way round to ahead again.
            DodgeDrone drone = driver.Launches[11].Drone;
            Assert.IsTrue(drone.FromLane);
            Assert.AreEqual(DodgeLane.Right, drone.From);
            Assert.AreEqual(DodgeLane.Front, drone.Lane);
            Assert.AreEqual(driver.Launches[11].CrossingTime, drone.Departs, 1e-9);
            Assert.AreEqual(drone.Departs + tuning.DroneMoveSeconds, drone.Arrives, 1e-9);
        }

        [Test]
        public void A_new_level_brings_a_drone_that_flies_in_to_the_first_free_lane_of_the_tour()
        {
            DodgeTuning tuning = OneDrone();
            tuning.DroneLevels = new[] { 1, 2 };
            tuning.XpPerLevel = new[] { 20, 100000 };
            DodgeDriver driver = Driver(tuning, 11);

            // Two dodges reach level 2, while the first drone is still ahead.
            driver.Play(2, Safely);

            Assert.AreEqual(2, driver.Run.Level.Number);
            DodgeDrone joined = driver.Run.Drones.Single(drone => drone.InDrillAt(driver.Run.Time) && drone != driver.Launches[0].Drone);
            Assert.IsFalse(joined.FromLane);
            Assert.AreEqual(DodgeLane.Left, joined.Lane);
            Assert.AreEqual(driver.Launches[1].CrossingTime, joined.Departs, 1e-9);
            Assert.AreEqual(joined.Departs + tuning.DroneMoveSeconds, joined.Arrives, 1e-9);

            double arrived = joined.Arrives;
            int before = driver.Launches.Count;
            driver.Play(20, Safely);

            List<Incoming> later = driver.Launches.Skip(before).ToList();
            Assert.IsTrue(later.Any(incoming => incoming.Drone == joined), "the new drone fires");
            Assert.IsTrue(later.Any(incoming => incoming.Drone != joined), "and so does the first");
            Assert.IsTrue(later.Where(incoming => incoming.Drone == joined).All(incoming => incoming.LaunchTime >= arrived - 1e-9),
                "not before it gets to its lane");
        }

        [Test]
        public void A_streaks_drone_leaves_after_a_hit_once_its_threats_have_passed_and_sends_nothing_more()
        {
            DodgeTuning tuning = OneDrone();
            tuning.DroneStreaks = new[] { 3 };
            tuning.DroneVolleys = 1000;
            tuning.CrossfireChance = 0d;
            DodgeDriver driver = Driver(tuning, 13);

            driver.Play(3, Safely);
            Assert.AreEqual(2, InDrill(driver.Run), "a streak of 3 brings one more drone");

            // Dodge everything until the new drone fires, then let its threat hit.
            Incoming fromLeft = null;
            for (int i = 0; i < 40 && fromLeft == null; i++)
            {
                Incoming incoming = driver.Next();
                if (incoming.Lane == DodgeLane.Left)
                {
                    fromLeft = incoming;
                    break;
                }

                driver.Tap(DodgeDriver.KeyFor(DodgeDriver.EscapeOf(incoming)), Safely(incoming));
                driver.Finish(incoming);
            }

            Assert.IsNotNull(fromLeft, "the drone on the left fires");
            DodgeDrone drone = fromLeft.Drone;
            Assert.AreEqual(DodgeResult.Hit, driver.Finish(fromLeft).Result);
            double hit = fromLeft.CrossingTime;

            // Whatever else it had on the way passes first; then it flies out of the drill.
            double lastOfIts = driver.Launches.Where(incoming => incoming.Drone == drone).Max(incoming => incoming.CrossingTime);
            driver.Run.AdvanceTo(lastOfIts);
            Assert.IsFalse(drone.HasLane);
            Assert.AreEqual(lastOfIts, drone.Departs, 1e-9);
            Assert.AreEqual(DodgeLane.Left, drone.From);

            // No presses from here on, so the streak stays down and brings no drone back meanwhile.
            driver.Run.AdvanceTo(drone.Arrives);
            Assert.IsFalse(drone.InDrillAt(driver.Run.Time));
            Assert.IsTrue(driver.Launches.Where(incoming => incoming.LaunchTime > hit).All(incoming => incoming.Lane == DodgeLane.Front));
            Assert.That(driver.Launches.Count(incoming => incoming.LaunchTime > hit), Is.GreaterThan(0));
        }

        [Test]
        public void One_drone_never_sends_a_crossfire()
        {
            DodgeTuning tuning = OneDrone();
            tuning.CrossfireChance = 1d;
            tuning.CrossfireFromStreak = 0;
            DodgeDriver driver = Driver(tuning, 17);

            driver.Play(30, Safely);

            Assert.IsTrue(driver.Launches.All(incoming => incoming.Partner == null));
        }

        [Test]
        public void Four_drones_hold_every_lane_and_never_move()
        {
            DodgeTuning tuning = OneDrone();
            tuning.DroneLevels = new[] { 1, 1, 1, 1, 1 };
            DodgeDriver driver = Driver(tuning, 19);

            Assert.AreEqual(4, InDrill(driver.Run));
            driver.Play(40, Safely);

            Assert.AreEqual(4, driver.Launches.Select(incoming => incoming.Lane).Distinct().Count());
            Assert.IsTrue(driver.Run.Drones.Where(drone => drone.InDrillAt(driver.Run.Time)).All(drone => !drone.FromLane));
        }

        [Test]
        public void A_launch_along_a_lane_no_ready_drone_holds_is_refused()
        {
            DodgeTuning tuning = OneDrone();
            var driver = new DodgeDriver(tuning, ScriptedLaunches.Bolt(DodgeLane.Left));

            Assert.Throws<System.InvalidOperationException>(() => driver.Next());
        }

        [Test]
        public void One_large_step_gives_the_same_launches_and_drones_as_many_small_ones()
        {
            // No presses: every threat hits, every Orb is caught, and the Orbs raise the level, which brings drones.
            var tuning = new DodgeTuning
            {
                DroneLevels = new[] { 1, 2, 3 },
                OrbChance = 0.4d,
                BoltDrain = 0,
                BarDrain = 0,
                XpPerLevel = new[] { 25, 25, 25, 100000 },
            };
            var large = new DodgeRun(tuning, new DodgeProgress(tuning.XpPerLevel), new RandomLaunches(23));
            var small = new DodgeRun(tuning, new DodgeProgress(tuning.XpPerLevel), new RandomLaunches(23));
            var largeLaunches = new List<string>();
            var smallLaunches = new List<string>();
            large.Launched += incoming => largeLaunches.Add(Describe(incoming));
            small.Launched += incoming => smallLaunches.Add(Describe(incoming));

            large.AdvanceTo(80d);
            while (small.Time < 80d) small.AdvanceTo(System.Math.Min(80d, small.Time + 0.013d));

            Assert.That(largeLaunches.Count, Is.GreaterThan(20));
            CollectionAssert.AreEqual(largeLaunches, smallLaunches);
            Assert.That(large.Level.Number, Is.GreaterThanOrEqualTo(3), "the Orbs brought the drones of level 3");
            for (int i = 0; i < large.Drones.Count; i++)
                Assert.AreEqual(Describe(large.Drones[i], 80d), Describe(small.Drones[i], 80d), "slot " + i);
        }

        static string Describe(Incoming incoming)
        {
            return incoming.Id + " " + incoming.Lane + " " + incoming.Kind + " " + incoming.LaunchTime.ToString("R")
                + " " + (incoming.Drone != null ? incoming.Drone.Slot : -1);
        }

        static string Describe(DodgeDrone drone, double time)
        {
            return drone.InDrillAt(time) + " " + drone.HasLane + " " + drone.Lane + " " + drone.FromLane + " " + drone.From
                + " " + drone.Departs.ToString("R") + " " + drone.Arrives.ToString("R");
        }
    }
}
