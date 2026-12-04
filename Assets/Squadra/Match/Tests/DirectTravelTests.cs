using System.Collections.Generic;
using NUnit.Framework;
using Squadra.Simulation;

namespace Squadra.Tests
{
    /// <summary>
    /// Direct fleet orders, travel and arrivals. Asteroids hold, receive and send fleets without producing Darts.
    /// </summary>
    public class DirectTravelTests
    {
        static NodeConfig World(NodeKind kind, float x, Faction owner, int darts)
        {
            return new NodeConfig
            {
                Name = kind.ToString(),
                Kind = kind,
                Position = new MapPoint(x, 0),
                Owner = owner,
                Darts = darts,
                ProductionInterval = 0,
            };
        }

        static Match Battlefield()
        {
            var config = new MatchConfig { FleetSpeed = 2 };
            config.Nodes.Add(World(NodeKind.Planet, 0, Faction.Blue, 10));
            config.Nodes.Add(World(NodeKind.Asteroid, 4, Faction.Neutral, 0));
            config.Nodes.Add(World(NodeKind.Moon, 8, Faction.Red, 10));
            config.Nodes.Add(World(NodeKind.Asteroid, 2, Faction.Blue, 5));
            config.Nodes.Add(World(NodeKind.Asteroid, 0, Faction.Blue, 0));
            config.Nodes.Add(World(NodeKind.Asteroid, 0, Faction.Blue, 3));
            return new Match(config);
        }

        [Test]
        public void Fleets_cross_in_open_space_and_fly_past_intervening_worlds()
        {
            Match match = Battlefield();

            Assert.IsTrue(match.TryLaunch(Faction.Blue, 0, 2, out Fleet east));
            Assert.IsTrue(match.TryLaunch(Faction.Red, 2, 0, out Fleet west));
            Assert.AreEqual(10, east.Darts);
            Assert.AreEqual(4d, east.Duration);
            Assert.AreEqual(4d, west.Duration);

            match.Advance(2);
            Assert.AreEqual(2, match.Fleets.Count);
            Assert.AreEqual(0, match.Nodes[1].Darts);
            Assert.AreEqual(Faction.Neutral, match.Nodes[1].Captor);

            match.Advance(2);
            Assert.AreEqual(0, match.Fleets.Count);
            Assert.AreEqual(Faction.Blue, match.Nodes[2].Captor);
            Assert.AreEqual(Faction.Red, match.Nodes[0].Captor);
        }

        [TestCase(0, 1, 2d)]
        [TestCase(0, 3, 1d)]
        [TestCase(0, 2, 4d)]
        public void Destination_ownership_does_not_change_travel_time(int source, int target, double duration)
        {
            Match match = Battlefield();

            Assert.IsTrue(match.CanLaunch(Faction.Blue, source, target));
            Assert.IsTrue(match.TryLaunch(Faction.Blue, source, target, out Fleet fleet));
            Assert.AreEqual(duration, fleet.Duration);
            Assert.AreEqual(0, match.Nodes[source].Darts);
        }

        [TestCase(Faction.Blue, 0, 0)]
        [TestCase(Faction.Blue, 0, 99)]
        [TestCase(Faction.Blue, -1, 1)]
        [TestCase(Faction.Blue, 2, 1)]
        [TestCase(Faction.Blue, 4, 1)]
        [TestCase(Faction.Neutral, 1, 2)]
        public void An_ineligible_order_starts_no_fleet(Faction issuer, int source, int target)
        {
            Match match = Battlefield();
            int launched = 0;
            match.FleetLaunched += _ => launched++;

            Assert.IsFalse(match.CanLaunch(issuer, source, target));
            Assert.IsFalse(match.TryLaunch(issuer, source, target));
            Assert.AreEqual(10, match.Nodes[0].Darts);
            Assert.AreEqual(0, match.Fleets.Count);
            Assert.AreEqual(0, launched);
        }

