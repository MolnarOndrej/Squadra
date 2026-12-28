using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Squadra.Campaign;
using Squadra.Preparation;

namespace Squadra.Tests
{
    /// <summary>
    /// The campaign as it is found in the missions folder: which files are its missions and in what order, what becomes
    /// of gaps, broken files and files with another name, and that one bad file never costs the player the others.
    /// </summary>
    public class CampaignMissionsTests
    {
        const string ShippedFolder = "Assets/StreamingAssets/Missions";

        /// <summary>A missions folder in memory. Lists its files in the order they were added.</summary>
        sealed class Folder : IMissionFolder
        {
            readonly List<string> names = new List<string>();
            readonly Dictionary<string, string> texts = new Dictionary<string, string>(StringComparer.Ordinal);

            public string Problem { get; set; }

            /// <summary>A null text is a file that is there but cannot be read.</summary>
            public Folder With(string fileName, string text)
            {
                names.Add(fileName);
                texts.Add(fileName, text);
                return this;
            }

            public Folder WithMission(string id) => With(id + ".json", Mission(id));

            public bool TryList(out IReadOnlyList<string> fileNames, out string problem)
            {
                fileNames = Problem == null ? names : null;
                problem = Problem;
                return Problem == null;
            }

            public bool TryRead(string fileName, out string text, out string problem)
            {
                text = texts[fileName];
                problem = text == null ? "Access was denied." : null;
                return text != null;
            }
        }

        static string Mission(string id)
        {
            return "{ \"schemaVersion\": 3, \"id\": \"" + id + "\", \"name\": \"The " + id + "\", \"epicMusic\": false,"
                + " \"map\": { \"distanceScale\": 1 }, \"players\": [ { \"id\": \"player1\", \"color\": \"blue\" },"
                + " { \"id\": \"player2\", \"color\": \"red\" } ], \"nodes\": ["
                + " { \"id\": \"A\", \"type\": \"planet\", \"size\": 1, \"position\": { \"x\": 0, \"y\": 0 }, \"owner\": \"player1\", \"darts\": 10 },"
                + " { \"id\": \"B\", \"type\": \"planet\", \"size\": 1, \"position\": { \"x\": 6, \"y\": 0 }, \"owner\": \"player2\", \"darts\": 10 } ] }";
        }

        static CampaignMissions Load(IMissionFolder folder)
        {
            var pool = new WorldPool(new[] { "surface" });
            return CampaignMissions.Load(folder, new WorldPools(pool, pool, pool, new[] { "space" }), new Random(1));
        }

        static MissionState[] States(CampaignMissions missions, int planned, params string[] completed)
        {
            var progress = new CampaignProgress();
            foreach (string id in completed) progress.Complete(id);
            MissionSlot[] slots = missions.ToSlots(planned);
            return slots.Select((_, i) => CampaignRules.StateOf(slots, progress, i)).ToArray();
        }

        static string[] Ids(MissionSlot[] slots) => slots.Select(slot => slot.Id).ToArray();

        // ------------------------------------------------------------ which files, in what order

        [Test]
        public void Missions_go_by_their_number_whatever_order_the_folder_lists_them_in()
        {
            CampaignMissions missions = Load(new Folder().WithMission("mission-10").WithMission("mission-02")
                .WithMission("mission-01").WithMission("mission-09"));

            CollectionAssert.AreEqual(new[] { "mission-01", "mission-02", "mission-09", "mission-10" },
                missions.Found.Select(mission => mission.Id));
            CollectionAssert.AreEqual(new[] { 1, 2, 9, 10 }, missions.Found.Select(mission => mission.Number));
            Assert.AreEqual("The mission-09", missions.Find("mission-09").Mission.Name);
        }

        [Test]
        public void A_file_put_into_the_folder_is_the_next_mission_with_nothing_else_to_set()
        {
            Folder folder = new Folder().WithMission("mission-01").WithMission("mission-02");
            Assert.AreEqual(2, Load(folder).ToSlots(0).Length);

            folder.WithMission("mission-03");

            MissionSlot[] slots = Load(folder).ToSlots(0);
            CollectionAssert.AreEqual(new[] { "mission-01", "mission-02", "mission-03" }, Ids(slots));
            Assert.IsTrue(slots.All(slot => slot.Ready));
        }

