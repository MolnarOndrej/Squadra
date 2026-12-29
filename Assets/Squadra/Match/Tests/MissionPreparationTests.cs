using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Squadra.Preparation;
using Squadra.Missions;
using Squadra.Simulation;

namespace Squadra.Tests
{
    /// <summary>
    /// From a mission file to a match: what preparing a mission keeps from the file, what it refuses,
    /// and the looks it gives the worlds. The match built from a prepared mission is checked through
    /// its public boundary, as the scene uses it.
    /// </summary>
    public class MissionPreparationTests
    {
        const string FirstContactPath = "Assets/StreamingAssets/Missions/mission-01.json";
        const string ThreeCornersPath = "Assets/StreamingAssets/Missions/mission-02.json";

        static WorldPools Pools => new WorldPools(
            new WorldPool(new[] { "planet-a", "planet-b", "planet-c" }),
            new WorldPool(new[] { "moon-a" }),
            new WorldPool(new[] { "rock-a", "rock-b" }),
            new[] { "nebula", "void" });


        static string FirstContact() => Bundled(FirstContactPath);

        static string Bundled(string projectPath)
        {
            // Tests run from the project folder; look upward too, so they also run from a build folder.
            string folder = Directory.GetCurrentDirectory();
            while (folder != null)
            {
                string path = Path.Combine(folder, projectPath);
                if (File.Exists(path)) return File.ReadAllText(path);
                folder = Path.GetDirectoryName(folder);
            }

            Assert.Fail("Could not find " + projectPath);
            return null;
        }


        static string Mission(string nodes, string players = null, double scale = 1, string id = "m-test",
            string name = "Test")
        {
            players ??= "{ \"id\": \"player1\", \"color\": \"blue\" }, { \"id\": \"player2\", \"color\": \"red\" }";
            return "{ \"schemaVersion\": 2, \"id\": \"" + id + "\", \"name\": \"" + name + "\", \"map\": { \"distanceScale\": "
                + scale.ToString(System.Globalization.CultureInfo.InvariantCulture) + " }, \"players\": [" + players
                + "], \"nodes\": [" + nodes + "] }";
        }

        static string Node(string id, string type, double x, double y, string owner = null, int darts = 0, double size = 1)
        {
            string ownerText = owner == null ? "null" : "\"" + owner + "\"";
            return "{ \"id\": \"" + id + "\", \"type\": \"" + type + "\", \"size\": "
                + size.ToString(System.Globalization.CultureInfo.InvariantCulture) + ", \"position\": { \"x\": "
                + x.ToString(System.Globalization.CultureInfo.InvariantCulture) + ", \"y\": "
                + y.ToString(System.Globalization.CultureInfo.InvariantCulture) + " }, \"owner\": " + ownerText
                + ", \"darts\": " + darts + " }";
        }

        static string Player(string id, string color) => "{ \"id\": \"" + id + "\", \"color\": \"" + color + "\" }";

        // player1 and its opponents, each in the next color of this list and with one planet 4 units further on.
        static readonly string[] Colors = { "orange", "red", "blue", "purple", "green", "yellow" };

        static readonly Faction[] Factions =
            { Faction.Orange, Faction.Red, Faction.Blue, Faction.Purple, Faction.Green, Faction.Yellow };

        static string Everyone(int count, int humanDarts = 10, int opponentDarts = 10)
        {
            var players = new List<string>();
            var nodes = new List<string>();
            for (int i = 0; i < count; i++)
            {
                string id = i == 0 ? "player1" : "rival-" + i;
                players.Add(Player(id, Colors[i]));
                nodes.Add(Node("W" + i, "planet", 4 * i, 0, id, i == 0 ? humanDarts : opponentDarts));
            }

            return Mission(string.Join(", ", nodes), string.Join(", ", players));
        }

        static string TwoSides(string extraNodes = "") =>
            Mission(Node("A", "planet", 0, 0, "player1", 10) + ", " + Node("B", "planet", 6, 0, "player2", 10) + extraNodes);

        static PreparationOutcome Prepare(string text, string id = "m-test", int seed = 1, WorldPools pools = null)
        {
            return MissionPreparation.Prepare(id, id, text, pools ?? Pools, new Random(seed));
        }

