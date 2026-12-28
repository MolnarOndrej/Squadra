using System;
using System.Collections.Generic;
using Squadra.Preparation;

namespace Squadra.Campaign
{
    /// <summary>One mission file found in the missions folder: the mission ready to play, or why it cannot be played.</summary>
    public sealed class CampaignMission
    {
        internal CampaignMission(int number, PreparedMission mission, string explanation, IReadOnlyList<string> warnings)
        {
            Number = number;
            Id = CampaignMissions.IdOf(number);
            Mission = mission;
            Warnings = warnings ?? Array.Empty<string>();
            Label = CampaignRules.LabelFor(number - 1) + " (" + CampaignMissions.FileNameOf(Id) + ")";
            Problem = mission != null ? null : Label + " cannot be played:\n" + explanation;
        }

        /// <summary>Its place in the campaign, from 1.</summary>
        public int Number { get; }

        public string Id { get; }

        /// <summary>The mission as messages name it, with its file: "Mission 1 (mission-01.json)".</summary>
        public string Label { get; }

        /// <summary>The prepared mission, or null when it cannot be played.</summary>
        public PreparedMission Mission { get; }

        /// <summary>Why the mission cannot be played, naming the mission and what is wrong. Null when it can.</summary>
        public string Problem { get; }

        /// <summary>What is odd about the file without stopping the mission.</summary>
        public IReadOnlyList<string> Warnings { get; }
    }
}