        [TestCase("mission-5ca30aebeaef44218af8015118a22344.json")]
        [TestCase("mission-1.json")]
        [TestCase("mission-001.json")]
        [TestCase("mission-100.json")]
        [TestCase("mission-00.json")]
        [TestCase("Mission-01.json")]
        [TestCase("mission-01.JSON")]
        [TestCase("mission-0a.json")]
        [TestCase("mission-01 copy.json")]
        [TestCase("draft.json")]
        [TestCase("mission-\u0661\u0662.json")]
        public void A_JSON_file_with_any_other_name_is_left_out_and_named(string fileName)
        {
            CampaignMissions missions = Load(new Folder().With(fileName, Mission("mission-01")).WithMission("mission-02"));

            CollectionAssert.AreEqual(new[] { fileName }, missions.LeftOut);
            CollectionAssert.AreEqual(new[] { "mission-02" }, missions.Found.Select(mission => mission.Id));
        }

        [TestCase("mission-01.json.meta")]
        [TestCase(".mission-01.json.0f8fad5bd9cb469fa16570867728950e.tmp")]
        [TestCase("mission-01")]
        [TestCase("notes.txt")]
        public void Files_of_other_kinds_are_passed_over_without_a_word(string fileName)
        {
            CampaignMissions missions = Load(new Folder().With(fileName, "anything").WithMission("mission-02"));

            Assert.IsEmpty(missions.LeftOut);
            CollectionAssert.AreEqual(new[] { "mission-02" }, missions.Found.Select(mission => mission.Id));
        }

        // ------------------------------------------------------------ gaps and planned missions

        [Test]
        public void Planned_missions_without_a_file_are_previews()
        {
            CampaignMissions missions = Load(new Folder().WithMission("mission-01").WithMission("mission-02"));

            CollectionAssert.AreEqual(
                new[]
                {
                    MissionState.Completed, MissionState.Available, MissionState.Preview, MissionState.Preview,
                    MissionState.Preview,
                },
                States(missions, 5, "mission-01"));
            CollectionAssert.AreEqual(new[] { "mission-01", "mission-02", "mission-03", "mission-04", "mission-05" },
                Ids(missions.ToSlots(5)));
        }

        [Test]
        public void Missions_beyond_the_planned_ones_are_in_the_campaign_too()
        {
            Folder folder = new Folder().WithMission("mission-01").WithMission("mission-02").WithMission("mission-03");

            Assert.AreEqual(3, Load(folder).ToSlots(2).Length);
        }

        [TestCase(-1, 0)]
        [TestCase(0, 0)]
        [TestCase(1000, CampaignMissions.MaxMissions)]
        public void The_plan_reaches_no_further_than_the_numbers_do(int planned, int expected)
        {
            Assert.AreEqual(expected, Load(new Folder()).ToSlots(planned).Length);
        }

        [Test]
        public void A_missing_number_is_a_preview_and_the_missions_after_it_keep_their_place_but_stay_locked()
        {
            CampaignMissions missions = Load(new Folder().WithMission("mission-01").WithMission("mission-03"));

            CollectionAssert.AreEqual(new[] { "mission-01", "mission-02", "mission-03" }, Ids(missions.ToSlots(0)));
            CollectionAssert.AreEqual(new[] { MissionState.Completed, MissionState.Preview, MissionState.Locked },
                States(missions, 0, "mission-01"));
            Assert.IsNotNull(missions.Find("mission-03").Mission, "it is prepared all the same");
        }

        // ------------------------------------------------------------ broken files

        [Test]
        public void An_invalid_file_fails_alone_with_its_reason()
        {
            CampaignMissions missions = Load(new Folder().WithMission("mission-01").With("mission-02.json", "{ not json")
                .WithMission("mission-03"));

            CollectionAssert.AreEqual(new[] { MissionState.Completed, MissionState.Unavailable, MissionState.Locked },
                States(missions, 0, "mission-01"));
            CampaignMission broken = missions.Find("mission-02");
            Assert.IsNull(broken.Mission);
            StringAssert.StartsWith("Mission 2 (mission-02.json) cannot be played:\n", broken.Problem);
            StringAssert.Contains("line 1", broken.Problem);
            Assert.AreEqual(broken.Problem, missions.ToSlots(0)[1].Problem);
            Assert.IsNotNull(missions.Find("mission-03").Mission);
        }