        static PreparedMission Ready(string text, string id = "m-test", int seed = 1)
        {
            PreparationOutcome outcome = Prepare(text, id, seed);
            Assert.IsTrue(outcome.Ok, outcome.Explanation);
            return outcome.Mission;
        }

        static void AssertRefused(PreparationOutcome outcome, string mentions)
        {
            Assert.IsFalse(outcome.Ok);
            Assert.IsNull(outcome.Mission);
            StringAssert.Contains(mentions, outcome.Explanation);
        }

        // ------------------------------------------------------------ First Contact

        [Test]
        public void First_Contact_keeps_its_worlds_owners_and_Darts()
        {
            PreparedMission mission = Ready(FirstContact(), "mission-01");

            Assert.AreEqual("mission-01", mission.Id);
            Assert.AreEqual("First Contact", mission.Name);
            Assert.IsFalse(mission.EpicMusic);
            Assert.AreEqual(1d, MissionJson.Read(FirstContact()).Mission.DistanceScale);
            Assert.AreEqual(3, mission.Worlds.Count);

            AssertWorld(mission.Worlds[0], "N1", NodeKind.Planet, -11.6667f, 7.1584f, 1.15f, Faction.Blue, 30);
            AssertWorld(mission.Worlds[1], "N2", NodeKind.Moon, -2.1333f, 10.975f, 0.55f, Faction.Neutral, 0);
            AssertWorld(mission.Worlds[2], "N3", NodeKind.Planet, 7.5333f, 7.5083f, 1.2f, Faction.Red, 30);

            var match = new Match(mission.CreateConfig());
            CollectionAssert.AreEqual(new[] { Faction.Blue, Faction.Red }, match.Players.Select(p => p.Faction));
            Assert.AreEqual(Faction.Blue, match.Human);
            Assert.AreEqual("moon-a", mission.Worlds[1].Look.VariantId);
            Assert.AreNotEqual(mission.Worlds[0].Look.VariantId, mission.Worlds[2].Look.VariantId);
            Assert.IsTrue(match.CanLaunch(Faction.Blue, 0, 1));
            Assert.IsTrue(match.CanLaunch(Faction.Blue, 0, 2));
            Assert.IsTrue(match.CanLaunch(Faction.Red, 2, 0));
            Assert.IsTrue(match.CanLaunch(Faction.Red, 2, 1));
            Assert.AreEqual(MatchStatus.InProgress, match.Status);
        }

        [Test]
        public void Preparation_preserves_the_epic_music_setting()
        {
            string text = FirstContact().Replace("\"epicMusic\": false", "\"epicMusic\": true");
            Assert.IsTrue(Ready(text, "mission-01").EpicMusic);
        }

        static void AssertWorld(PreparedWorld world, string id, NodeKind kind, float x, float y, float radius,
            Faction owner, int darts)
        {
            Assert.AreEqual(id, world.NodeId);
            Assert.AreEqual(kind, world.Kind, id);
            Assert.AreEqual(x, world.Position.X, 1e-4, id);
            Assert.AreEqual(y, world.Position.Y, 1e-4, id);
            Assert.AreEqual(radius, world.Radius, 1e-6, id);
            Assert.AreEqual(owner, world.Owner, id);
            Assert.AreEqual(darts, world.Darts, id);
        }

        [Test]
        public void First_Contact_is_named_like_its_campaign_entry()
        {
            PreparationOutcome outcome = MissionPreparation.Prepare("mission-01", "mission-01", FirstContact(), Pools,
                new Random(1));

            Assert.IsTrue(outcome.Ok, outcome.Explanation);
        }

        // ------------------------------------------------------------ Three Corners

        [Test]
        public void Three_Corners_is_played_by_three_with_the_human_in_green()
        {
            PreparationOutcome outcome = MissionPreparation.Prepare("mission-02", "mission-02", Bundled(ThreeCornersPath), Pools,
                new Random(1));

            Assert.IsTrue(outcome.Ok, outcome.Explanation);
            Assert.AreEqual("Three Corners", outcome.Mission.Name);
            Assert.AreEqual(Faction.Green, outcome.Mission.Human);
            CollectionAssert.AreEqual(new[] { Faction.Green, Faction.Red, Faction.Blue }, outcome.Mission.Players);
            foreach (Faction player in outcome.Mission.Players)
                Assert.AreEqual(1, outcome.Mission.Worlds.Count(world => world.Owner == player), player + " starts with one world");
        }