        [TestCase(0.25)]
        [TestCase(4)]
        public void Arrivals_follow_distance_and_share_an_instant_in_launch_order(double step)
        {
            Match match = Battlefield();
            var arrivals = new List<(int FleetId, double Time)>();
            match.FleetArrived += arrival => arrivals.Add((arrival.FleetId, match.Elapsed));
            Assert.IsTrue(match.TryLaunch(Faction.Red, 2, 0, out Fleet far));
            Assert.IsTrue(match.TryLaunch(Faction.Blue, 0, 4, out Fleet first));
            Assert.IsTrue(match.TryLaunch(Faction.Blue, 5, 4, out Fleet second));
            Assert.IsTrue(match.TryLaunch(Faction.Blue, 3, 4, out Fleet near));
            Assert.AreEqual(0d, first.Duration);
            Assert.AreEqual(0d, second.Duration);
            CollectionAssert.IsEmpty(arrivals);

            for (double t = 0; t < 4; t += step) match.Advance(step);

            CollectionAssert.AreEqual(new[] { (first.Id, 0d), (second.Id, 0d), (near.Id, 1d), (far.Id, 4d) }, arrivals);
            Assert.AreEqual(18, match.Nodes[4].Darts);
        }

        // ------------------------------------------------------------ asteroids

        [Test]
        public void An_owned_asteroid_never_produces_whatever_its_interval()
        {
            var config = new MatchConfig();
            NodeConfig asteroid = NodeConfig.Asteroid("Rock", new MapPoint(0, 0), Faction.Blue, 5);
            asteroid.ProductionInterval = 1; // even when told to: an asteroid never produces
            config.Nodes.Add(asteroid);
            config.Nodes.Add(World(NodeKind.Planet, 50, Faction.Red, 0));
            var match = new Match(config);
            int produced = 0;
            match.DartProduced += node => { if (node.Id == 0) produced++; };

            match.Advance(60);

            Assert.AreEqual(5, match.Nodes[0].Darts);
            Assert.AreEqual(0, produced);
            Assert.IsFalse(match.Nodes[0].CanProduce);
            Assert.IsFalse(match.Nodes[0].IsProducing);
            Assert.AreEqual(0f, match.Nodes[0].ProductionProgress);
        }

        [Test]
        public void Planets_and_moons_keep_their_production_rates()
        {
            var config = new MatchConfig();
            config.Nodes.Add(NodeConfig.Planet("Planet", new MapPoint(0, 0), Faction.Blue, 0));
            config.Nodes.Add(NodeConfig.Moon("Moon", new MapPoint(5, 0), Faction.Blue, 0));
            config.Nodes.Add(NodeConfig.Asteroid("Rock", new MapPoint(10, 0), Faction.Blue, 0));
            config.Nodes.Add(World(NodeKind.Planet, 50, Faction.Red, 0));
            var match = new Match(config);

            match.Advance(10);

            Assert.AreEqual(10, match.Nodes[0].Darts);
            Assert.AreEqual(5, match.Nodes[1].Darts);
            Assert.AreEqual(0, match.Nodes[2].Darts);
        }

        [Test]
        public void Asteroid_guards_fight_are_captured_and_the_asteroid_then_sends_fleets()
        {
            // Blue's 10 against 3 neutral guards on the asteroid, two seconds away.
            var config = new MatchConfig { FleetSpeed = 2 };
            config.Nodes.Add(World(NodeKind.Planet, 0, Faction.Blue, 10));
            config.Nodes.Add(World(NodeKind.Asteroid, 4, Faction.Neutral, 3));
            config.Nodes.Add(World(NodeKind.Planet, 8, Faction.Red, 20));
            var match = new Match(config);

            Assert.IsTrue(match.TryLaunch(Faction.Blue, 0, 1));
            match.Advance(2);
            Assert.IsTrue(match.Nodes[1].IsContested, "the guards fight");
            Assert.AreEqual(Faction.Neutral, match.Nodes[1].Battle.Stationed);

            match.Advance(new BattleTiming().Duration(10, 3));
            Assert.IsFalse(match.Nodes[1].IsContested);
            Assert.AreEqual(7, match.Nodes[1].Darts);
            Assert.AreEqual(Faction.Blue, match.Nodes[1].Captor);

            match.Advance(match.CaptureDuration);
            Assert.AreEqual(Faction.Blue, match.Nodes[1].Owner);
            Assert.IsFalse(match.Nodes[1].IsProducing);

            Assert.IsTrue(match.TryLaunch(Faction.Blue, 1, 2), "an owned asteroid sends its fleet like any world");
            Assert.AreEqual(0, match.Nodes[1].Darts);
        }
    }
}
