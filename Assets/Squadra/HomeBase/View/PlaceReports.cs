using System.Collections.Generic;
using Squadra.Campaign;
using Squadra.DodgePractice;
using Squadra.HomeBase;
using Squadra.Preparation;

namespace Squadra
{
    /// <summary>
    /// Asks the rest of the game what each place of the base has to say: the campaign for the place that leads to the
    /// missions, a training's session for a training's place. Reads only; changes nothing in either.
    /// </summary>
    public sealed class PlaceReports
    {
        readonly MissionCatalog missions;
        readonly DodgePracticeTuning dodging;

        public PlaceReports(MissionCatalog missions, DodgePracticeTuning dodging)
        {
            this.missions = missions;
            this.dodging = dodging;
        }

        /// <summary>The whole seconds a place stays closed, or 0. Cheap enough to ask every frame.</summary>
        public int WaitSeconds(HomePlace place)
        {
            return place.Training == PlaceTraining.DodgePractice ? DodgeSession.Grounding.SecondsLeft(TrainingClock.Now) : 0;
        }

        /// <summary>All a place has to say. Makes new texts, so ask only when something may have changed.</summary>
        public PlaceReport For(HomePlace place)
        {
            if (place.LeadsTo == PlaceDestination.MissionMap && missions != null) return PlaceReport.ForMissions(Standing());
            if (place.Training == PlaceTraining.DodgePractice && dodging != null)
                return PlaceReport.ForTraining(DodgeSession.ProgressWith(dodging.ToRules().XpPerLevel).Level, WaitSeconds(place));
            return default;
        }

        /// <summary>How every mission of the campaign stands, in their order.</summary>
        /// <param name="next">The one the player goes to next, or -1.</param>
        public IReadOnlyList<MissionState> Campaign(out int next)
        {
            MissionSlot[] slots = missions != null ? missions.ToSlots() : System.Array.Empty<MissionSlot>();
            var states = new MissionState[slots.Length];
            for (int i = 0; i < states.Length; i++) states[i] = CampaignRules.StateOf(slots, CampaignSession.Progress, i);
            next = CampaignRules.NextMission(slots, CampaignSession.Progress);
            return states;
        }

        /// <summary>How the campaign stands, for Command's line and the greeting.</summary>
        public CampaignStanding Standing()
        {
            if (missions == null) return default;

            MissionSlot[] slots = missions.ToSlots();
            CampaignProgress progress = CampaignSession.Progress;
            int unlocked = CampaignRules.FirstPendingReveal(slots, progress);
            int next = unlocked >= 0 ? unlocked : CampaignRules.NextMission(slots, progress);
            string name = null;
            if (next >= 0 && MissionLibrary.TryGet(slots[next].Id, out PreparedMission mission)) name = mission.Name;
            bool more = false;
            for (int i = 0; i < slots.Length; i++) more |= CampaignRules.StateOf(slots, progress, i) == MissionState.Preview;
            return new CampaignStanding(CampaignRules.CompletedMissions(slots, progress), slots.Length, name, unlocked >= 0, more);
        }
    }
}