        // ------------------------------------------------------------ identity

        [Test]
        public void A_campaign_entry_or_file_name_that_differs_from_the_mission_ID_is_refused()
        {
            string text = TwoSides();

            AssertRefused(MissionPreparation.Prepare("M-TEST", "m-test", text, Pools, new Random(1)), "campaign entry");
            AssertRefused(MissionPreparation.Prepare("m-test", "m-test-2", text, Pools, new Random(1)), "m-test-2.json");
        }

        [Test]
        public void Renaming_a_mission_keeps_its_identity()
        {
            string renamed = Mission(Node("A", "planet", 0, 0, "player1", 10) + ", " + Node("B", "planet", 6, 0, "player2"), name: "A New Name");

            PreparedMission mission = Ready(renamed);

            Assert.AreEqual("m-test", mission.Id);
            Assert.AreEqual("A New Name", mission.Name);
        }

        // ------------------------------------------------------------ what cannot be played

        [Test]
        public void A_file_the_mission_format_refuses_is_refused_with_its_reasons()
        {
            AssertRefused(Prepare("{ not json"), "line 1");
            AssertRefused(Prepare(TwoSides().Replace("\"darts\": 10", "\"darts\": 10, \"extra\": 1")), "extra");
        }

        [Test]
        public void An_unfinished_editor_mission_is_refused_rather_than_started()
        {
            AssertRefused(Prepare(Mission("", players: "")), "2 to 6 players");
            AssertRefused(Prepare(Mission(Node("A", "planet", 0, 0, "player1", 10))), "\"player2\" owns no node");
        }

        [Test]
        public void A_mission_needs_player1_and_at_least_one_opponent()
        {
            string alone = Player("player1", "blue");
            AssertRefused(Prepare(Mission(Node("A", "planet", 0, 0, "player1", 10), alone)), "2 to 6 players");

            string noHuman = Player("human", "blue") + ", " + Player("player2", "red");
            AssertRefused(Prepare(Mission(Node("A", "planet", 0, 0, "human", 10) + ", " + Node("B", "planet", 6, 0, "player2"), noHuman)),
                "\"player1\", the human player");
        }

        [Test]
        public void Every_player_must_own_a_world()
        {
            string three = Player("player1", "blue") + ", " + Player("player2", "red") + ", " + Player("player3", "green");

            AssertRefused(Prepare(Mission(Node("A", "planet", 0, 0, "player1", 10) + ", " + Node("B", "planet", 6, 0, "player2"), three)),
                "\"player3\" owns no node");
        }

        [Test]
        public void Positions_beyond_what_the_game_can_place_are_refused_not_moved()
        {
            string far = Mission(Node("A", "planet", 0, 0, "player1", 10) + ", " + Node("B", "planet", 60000, 0, "player2"), scale: 2);

            AssertRefused(Prepare(far), "nodes[1].position");

            string near = Mission(Node("A", "planet", 0, 0, "player1", 10) + ", " + Node("B", "planet", 60000, 0, "player2"), scale: 1);
            Assert.IsTrue(Prepare(near).Ok);
        }

        [Test]
        public void More_starting_Darts_than_the_game_can_count_are_refused()
        {
            string many = Mission(Node("A", "planet", 0, 0, "player1", 900000) + ", " + Node("B", "planet", 6, 0, "player2", 200000));

            AssertRefused(Prepare(many), "1100000 Darts");
        }

        [Test]
        public void A_type_without_surfaces_refuses_only_the_missions_that_use_it()
        {
            var noRocks = new WorldPools(Pools.For(Squadra.Missions.MissionNodeType.Planet),
                Pools.For(Squadra.Missions.MissionNodeType.Moon), new WorldPool(new string[0]),
                Pools.Backdrops);
            string withRock = TwoSides(", " + Node("R", "asteroid", 3, 3, size: 0.3));

            AssertRefused(Prepare(withRock, pools: noRocks), "asteroid surface materials");
            Assert.IsTrue(Prepare(TwoSides(), pools: noRocks).Ok, "a mission without asteroids does not need them");
        }