        [Test]
        public void A_file_that_cannot_be_read_fails_alone_with_its_reason()
        {
            CampaignMissions missions = Load(new Folder().With("mission-01.json", null).WithMission("mission-02"));

            CollectionAssert.AreEqual(new[] { MissionState.Unavailable, MissionState.Locked }, States(missions, 0));
            StringAssert.Contains("Access was denied.", missions.Find("mission-01").Problem);
            Assert.IsNotNull(missions.Find("mission-02").Mission);
        }

        [Test]
        public void A_file_whose_ID_differs_from_its_name_is_refused_at_the_number_of_its_name()
        {
            CampaignMissions missions = Load(new Folder().WithMission("mission-01")
                .With("mission-02.json", Mission("mission-5ca30aebeaef44218af8015118a22344")));

            CollectionAssert.AreEqual(new[] { MissionState.Completed, MissionState.Unavailable },
                States(missions, 0, "mission-01"));
            StringAssert.Contains("mission-02.json", missions.Find("mission-02").Problem);
            StringAssert.Contains("mission-5ca30aebeaef44218af8015118a22344", missions.Find("mission-02").Problem);
        }

        [Test]
        public void Of_two_files_with_one_ID_only_the_one_named_after_it_is_played()
        {
            CampaignMissions missions = Load(new Folder().With("mission-03.json", Mission("mission-02"))
                .WithMission("mission-01").WithMission("mission-02"));

            CollectionAssert.AreEqual(new[] { MissionState.Completed, MissionState.Completed, MissionState.Unavailable },
                States(missions, 0, "mission-01", "mission-02"));
            Assert.AreEqual("mission-02", missions.Find("mission-02").Mission.Id);
            Assert.IsNull(missions.Find("mission-03").Mission);
        }

        // ------------------------------------------------------------ nothing to find

        [Test]
        public void An_empty_folder_leaves_only_the_planned_previews()
        {
            CampaignMissions missions = Load(new Folder());

            Assert.IsEmpty(missions.Found);
            Assert.IsNull(missions.FolderProblem);
            Assert.IsNull(missions.Find("mission-01"));
            CollectionAssert.AreEqual(new[] { MissionState.Preview, MissionState.Preview }, States(missions, 2));
        }

        [Test]
        public void A_folder_that_cannot_be_read_says_why_and_leaves_only_the_planned_previews()
        {
            CampaignMissions missions = Load(new Folder { Problem = "The folder does not exist." });

            Assert.AreEqual("The folder does not exist.", missions.FolderProblem);
            Assert.IsEmpty(missions.Found);
            CollectionAssert.AreEqual(new[] { MissionState.Preview }, States(missions, 1));
        }

        // ------------------------------------------------------------ the game's own missions

        [Test]
        public void Every_mission_that_comes_with_the_game_is_found_and_can_be_played()
        {
            var folder = new Folder();
            foreach (string path in Directory.GetFiles(Shipped())) folder.With(Path.GetFileName(path), File.ReadAllText(path));

            CampaignMissions missions = Load(folder);

            Assert.IsEmpty(missions.LeftOut);
            foreach (CampaignMission mission in missions.Found) Assert.IsNull(mission.Problem);
            CollectionAssert.AreEqual(Enumerable.Range(1, missions.Found.Count), missions.Found.Select(mission => mission.Number),
                "the numbers have no gap");
            Assert.AreEqual("First Contact", missions.Find("mission-01").Mission.Name);
            Assert.AreEqual("Three Corners", missions.Find("mission-02").Mission.Name);
        }

        // Tests run from the project folder; look upward too, so they also run from a build folder.
        static string Shipped()
        {
            for (string at = Directory.GetCurrentDirectory(); at != null; at = Path.GetDirectoryName(at))
            {
                string path = Path.Combine(at, ShippedFolder);
                if (Directory.Exists(path)) return path;
            }

            Assert.Fail("Could not find " + ShippedFolder);
            return null;
        }
    }
}
