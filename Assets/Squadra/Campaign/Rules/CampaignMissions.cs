using System;
using System.Collections.Generic;
using System.Globalization;
using Squadra.Preparation;

namespace Squadra.Campaign
{
    /// <summary>
    /// The missions found in the missions folder, read and prepared. A campaign mission's file is named like its ID,
    /// <c>mission-01.json</c> to <c>mission-99.json</c>, and the number is its place in the campaign: nothing else lists
    /// the missions or orders them. A number without a file keeps its place, so the missions after it keep theirs. A file
    /// that cannot be read or played fails alone, with its reason, and every other JSON file is left out and named.
    /// </summary>
    public sealed class CampaignMissions
    {
        /// <summary>The most missions a campaign can have: a mission's number has two digits.</summary>
        public const int MaxMissions = 99;

        const string IdPrefix = "mission-";
        const string Extension = ".json";

        readonly CampaignMission[] byNumber = new CampaignMission[MaxMissions + 1];
        readonly List<CampaignMission> found = new List<CampaignMission>();
        readonly List<string> leftOut = new List<string>();

        CampaignMissions()
        {
        }

        /// <summary>A campaign without a single mission, as before the folder was looked into.</summary>
        public static CampaignMissions None { get; } = new CampaignMissions();

        /// <summary>The missions that have a file, broken ones included, in campaign order.</summary>
        public IReadOnlyList<CampaignMission> Found => found;

        /// <summary>The JSON files in the folder that are not named like a campaign mission, in alphabetical order.</summary>
        public IReadOnlyList<string> LeftOut => leftOut;

        /// <summary>Why the folder itself could not be read, or null.</summary>
        public string FolderProblem { get; private set; }

        /// <summary>The ID of the campaign's mission with this number, counted from 1: "mission-01".</summary>
        public static string IdOf(int number) => IdPrefix + number.ToString("00", CultureInfo.InvariantCulture);

        /// <summary>The name of the file that holds the mission with this ID.</summary>
        public static string FileNameOf(string missionId) => missionId + Extension;

        /// <summary>
        /// Looks into the folder and prepares every campaign mission in it, dealing the worlds' looks from
        /// <paramref name="pools"/>. It creates no battlefield and starts no match.
        /// </summary>
        public static CampaignMissions Load(IMissionFolder folder, WorldPools pools, Random random)
        {
            if (folder == null) throw new ArgumentNullException(nameof(folder));

            var missions = new CampaignMissions();
            if (!folder.TryList(out IReadOnlyList<string> fileNames, out string problem))
            {
                missions.FolderProblem = problem;
                return missions;
            }

            var numbers = new SortedSet<int>();
            foreach (string fileName in fileNames)
            {
                if (TryGetNumber(fileName, out int number)) numbers.Add(number);
                else if (fileName.EndsWith(Extension, StringComparison.OrdinalIgnoreCase)) missions.leftOut.Add(fileName);
            }

            missions.leftOut.Sort(StringComparer.Ordinal);
            foreach (int number in numbers)
            {
                CampaignMission mission = Prepare(folder, number, pools, random);
                missions.byNumber[number] = mission;
                missions.found.Add(mission);
            }

            return missions;
        }

        /// <summary>The mission with this ID, or null when the folder has no file for it.</summary>
        public CampaignMission Find(string missionId)
        {
            foreach (CampaignMission mission in found)
                if (string.Equals(mission.Id, missionId, StringComparison.Ordinal)) return mission;
            return null;
        }

        /// <summary>
        /// The campaign as its rules see it, Mission 1 first. It reaches to the last mission found, or to
        /// <paramref name="planned"/> when that is further. A mission without a file is a preview.
        /// </summary>
        public MissionSlot[] ToSlots(int planned)
        {
            int last = found.Count > 0 ? found[found.Count - 1].Number : 0;
            var slots = new MissionSlot[Math.Max(last, Math.Min(planned, MaxMissions))];
            for (int i = 0; i < slots.Length; i++)
            {
                CampaignMission mission = byNumber[i + 1];
                slots[i] = mission?.Problem != null
                    ? MissionSlot.Failed(mission.Id, mission.Problem)
                    : new MissionSlot(IdOf(i + 1), mission != null);
            }

            return slots;
        }

        static CampaignMission Prepare(IMissionFolder folder, int number, WorldPools pools, Random random)
        {
            string id = IdOf(number);
            if (!folder.TryRead(FileNameOf(id), out string text, out string problem))
                return new CampaignMission(number, null, problem, null);

            // The file's name is the ID the campaign goes by, so a file whose own ID differs is refused here. That also
            // settles two files with one ID: only the one named after it can be played.
            PreparationOutcome outcome = MissionPreparation.Prepare(null, id, text, pools, random);
            return new CampaignMission(number, outcome.Mission, outcome.Explanation, outcome.Warnings);
        }

        // Only the exact name counts, so that each number has a single file: mission-1.json and Mission-01.json have none.
        static bool TryGetNumber(string fileName, out int number)
        {
            number = 0;
            if (fileName.Length != IdPrefix.Length + 2 + Extension.Length) return false;

            char tens = fileName[IdPrefix.Length];
            char ones = fileName[IdPrefix.Length + 1];
            if (tens < '0' || tens > '9' || ones < '0' || ones > '9') return false;

            number = 10 * (tens - '0') + (ones - '0');
            return number > 0 && string.Equals(fileName, FileNameOf(IdOf(number)), StringComparison.Ordinal);
        }
    }
}