        [Test]
        public void Without_any_space_backdrop_no_mission_can_be_played()
        {
            var noBackdrops = new WorldPools(Pools.For(Squadra.Missions.MissionNodeType.Planet),
                Pools.For(Squadra.Missions.MissionNodeType.Moon), Pools.For(Squadra.Missions.MissionNodeType.Asteroid),
                new[] { " ", "" });

            AssertRefused(Prepare(TwoSides(), pools: noBackdrops), "No space backdrop materials");
        }

        [Test]
        public void Warnings_are_kept_but_do_not_stop_a_mission()
        {
            // Coincident worlds are allowed and produce a warning.
            PreparationOutcome outcome = Prepare(TwoSides(", " + Node("Overlap", "moon", 0, 0)));

            Assert.IsTrue(outcome.Ok, outcome.Explanation);
            CollectionAssert.IsNotEmpty(outcome.Warnings);
        }

        // ------------------------------------------------------------ conversion

        [Test]
        public void Distance_scale_spaces_the_worlds_without_resizing_them()
        {
            // Fractional and negative positions, on a scale of 2.5.
            string text = Mission(
                Node("Far", "moon", -1.5, -2, "player2", 5, size: 0.5) + ", "
                + Node("Home", "planet", 1.5, 2, "player1", 10, size: 1.25) + ", "
                + Node("Rock", "asteroid", 4.5, 2, null, 0, size: 0.3), scale: 2.5);
            PreparedMission mission = Ready(text);

            int home = mission.IndexOf("Home");
            int far = mission.IndexOf("Far");
            int rock = mission.IndexOf("Rock");
            Assert.AreEqual(1, home);
            Assert.AreEqual(-1, mission.IndexOf("Nowhere"));
            Assert.AreEqual(3.75f, mission.Worlds[home].Position.X, 1e-6);
            Assert.AreEqual(-5f, mission.Worlds[far].Position.Y, 1e-6);
            Assert.AreEqual(1.25f, mission.Worlds[home].Radius, 1e-6, "sizes are radii in game units already");
            Assert.AreEqual(0.3f, mission.Worlds[rock].Radius, 1e-6);
            Assert.AreEqual(NodeKind.Asteroid, mission.Worlds[rock].Kind);

            MatchConfig config = mission.CreateConfig();
            config.FleetSpeed = 2;
            var match = new Match(config);

            // Home to Far is 5 map units: 12.5 game units, 6.25 s. Home to Rock is 3: 7.5 game units, 3.75 s.
            Assert.AreEqual(6.25, match.TravelTime(home, far), 1e-5);
            Assert.AreEqual(3.75, match.TravelTime(home, rock), 1e-5);

            Assert.IsTrue(match.TryLaunch(Faction.Blue, home, far, out Fleet fleet));
            Assert.AreEqual(6.25, fleet.Duration, 1e-5);
        }

        [Test]
        public void Every_attempt_starts_from_the_same_untouched_state()
        {
            PreparedMission mission = Ready(TwoSides());
            var first = new Match(mission.CreateConfig());
            first.TryLaunch(Faction.Blue, 0, 1);
            first.Advance(40);

            var again = new Match(mission.CreateConfig());

            Assert.AreEqual(10, again.Nodes[0].Darts);
            Assert.AreEqual(Faction.Red, again.Nodes[1].Owner);
            Assert.AreEqual(0, again.Fleets.Count);
            Assert.AreEqual(0, again.Elapsed);
            Assert.AreEqual(10, mission.Worlds[0].Darts, "the prepared mission is never changed by play");
        }

        // ------------------------------------------------------------ players

        [Test]
        public void Everyone_in_the_file_plays_in_its_own_color_with_player1_as_the_human([Range(2, 6)] int count)
        {
            PreparedMission mission = Ready(Everyone(count));

            CollectionAssert.AreEqual(Factions.Take(count), mission.Players);
            Assert.AreEqual(Faction.Orange, mission.Human);
            CollectionAssert.AreEqual(Factions.Take(count), mission.Worlds.Select(world => world.Owner));

            var match = new Match(mission.CreateConfig());
            Assert.AreEqual(Faction.Orange, match.Human);
            CollectionAssert.AreEqual(Factions.Take(count), match.Players.Select(player => player.Faction));
            match.Advance(5);
            Assert.AreEqual(MatchStatus.InProgress, match.Status);
            foreach (Faction player in Factions.Take(count))
                Assert.AreEqual(15, match.TotalDarts(player), player + " builds Darts without any orders");
        }

        [Test]
        public void The_human_plays_player1_wherever_the_file_lists_it()
        {
            string swapped = Player("player2", "blue") + ", " + Player("player1", "red");
            PreparedMission mission = Ready(Mission(
                Node("A", "planet", 0, 0, "player1", 10) + ", " + Node("B", "planet", 6, 0, "player2", 20), swapped));

            var match = new Match(mission.CreateConfig());

            Assert.AreEqual(Faction.Red, match.Human);
            Assert.AreEqual(Faction.Red, match.Nodes[0].Owner);
            Assert.AreEqual(Faction.Red, match.Players[0].Faction, "results list the human first");
        }

        [Test]
        public void A_prepared_mission_is_won_by_taking_every_opponents_world([Values(2, 3, 6)] int count)
        {
            var match = new Match(Ready(Everyone(count, 1000, 5)).CreateConfig());

            for (int i = 1; i < count; i++)
            {
                Assert.AreEqual(MatchStatus.InProgress, match.Status, (count - i) + " opponents are left");
                Assert.IsTrue(match.TryLaunch(Faction.Orange, i - 1, i));
                match.Advance(20); // the flight, the battle and the capture
            }

            Assert.AreEqual(MatchStatus.Victory, match.Status);
            CollectionAssert.AreEqual(Factions.Take(count), match.Results.Players.Select(player => player.Faction));
            Assert.IsTrue(match.Results.Players[0].IsHuman);
            Assert.AreEqual(match.Results.Players[0].DartsLost, match.Results.Players.Skip(1).Sum(player => player.DartsLost));
        }

        [Test]
        public void A_third_player_reaching_a_battle_of_a_mission_is_refused_as_before()
        {
            // Only the human gives orders in a mission, so it takes an order of an opponent's to get here.
            var match = new Match(Ready(Everyone(3, 100, 100)).CreateConfig());
            match.TryLaunch(Faction.Orange, 0, 1);
            match.Advance(1);
            match.TryLaunch(Faction.Blue, 2, 1);

            Assert.Throws<NotSupportedException>(() => match.Advance(5));
        }

        // ------------------------------------------------------------ looks

        static string Crowded() => Mission(
            Node("P1", "planet", 0, 0, "player1", 10) + ", " + Node("P2", "planet", 5, 0, "player2", 10) + ", "
            + Node("P3", "planet", 10, 0) + ", " + Node("P4", "planet", 15, 0) + ", " + Node("P5", "planet", 20, 0) + ", "
            + Node("M1", "moon", 0, 5) + ", " + Node("M2", "moon", 5, 5) + ", " + Node("M3", "moon", 10, 5) + ", "
            + Node("R1", "asteroid", 0, 10) + ", " + Node("R2", "asteroid", 5, 10));

        [Test]
        public void Each_world_draws_its_surface_from_its_own_type()
        {
            foreach (int seed in Enumerable.Range(0, 50))
            {
                PreparedMission mission = Ready(Crowded(), seed: seed);
                foreach (PreparedWorld world in mission.Worlds)
                {
                    WorldPool pool = Pools.For(world.Kind == NodeKind.Planet ? Squadra.Missions.MissionNodeType.Planet
                        : world.Kind == NodeKind.Moon ? Squadra.Missions.MissionNodeType.Moon
                        : Squadra.Missions.MissionNodeType.Asteroid);
                    CollectionAssert.Contains(pool.VariantIds, world.Look.VariantId, world.NodeId);
                }
            }
        }

        [Test]
        public void Surfaces_are_balanced_within_a_mission()
        {
            foreach (int seed in Enumerable.Range(0, 50))
            {
                PreparedMission mission = Ready(Crowded(), seed: seed);
                List<WorldLook> planets = mission.Worlds.Where(w => w.Kind == NodeKind.Planet).Select(w => w.Look).ToList();
                List<WorldLook> moons = mission.Worlds.Where(w => w.Kind == NodeKind.Moon).Select(w => w.Look).ToList();

                // Each type uses every surface before repeating it.
                AssertBalanced(planets.Select(l => l.VariantId), 3, 5);
                AssertBalanced(moons.Select(l => l.VariantId), 1, 3);
                AssertBalanced(mission.Worlds.Where(w => w.Kind == NodeKind.Asteroid).Select(w => w.Look.VariantId), 2, 2);
            }
        }

        static void AssertBalanced(IEnumerable<string> choices, int poolSize, int count)
        {
            List<int> uses = choices.GroupBy(c => c).Select(g => g.Count()).ToList();
            Assert.AreEqual(count, uses.Sum());
            Assert.AreEqual(Math.Min(poolSize, count), uses.Count, "every choice is used before any repeats");
            Assert.LessOrEqual(uses.Max() - uses.Min(), 1);
        }

        [Test]
        public void Each_mission_is_given_one_space_backdrop_from_the_pool()
        {
            var shown = new HashSet<string>();
            foreach (int seed in Enumerable.Range(0, 50))
            {
                string backdrop = Ready(TwoSides(), seed: seed).Assignment.BackdropId;
                CollectionAssert.Contains(Pools.Backdrops, backdrop);
                shown.Add(backdrop);
            }

            CollectionAssert.AreEquivalent(new[] { "nebula", "void" }, shown, "either backdrop can be dealt");
        }

        [Test]
        public void A_shared_assignment_gives_every_participant_the_same_worlds()
        {
            PreparedMission host = Ready(Crowded(), seed: 7);

            // Another participant: its own random state and its pools found in another order.
            var reordered = new WorldPools(
                new WorldPool(new[] { "planet-c", "planet-a", "planet-b" }),
                new WorldPool(new[] { "moon-a" }),
                new WorldPool(new[] { "rock-b", "rock-a" }),
                new[] { "void", "nebula" });
            PreparationOutcome guest = MissionPreparation.Prepare("m-test", "m-test", Crowded(), reordered, host.Assignment);

            Assert.IsTrue(guest.Ok, guest.Explanation);
            Assert.AreEqual(host.Assignment.BackdropId, guest.Mission.Assignment.BackdropId);
            foreach (PreparedWorld world in host.Worlds)
            {
                WorldLook theirs = guest.Mission.Worlds[guest.Mission.IndexOf(world.NodeId)].Look;
                Assert.AreEqual(world.Look.VariantId, theirs.VariantId, world.NodeId);
            }
        }

        [Test]
        public void An_assignment_with_a_surface_this_game_lacks_or_a_missing_world_is_refused()
        {
            PreparedMission host = Ready(TwoSides());
            var looks = new List<KeyValuePair<string, WorldLook>>
            {
                new KeyValuePair<string, WorldLook>("A", new WorldLook("planet-z")),
                new KeyValuePair<string, WorldLook>("B", host.Assignment.For("B")),
            };
            string backdrop = host.Assignment.BackdropId;
            AssertRefused(MissionPreparation.Prepare("m-test", "m-test", TwoSides(), Pools,
                new WorldAssignment("m-test", backdrop, looks)), "\"planet-z\", which this game does not have");

            AssertRefused(MissionPreparation.Prepare("m-test", "m-test", TwoSides(), Pools,
                new WorldAssignment("m-test", backdrop, looks.Skip(1))), "Node A has no look");

            AssertRefused(MissionPreparation.Prepare("m-test", "m-test", TwoSides(), Pools,
                new WorldAssignment("m-other", backdrop, looks)), "for mission \"m-other\"");

            var known = new List<KeyValuePair<string, WorldLook>>
            {
                new KeyValuePair<string, WorldLook>("A", host.Assignment.For("A")),
                new KeyValuePair<string, WorldLook>("B", host.Assignment.For("B")),
            };
            AssertRefused(MissionPreparation.Prepare("m-test", "m-test", TwoSides(), Pools,
                new WorldAssignment("m-test", "aurora", known)), "space backdrop \"aurora\"");
        }
    }
}
